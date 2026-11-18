using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public enum TipoErrorSucursal
    {
        DatosInvalidos,
        NoEncontrado,
        Conflicto,
        NoProcesable
    }

    public sealed class SucursalException : Exception
    {
        public SucursalException(TipoErrorSucursal tipo, string mensaje)
            : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorSucursal Tipo { get; }
    }

    /// <summary>
    /// Acceso a datos del maestro de Sucursales (Fase 1 multisucursal).
    /// No realiza backfill ni crea o modifica filas de Almacen.
    /// </summary>
    public class DASucursal
    {
        private readonly ApplicationDbContext _context;

        public DASucursal(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<SucursalListaDto>> ListarAsync(
            string? tipoSucursal = null,
            bool soloActivas = false,
            bool incluirDeshabilitadas = false,
            CancellationToken cancellationToken = default)
        {
            var consulta = _context.Sucursal.AsNoTracking();

            if (!incluirDeshabilitadas)
            {
                consulta = consulta.Where(s => s.Habilitado);
            }

            if (soloActivas)
            {
                consulta = consulta.Where(s => s.Activo);
            }

            if (!string.IsNullOrWhiteSpace(tipoSucursal))
            {
                var tipoNormalizado = TiposSucursal.Normalizar(tipoSucursal);
                if (!TiposSucursal.EsValido(tipoNormalizado))
                {
                    throw new SucursalException(
                        TipoErrorSucursal.NoProcesable,
                        $"Tipo de sucursal inválido. Valores permitidos: {string.Join(", ", TiposSucursal.ObtenerPermitidos())}.");
                }

                consulta = consulta.Where(s => s.TipoSucursal == tipoNormalizado);
            }

            var filas = await consulta
                .OrderBy(s => s.Codigo)
                .Select(s => new
                {
                    s.Id,
                    s.Codigo,
                    s.Nombre,
                    s.TipoSucursal,
                    s.CodigoEstablecimientoSunat,
                    s.Direccion,
                    s.Ubigeo,
                    s.Telefono,
                    s.CentroCostoId,
                    CentroCostoCodigo = s.CentroCosto != null ? s.CentroCosto.Codigo : null,
                    CentroCostoNombre = s.CentroCosto != null ? s.CentroCosto.Nombre : null,
                    CantidadAlmacenes = s.Almacenes.Count(a => a.Habilitado),
                    s.Activo,
                    s.Habilitado,
                    s.RowVersion
                })
                .ToListAsync(cancellationToken);

            return filas.Select(f => new SucursalListaDto
            {
                Id = f.Id,
                Codigo = f.Codigo,
                Nombre = f.Nombre,
                TipoSucursal = f.TipoSucursal,
                CodigoEstablecimientoSunat = f.CodigoEstablecimientoSunat,
                Direccion = f.Direccion,
                Ubigeo = f.Ubigeo,
                Telefono = f.Telefono,
                CentroCostoId = f.CentroCostoId,
                CentroCostoCodigo = f.CentroCostoCodigo,
                CentroCostoNombre = f.CentroCostoNombre,
                CantidadAlmacenes = f.CantidadAlmacenes,
                Activo = f.Activo,
                Habilitado = f.Habilitado,
                RowVersion = Convert.ToBase64String(f.RowVersion)
            }).ToList();
        }

        public async Task<SucursalDetalleDto?> ObtenerPorIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            var dato = await _context.Sucursal
                .AsNoTracking()
                .Where(s => s.Id == id && s.Habilitado)
                .Select(s => new
                {
                    s.Id,
                    s.Codigo,
                    s.Nombre,
                    s.TipoSucursal,
                    s.CodigoEstablecimientoSunat,
                    s.Direccion,
                    s.Ubigeo,
                    s.Telefono,
                    s.CentroCostoId,
                    CentroCostoCodigo = s.CentroCosto != null ? s.CentroCosto.Codigo : null,
                    CentroCostoNombre = s.CentroCosto != null ? s.CentroCosto.Nombre : null,
                    s.Activo,
                    s.Habilitado,
                    s.FechaCreacion,
                    s.CreadoPorUsuarioId,
                    s.FechaModificacion,
                    s.ModificadoPorUsuarioId,
                    s.RowVersion,
                    Almacenes = s.Almacenes
                        .Where(a => a.Habilitado)
                        .OrderBy(a => a.Codigo)
                        .Select(a => new
                        {
                            a.Id,
                            a.Codigo,
                            a.Nombre,
                            a.TipoAlmacen,
                            a.Direccion,
                            a.Ubigeo,
                            a.CapacidadTotalM3,
                            a.Activo,
                            a.Habilitado,
                            a.RowVersion
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (dato is null)
            {
                return null;
            }

            return new SucursalDetalleDto
            {
                Id = dato.Id,
                Codigo = dato.Codigo,
                Nombre = dato.Nombre,
                TipoSucursal = dato.TipoSucursal,
                CodigoEstablecimientoSunat = dato.CodigoEstablecimientoSunat,
                Direccion = dato.Direccion,
                Ubigeo = dato.Ubigeo,
                Telefono = dato.Telefono,
                CentroCostoId = dato.CentroCostoId,
                CentroCostoCodigo = dato.CentroCostoCodigo,
                CentroCostoNombre = dato.CentroCostoNombre,
                Activo = dato.Activo,
                Habilitado = dato.Habilitado,
                FechaCreacion = dato.FechaCreacion,
                CreadoPorUsuarioId = dato.CreadoPorUsuarioId,
                FechaModificacion = dato.FechaModificacion,
                ModificadoPorUsuarioId = dato.ModificadoPorUsuarioId,
                RowVersion = Convert.ToBase64String(dato.RowVersion),
                Almacenes = dato.Almacenes.Select(a => new SucursalAlmacenDto
                {
                    AlmacenId = a.Id,
                    Codigo = a.Codigo,
                    Nombre = a.Nombre,
                    TipoAlmacen = a.TipoAlmacen,
                    Direccion = a.Direccion,
                    Ubigeo = a.Ubigeo,
                    CapacidadTotalM3 = a.CapacidadTotalM3,
                    Activo = a.Activo,
                    Habilitado = a.Habilitado,
                    RowVersion = Convert.ToBase64String(a.RowVersion)
                }).ToList()
            };
        }

        public async Task<List<SucursalAlmacenDto>> ListarAlmacenesAsync(
            int sucursalId,
            bool soloActivos = false,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            var existeSucursal = await _context.Sucursal
                .AsNoTracking()
                .AnyAsync(s => s.Id == sucursalId && s.Habilitado, cancellationToken);

            if (!existeSucursal)
            {
                throw new SucursalException(
                    TipoErrorSucursal.NoEncontrado,
                    $"No existe la sucursal {sucursalId}.");
            }

            var consulta = _context.Almacen
                .AsNoTracking()
                .Where(a => a.SucursalId == sucursalId && a.Habilitado);

            if (soloActivos)
            {
                consulta = consulta.Where(a => a.Activo);
            }

            var almacenes = await consulta
                .OrderBy(a => a.Codigo)
                .Select(a => new
                {
                    a.Id,
                    a.Codigo,
                    a.Nombre,
                    a.TipoAlmacen,
                    a.Direccion,
                    a.Ubigeo,
                    a.CapacidadTotalM3,
                    a.Activo,
                    a.Habilitado,
                    a.RowVersion
                })
                .ToListAsync(cancellationToken);

            return almacenes.Select(a => new SucursalAlmacenDto
            {
                AlmacenId = a.Id,
                Codigo = a.Codigo,
                Nombre = a.Nombre,
                TipoAlmacen = a.TipoAlmacen,
                Direccion = a.Direccion,
                Ubigeo = a.Ubigeo,
                CapacidadTotalM3 = a.CapacidadTotalM3,
                Activo = a.Activo,
                Habilitado = a.Habilitado,
                RowVersion = Convert.ToBase64String(a.RowVersion)
            }).ToList();
        }

        public async Task<SucursalDetalleDto> CrearAsync(
            CrearSucursalDto dto,
            int usuarioId,
            CancellationToken cancellationToken = default)
        {
            if (usuarioId <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El usuario autenticado no es válido.");
            }

            var codigo = NormalizarRequerido(dto.Codigo, 20, "código").ToUpperInvariant();
            var nombre = NormalizarRequerido(dto.Nombre, 120, "nombre");
            var tipoSucursal = ValidarTipoSucursal(dto.TipoSucursal);
            var codSunat = NormalizarOpcional(dto.CodigoEstablecimientoSunat, 10, "código de establecimiento SUNAT");
            var direccion = NormalizarRequerido(dto.Direccion, 200, "dirección");
            var ubigeo = NormalizarRequerido(dto.Ubigeo, 10, "ubigeo");
            var telefono = NormalizarOpcional(dto.Telefono, 30, "teléfono");

            await ValidarCentroCostoAsync(dto.CentroCostoId, cancellationToken);

            if (await _context.Sucursal.AsNoTracking().AnyAsync(s => s.Codigo == codigo, cancellationToken))
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    $"Ya existe una sucursal con el código {codigo}.");
            }

            var sucursal = new Sucursal
            {
                Codigo = codigo,
                Nombre = nombre,
                TipoSucursal = tipoSucursal,
                CodigoEstablecimientoSunat = codSunat,
                Direccion = direccion,
                Ubigeo = ubigeo,
                Telefono = telefono,
                CentroCostoId = dto.CentroCostoId,
                Activo = dto.Activo,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = usuarioId
            };

            _context.Sucursal.Add(sucursal);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (EsErrorIndiceUnico(ex))
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    $"Ya existe una sucursal con el código {codigo}.");
            }

            return (await ObtenerPorIdAsync(sucursal.Id, cancellationToken))!;
        }

        public async Task<SucursalDetalleDto> ActualizarAsync(
            int id,
            ActualizarSucursalDto dto,
            int usuarioId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            if (usuarioId <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El usuario autenticado no es válido.");
            }

            var rowVersionSolicitado = DecodificarRowVersionRequerido(dto.RowVersion, "RowVersion");

            var sucursal = await _context.Sucursal
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado, cancellationToken)
                ?? throw new SucursalException(
                    TipoErrorSucursal.NoEncontrado,
                    $"No existe la sucursal {id}.");

            ValidarConcurrenciaRowVersion(sucursal.RowVersion, rowVersionSolicitado);
            _context.Entry(sucursal).Property(x => x.RowVersion).OriginalValue = rowVersionSolicitado;

            string? codigoNuevo = null;
            if (dto.Codigo is not null)
            {
                codigoNuevo = NormalizarRequerido(dto.Codigo, 20, "código").ToUpperInvariant();
                if (!string.Equals(sucursal.Codigo, codigoNuevo, StringComparison.Ordinal) &&
                    await _context.Sucursal.AsNoTracking().AnyAsync(s => s.Codigo == codigoNuevo && s.Id != id, cancellationToken))
                {
                    throw new SucursalException(
                        TipoErrorSucursal.Conflicto,
                        $"Ya existe otra sucursal con el código {codigoNuevo}.");
                }
            }

            var nombre = NormalizarRequerido(dto.Nombre, 120, "nombre");
            var tipoSucursal = ValidarTipoSucursal(dto.TipoSucursal);
            var codSunat = NormalizarOpcional(dto.CodigoEstablecimientoSunat, 10, "código de establecimiento SUNAT");
            var direccion = NormalizarRequerido(dto.Direccion, 200, "dirección");
            var ubigeo = NormalizarRequerido(dto.Ubigeo, 10, "ubigeo");
            var telefono = NormalizarOpcional(dto.Telefono, 30, "teléfono");

            await ValidarCentroCostoAsync(dto.CentroCostoId, cancellationToken);

            if (!dto.Activo && sucursal.Activo && await TieneAlmacenesActivosAsync(id, cancellationToken))
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    "No se puede desactivar la sucursal porque tiene almacenes activos habilitados.");
            }

            if (codigoNuevo is not null)
            {
                sucursal.Codigo = codigoNuevo;
            }

            sucursal.Nombre = nombre;
            sucursal.TipoSucursal = tipoSucursal;
            sucursal.CodigoEstablecimientoSunat = codSunat;
            sucursal.Direccion = direccion;
            sucursal.Ubigeo = ubigeo;
            sucursal.Telefono = telefono;
            sucursal.CentroCostoId = dto.CentroCostoId;
            sucursal.Activo = dto.Activo;
            sucursal.FechaModificacion = DateTime.UtcNow;
            sucursal.ModificadoPorUsuarioId = usuarioId;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    "La sucursal fue modificada por otro usuario. Recarga la información e inténtalo nuevamente.");
            }
            catch (DbUpdateException ex) when (EsErrorIndiceUnico(ex))
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    $"Ya existe otra sucursal con el código {sucursal.Codigo}.");
            }

            return (await ObtenerPorIdAsync(id, cancellationToken))!;
        }

        public async Task DeshabilitarAsync(
            int id,
            string? rowVersionBase64,
            int usuarioId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            if (usuarioId <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El usuario autenticado no es válido.");
            }

            byte[]? rowVersionSolicitado = rowVersionBase64 is null
                ? null
                : DecodificarRowVersionRequerido(rowVersionBase64, "RowVersion");

            var sucursal = await _context.Sucursal
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado, cancellationToken)
                ?? throw new SucursalException(
                    TipoErrorSucursal.NoEncontrado,
                    $"No existe la sucursal {id}.");

            if (rowVersionSolicitado is not null)
            {
                ValidarConcurrenciaRowVersion(sucursal.RowVersion, rowVersionSolicitado);
                _context.Entry(sucursal).Property(x => x.RowVersion).OriginalValue = rowVersionSolicitado;
            }

            if (await TieneAlmacenesActivosAsync(id, cancellationToken))
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    "No se puede deshabilitar la sucursal porque tiene almacenes activos habilitados.");
            }

            sucursal.Habilitado = false;
            sucursal.Activo = false;
            sucursal.FechaModificacion = DateTime.UtcNow;
            sucursal.ModificadoPorUsuarioId = usuarioId;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    "La sucursal fue modificada por otro usuario. Recarga la información e inténtalo nuevamente.");
            }
        }

        private Task<bool> TieneAlmacenesActivosAsync(int sucursalId, CancellationToken cancellationToken)
            => _context.Almacen
                .AsNoTracking()
                .AnyAsync(a => a.SucursalId == sucursalId && a.Activo && a.Habilitado, cancellationToken);

        private async Task ValidarCentroCostoAsync(int? centroCostoId, CancellationToken cancellationToken)
        {
            if (!centroCostoId.HasValue)
            {
                return;
            }

            if (centroCostoId.Value <= 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    "El identificador del centro de costo no es válido.");
            }

            var existe = await _context.CentroCosto
                .AsNoTracking()
                .AnyAsync(c => c.CentroCostoId == centroCostoId.Value, cancellationToken);

            if (!existe)
            {
                throw new SucursalException(
                    TipoErrorSucursal.NoEncontrado,
                    $"No existe el centro de costo {centroCostoId.Value}.");
            }
        }

        private static string ValidarTipoSucursal(string? tipoSucursal)
        {
            var normalizado = TiposSucursal.Normalizar(tipoSucursal);
            if (!TiposSucursal.EsValido(normalizado))
            {
                throw new SucursalException(
                    TipoErrorSucursal.NoProcesable,
                    $"Tipo de sucursal inválido. Valores permitidos: {string.Join(", ", TiposSucursal.ObtenerPermitidos())}.");
            }

            return normalizado;
        }

        private static string NormalizarRequerido(string? valor, int longitudMaxima, string nombreCampo)
        {
            var texto = valor?.Trim() ?? string.Empty;
            if (texto.Length == 0)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    $"El campo {nombreCampo} es obligatorio.");
            }

            if (texto.Length > longitudMaxima)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    $"El campo {nombreCampo} no puede superar {longitudMaxima} caracteres.");
            }

            return texto;
        }

        private static string? NormalizarOpcional(string? valor, int longitudMaxima, string nombreCampo)
        {
            if (string.IsNullOrWhiteSpace(valor))
            {
                return null;
            }

            var texto = valor.Trim();
            if (texto.Length > longitudMaxima)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    $"El campo {nombreCampo} no puede superar {longitudMaxima} caracteres.");
            }

            return texto;
        }

        private static byte[] DecodificarRowVersionRequerido(string? rowVersionBase64, string nombreCampo)
        {
            if (string.IsNullOrWhiteSpace(rowVersionBase64))
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    $"{nombreCampo} es obligatorio y debe tener formato Base64 válido.");
            }

            try
            {
                var bytes = Convert.FromBase64String(rowVersionBase64.Trim());
                if (bytes.Length != 8)
                {
                    throw new SucursalException(
                        TipoErrorSucursal.DatosInvalidos,
                        $"{nombreCampo} no tiene una longitud de token válida.");
                }

                return bytes;
            }
            catch (FormatException)
            {
                throw new SucursalException(
                    TipoErrorSucursal.DatosInvalidos,
                    $"{nombreCampo} no tiene un formato Base64 válido.");
            }
        }

        private static void ValidarConcurrenciaRowVersion(byte[] actual, byte[] solicitado)
        {
            if (actual.Length != solicitado.Length ||
                !CryptographicOperations.FixedTimeEquals(actual, solicitado))
            {
                throw new SucursalException(
                    TipoErrorSucursal.Conflicto,
                    "La sucursal fue modificada por otro usuario. Recarga la información e inténtalo nuevamente.");
            }
        }

        private static bool EsErrorIndiceUnico(DbUpdateException ex)
        {
            var mensaje = ex.InnerException?.Message ?? ex.Message;
            return mensaje.Contains("IX_Sucursal_Codigo", StringComparison.OrdinalIgnoreCase)
                || mensaje.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
                || mensaje.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase);
        }
    }
}
