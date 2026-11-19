using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DAEntidadBancaria
    {
        private readonly ApplicationDbContext _context;

        public DAEntidadBancaria(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<EntidadBancariaListaDto>> ListarAsync() => await _context.EntidadBancaria
            .AsNoTracking().Where(x => x.Habilitado).OrderBy(x => x.Nombre)
            .Select(x => new EntidadBancariaListaDto(x.EntidadBancariaId, x.Codigo, x.Nombre, x.Ruc, x.CodigoSbs, x.Habilitado))
            .ToListAsync();

        public async Task<List<EntidadBancariaDto>> ListarMantenimientoAsync(CancellationToken cancellationToken = default) =>
            (await _context.EntidadBancaria.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync(cancellationToken))
            .Select(Mapear).ToList();

        public async Task<EntidadBancariaDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entidad = await _context.EntidadBancaria.AsNoTracking()
                .FirstOrDefaultAsync(x => x.EntidadBancariaId == id, cancellationToken);
            return entidad is null ? null : Mapear(entidad);
        }

        public async Task<EntidadBancariaDto> CrearAsync(EntidadBancariaCrearDto dto, int usuarioId, CancellationToken cancellationToken = default)
        {
            var codigo = NormalizarCodigo(dto.Codigo);
            var nombre = NormalizarNombre(dto.Nombre);
            var codigoSbs = NormalizarCodigoSbs(dto.CodigoSbs);
            ValidarDatos(codigo, nombre, codigoSbs);
            await ValidarDuplicadosAsync(codigo, nombre, codigoSbs, null, cancellationToken);

            var entidad = new EntidadBancaria
            {
                Codigo = codigo,
                Nombre = nombre,
                CodigoSbs = codigoSbs,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = usuarioId
            };
            _context.EntidadBancaria.Add(entidad);
            await GuardarAsync(cancellationToken);
            return await ObtenerRequeridaAsync(entidad.EntidadBancariaId, cancellationToken);
        }

        public async Task<EntidadBancariaDto> ActualizarAsync(int id, EntidadBancariaEditarDto dto, int usuarioId, CancellationToken cancellationToken = default)
        {
            var rowVersion = DecodificarRowVersion(dto.RowVersion);
            var entidad = await _context.EntidadBancaria.FirstOrDefaultAsync(x => x.EntidadBancariaId == id, cancellationToken)
                ?? throw new EntidadBancariaError(TipoErrorEntidadBancaria.NoEncontrado, "La entidad bancaria no existe.");
            ValidarRowVersion(entidad, rowVersion);
            var codigo = NormalizarCodigo(dto.Codigo);
            var nombre = NormalizarNombre(dto.Nombre);
            var codigoSbs = NormalizarCodigoSbs(dto.CodigoSbs);
            ValidarDatos(codigo, nombre, codigoSbs);
            await ValidarDuplicadosAsync(codigo, nombre, codigoSbs, id, cancellationToken);

            entidad.Codigo = codigo;
            entidad.Nombre = nombre;
            entidad.CodigoSbs = codigoSbs;
            MarcarModificacion(entidad, usuarioId, rowVersion);
            await GuardarAsync(cancellationToken);
            return await ObtenerRequeridaAsync(id, cancellationToken);
        }

        public async Task<EntidadBancariaDto> CambiarEstadoAsync(int id, EntidadBancariaEstadoDto dto, int usuarioId, CancellationToken cancellationToken = default)
        {
            var rowVersion = DecodificarRowVersion(dto.RowVersion);
            var entidad = await _context.EntidadBancaria.FirstOrDefaultAsync(x => x.EntidadBancariaId == id, cancellationToken)
                ?? throw new EntidadBancariaError(TipoErrorEntidadBancaria.NoEncontrado, "La entidad bancaria no existe.");
            ValidarRowVersion(entidad, rowVersion);

            if (!dto.Habilitado && await _context.CuentaBancaria.AsNoTracking()
                    .AnyAsync(x => x.EntidadBancariaId == id && x.Habilitado && x.PermitePagos, cancellationToken))
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto,
                    "No se puede deshabilitar la entidad mientras tenga cuentas habilitadas que permiten pagos.");

            entidad.Habilitado = dto.Habilitado;
            MarcarModificacion(entidad, usuarioId, rowVersion);
            await GuardarAsync(cancellationToken);
            return await ObtenerRequeridaAsync(id, cancellationToken);
        }

        private async Task ValidarDuplicadosAsync(string codigo, string nombre, string? codigoSbs, int? excluirId, CancellationToken cancellationToken)
        {
            var entidades = _context.EntidadBancaria.AsNoTracking()
                .Where(x => !excluirId.HasValue || x.EntidadBancariaId != excluirId.Value);
            var existentes = await entidades.Select(x => new { x.Codigo, x.Nombre, x.CodigoSbs }).ToListAsync(cancellationToken);
            if (existentes.Any(x => NormalizarCodigo(x.Codigo) == codigo))
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto, "El código de entidad bancaria ya está registrado.");
            if (existentes.Any(x => NormalizarNombre(x.Nombre) == nombre))
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto, "El nombre de entidad bancaria ya está registrado.");
            if (codigoSbs is not null && existentes.Any(x => NormalizarCodigoSbs(x.CodigoSbs) == codigoSbs))
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto, "El código SBS ya está registrado.");
        }

        private async Task<EntidadBancariaDto> ObtenerRequeridaAsync(int id, CancellationToken cancellationToken) =>
            await _context.EntidadBancaria.AsNoTracking().Where(x => x.EntidadBancariaId == id)
                .Select(x => new EntidadBancariaDto(x.EntidadBancariaId, x.Codigo, x.Nombre, x.CodigoSbs,
                    x.Habilitado, Convert.ToBase64String(x.RowVersion))).SingleAsync(cancellationToken);

        private static EntidadBancariaDto Mapear(EntidadBancaria entidad) => new(
            entidad.EntidadBancariaId, entidad.Codigo, entidad.Nombre, entidad.CodigoSbs,
            entidad.Habilitado, Convert.ToBase64String(entidad.RowVersion));

        private static string NormalizarCodigo(string? codigo) => (codigo ?? string.Empty).Trim().ToUpperInvariant();
        private static string NormalizarNombre(string? nombre) => Regex.Replace((nombre ?? string.Empty).Trim(), @"\s+", " ").ToUpperInvariant();
        private static string? NormalizarCodigoSbs(string? codigoSbs) => string.IsNullOrWhiteSpace(codigoSbs) ? null : codigoSbs.Trim().ToUpperInvariant();

        private static void ValidarDatos(string codigo, string nombre, string? codigoSbs)
        {
            if (codigo.Length is < 1 or > 10 || !Regex.IsMatch(codigo, "^[A-Z0-9_-]+$") ||
                nombre.Length is < 1 or > 150 || (codigoSbs is not null && codigoSbs.Length > 20))
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.DatosInvalidos, "Los datos de la entidad bancaria no son válidos.");
        }

        private static byte[] DecodificarRowVersion(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) throw new EntidadBancariaError(TipoErrorEntidadBancaria.DatosInvalidos, "RowVersion es obligatoria y debe estar codificada en Base64.");
            try
            {
                var bytes = Convert.FromBase64String(valor);
                if (bytes.Length == 0) throw new FormatException();
                return bytes;
            }
            catch (FormatException)
            {
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.DatosInvalidos, "RowVersion debe ser un valor Base64 válido.");
            }
        }

        private static void ValidarRowVersion(EntidadBancaria entidad, byte[] solicitada)
        {
            if (!entidad.RowVersion.AsSpan().SequenceEqual(solicitada))
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto, "La entidad bancaria cambió. Actualice los datos antes de guardar.");
        }

        private void MarcarModificacion(EntidadBancaria entidad, int usuarioId, byte[] rowVersion)
        {
            entidad.FechaModificacion = DateTime.UtcNow;
            entidad.ModificadoPorUsuarioId = usuarioId;
            _context.Entry(entidad).Property(x => x.RowVersion).OriginalValue = rowVersion;
        }

        private async Task GuardarAsync(CancellationToken cancellationToken)
        {
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException)
            {
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto, "La entidad bancaria cambió. Actualice los datos antes de guardar.");
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new EntidadBancariaError(TipoErrorEntidadBancaria.Conflicto, "El código, nombre o código SBS ya están registrados.");
            }
        }
    }
}