using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DACuentaBancaria
    {
        private static readonly string[] TiposCuenta = ["CORRIENTE", "AHORROS"];
        private readonly ApplicationDbContext _context;

        public DACuentaBancaria(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<CuentaBancariaDto>> ListarAsync(CancellationToken cancellationToken = default)
        {
            var cuentas = await ConsultaCuentas()
                .AsNoTracking()
                .OrderBy(x => x.EntidadBancaria.Nombre)
                .ThenBy(x => x.NumeroCuenta)
                .ToListAsync(cancellationToken);
            return cuentas.Select(Mapear).ToList();
        }

        public async Task<CuentaBancariaDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var cuenta = await ConsultaCuentas().AsNoTracking()
                .FirstOrDefaultAsync(x => x.CuentaBancariaId == id, cancellationToken);
            return cuenta is null ? null : Mapear(cuenta);
        }

        public async Task<CuentaBancariaDto> CrearAsync(CuentaBancariaCrearDto dto, int usuarioId, CancellationToken cancellationToken = default)
        {
            ValidarDatos(dto.EntidadBancariaId, dto.MonedaCodigo, dto.NumeroCuenta, dto.CodigoCuentaInterbancario,
                dto.Titular, dto.TipoCuentaCodigo, dto.LimiteOperacion, dto.CuentaContableId);
            await ValidarReferenciasAsync(dto.EntidadBancariaId, dto.MonedaCodigo, dto.CuentaContableId, cancellationToken);
            await ValidarDuplicadosAsync(dto.EntidadBancariaId, dto.NumeroCuenta, dto.CodigoCuentaInterbancario, null, cancellationToken);

            var ahora = DateTime.UtcNow;
            var cuenta = new CuentaBancaria
            {
                EntidadBancariaId = dto.EntidadBancariaId,
                MonedaCodigo = dto.MonedaCodigo,
                NumeroCuenta = dto.NumeroCuenta.Trim(),
                CodigoCuentaInterbancario = NormalizarCci(dto.CodigoCuentaInterbancario),
                Titular = dto.Titular.Trim(),
                TipoCuentaCodigo = dto.TipoCuentaCodigo,
                LimiteOperacion = dto.LimiteOperacion,
                PermitePagos = dto.PermitePagos,
                CuentaContableId = dto.CuentaContableId,
                Habilitado = true,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId
            };
            _context.CuentaBancaria.Add(cuenta);
            await GuardarAsync(cancellationToken);
            return await ObtenerRequeridaAsync(cuenta.CuentaBancariaId, cancellationToken);
        }

        public async Task<CuentaBancariaDto> ActualizarAsync(int id, CuentaBancariaEditarDto dto, int usuarioId, CancellationToken cancellationToken = default)
        {
            var rowVersion = DecodificarRowVersion(dto.RowVersion);
            var cuenta = await _context.CuentaBancaria.FirstOrDefaultAsync(x => x.CuentaBancariaId == id, cancellationToken)
                ?? throw new CuentaBancariaError(TipoErrorCuentaBancaria.NoEncontrado, "La cuenta bancaria no existe.");
            ValidarRowVersion(cuenta, rowVersion);
            ValidarDatos(dto.EntidadBancariaId, dto.MonedaCodigo, dto.NumeroCuenta, dto.CodigoCuentaInterbancario,
                dto.Titular, dto.TipoCuentaCodigo, dto.LimiteOperacion, dto.CuentaContableId);
            await ValidarReferenciasAsync(dto.EntidadBancariaId, dto.MonedaCodigo, dto.CuentaContableId, cancellationToken);
            await ValidarDuplicadosAsync(dto.EntidadBancariaId, dto.NumeroCuenta, dto.CodigoCuentaInterbancario, id, cancellationToken);

            cuenta.EntidadBancariaId = dto.EntidadBancariaId;
            cuenta.MonedaCodigo = dto.MonedaCodigo;
            cuenta.NumeroCuenta = dto.NumeroCuenta.Trim();
            cuenta.CodigoCuentaInterbancario = NormalizarCci(dto.CodigoCuentaInterbancario);
            cuenta.Titular = dto.Titular.Trim();
            cuenta.TipoCuentaCodigo = dto.TipoCuentaCodigo;
            cuenta.LimiteOperacion = dto.LimiteOperacion;
            cuenta.PermitePagos = dto.PermitePagos;
            cuenta.CuentaContableId = dto.CuentaContableId;
            MarcarModificacion(cuenta, usuarioId, rowVersion);
            await GuardarAsync(cancellationToken);
            return await ObtenerRequeridaAsync(id, cancellationToken);
        }

        public async Task<CuentaBancariaDto> CambiarEstadoAsync(int id, CuentaBancariaEstadoDto dto, int usuarioId, CancellationToken cancellationToken = default)
        {
            var rowVersion = DecodificarRowVersion(dto.RowVersion);
            var cuenta = await _context.CuentaBancaria.FirstOrDefaultAsync(x => x.CuentaBancariaId == id, cancellationToken)
                ?? throw new CuentaBancariaError(TipoErrorCuentaBancaria.NoEncontrado, "La cuenta bancaria no existe.");
            ValidarRowVersion(cuenta, rowVersion);
            cuenta.Habilitado = dto.Habilitado;
            MarcarModificacion(cuenta, usuarioId, rowVersion);
            await GuardarAsync(cancellationToken);
            return await ObtenerRequeridaAsync(id, cancellationToken);
        }

        private IQueryable<CuentaBancaria> ConsultaCuentas() => _context.CuentaBancaria
            .Include(x => x.EntidadBancaria)
            .Include(x => x.Moneda);

        private async Task<CuentaBancariaDto> ObtenerRequeridaAsync(int id, CancellationToken cancellationToken) =>
            await ConsultaCuentas().AsNoTracking().Where(x => x.CuentaBancariaId == id)
                .Select(x => new CuentaBancariaDto(
                    x.CuentaBancariaId, x.EntidadBancariaId, x.EntidadBancaria.Nombre,
                    x.MonedaCodigo, x.Moneda.Nombre, Enmascarar(x.NumeroCuenta),
                    x.CodigoCuentaInterbancario == null ? null : Enmascarar(x.CodigoCuentaInterbancario),
                    x.Titular, x.TipoCuentaCodigo, x.LimiteOperacion, x.PermitePagos,
                    x.Habilitado, x.CuentaContableId, Convert.ToBase64String(x.RowVersion)))
                .SingleAsync(cancellationToken);

        private static CuentaBancariaDto Mapear(CuentaBancaria x) => new(
            x.CuentaBancariaId, x.EntidadBancariaId, x.EntidadBancaria.Nombre,
            x.MonedaCodigo, x.Moneda.Nombre, Enmascarar(x.NumeroCuenta),
            x.CodigoCuentaInterbancario is null ? null : Enmascarar(x.CodigoCuentaInterbancario),
            x.Titular, x.TipoCuentaCodigo, x.LimiteOperacion, x.PermitePagos,
            x.Habilitado, x.CuentaContableId, Convert.ToBase64String(x.RowVersion));

        private async Task ValidarReferenciasAsync(int bancoId, string monedaCodigo, int? cuentaContableId, CancellationToken cancellationToken)
        {
            var banco = await _context.EntidadBancaria.AsNoTracking()
                .FirstOrDefaultAsync(x => x.EntidadBancariaId == bancoId, cancellationToken);
            if (banco is null) throw new CuentaBancariaError(TipoErrorCuentaBancaria.NoEncontrado, "La entidad bancaria indicada no existe.");
            if (!banco.Habilitado) throw new CuentaBancariaError(TipoErrorCuentaBancaria.Inactivo, "La entidad bancaria indicada está inactiva.");

            var moneda = await _context.Moneda.AsNoTracking()
                .FirstOrDefaultAsync(x => x.MonedaCodigo == monedaCodigo, cancellationToken);
            if (moneda is null) throw new CuentaBancariaError(TipoErrorCuentaBancaria.NoEncontrado, "La moneda indicada no existe.");
            if (!moneda.Habilitada) throw new CuentaBancariaError(TipoErrorCuentaBancaria.Inactivo, "La moneda indicada está inactiva.");

            if (cuentaContableId.HasValue)
            {
                var cuentaContable = await _context.CuentaContable.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.CuentaContableId == cuentaContableId.Value, cancellationToken);
                if (cuentaContable is null || !cuentaContable.Habilitado)
                    throw new CuentaBancariaError(TipoErrorCuentaBancaria.NoEncontrado, "La cuenta contable indicada no existe o está inactiva.");
                if (!cuentaContable.PermiteMovimiento ||
                    !new[] { "DEUDORA", "D", "ACTIVO" }.Contains(cuentaContable.NaturalezaCodigo.Trim(), StringComparer.OrdinalIgnoreCase))
                    throw new CuentaBancariaError(TipoErrorCuentaBancaria.Inactivo, "La cuenta contable bancaria debe estar habilitada, permitir movimientos y tener naturaleza deudora.");
            }
        }

        private async Task ValidarDuplicadosAsync(int bancoId, string numeroCuenta, string? cci, int? excluirId, CancellationToken cancellationToken)
        {
            var cuentas = _context.CuentaBancaria.AsNoTracking().Where(x => !excluirId.HasValue || x.CuentaBancariaId != excluirId.Value);
            if (await cuentas.AnyAsync(x => x.EntidadBancariaId == bancoId && x.NumeroCuenta == numeroCuenta.Trim(), cancellationToken))
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.Conflicto, "Ya existe una cuenta con ese banco y número.");
            var cciNormalizado = NormalizarCci(cci);
            if (cciNormalizado is not null && await cuentas.AnyAsync(x => x.CodigoCuentaInterbancario == cciNormalizado, cancellationToken))
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.Conflicto, "El CCI indicado ya está registrado.");
        }

        private static void ValidarDatos(int bancoId, string moneda, string numero, string? cci, string titular, string tipo, decimal limite, int? cuentaContableId)
        {
            if (bancoId <= 0 || string.IsNullOrWhiteSpace(moneda) || !Regex.IsMatch(moneda, "^[A-Z]{3}$") ||
                string.IsNullOrWhiteSpace(numero) || !Regex.IsMatch(numero.Trim(), "^[A-Za-z0-9 .-]{1,30}$") ||
                string.IsNullOrWhiteSpace(titular) || titular.Trim().Length > 100 ||
                !TiposCuenta.Contains(tipo, StringComparer.Ordinal) || limite < 0 || cuentaContableId <= 0 ||
                (cci is not null && cci.Length > 0 && !Regex.IsMatch(cci, "^[0-9]{20}$")))
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.DatosInvalidos, "Los datos de la cuenta bancaria no son válidos.");
        }

        private static byte[] DecodificarRowVersion(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) throw new CuentaBancariaError(TipoErrorCuentaBancaria.DatosInvalidos, "RowVersion es obligatoria y debe estar codificada en Base64.");
            try
            {
                var bytes = Convert.FromBase64String(valor);
                if (bytes.Length == 0) throw new FormatException();
                return bytes;
            }
            catch (FormatException)
            {
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.DatosInvalidos, "RowVersion debe ser un valor Base64 válido.");
            }
        }

        private static void ValidarRowVersion(CuentaBancaria cuenta, byte[] solicitada)
        {
            if (!cuenta.RowVersion.AsSpan().SequenceEqual(solicitada))
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.Conflicto, "La cuenta bancaria cambió. Actualice los datos antes de guardar.");
        }

        private void MarcarModificacion(CuentaBancaria cuenta, int usuarioId, byte[] rowVersion)
        {
            cuenta.FechaModificacion = DateTime.UtcNow;
            cuenta.ModificadoPorUsuarioId = usuarioId;
            _context.Entry(cuenta).Property(x => x.RowVersion).OriginalValue = rowVersion;
        }

        private async Task GuardarAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.Conflicto, "La cuenta bancaria cambió. Actualice los datos antes de guardar.");
            }
            catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
            {
                throw new CuentaBancariaError(TipoErrorCuentaBancaria.Conflicto, "La cuenta bancaria o el CCI ya están registrados.");
            }
        }

        private static string? NormalizarCci(string? cci) => string.IsNullOrWhiteSpace(cci) ? null : cci.Trim();

        private static string Enmascarar(string valor) => valor.Length <= 4 ? new string('*', valor.Length) : $"***{valor[^4..]}";
    }
}