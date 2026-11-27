using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario
{
    /// <summary>
    /// Maestro de almacenes, zonas y ubicaciones de anaquel (PO.03.01 / PO.03.02).
    /// Propietario: Deisler. Los demás módulos solo consultan.
    /// </summary>
    public class DAAlmacen
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService _sucursalScope;

        public DAAlmacen(ApplicationDbContext context, ISucursalScopeService sucursalScope)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        private static string Normalizar(string? texto) => texto?.Trim() ?? string.Empty;

        // ============================ ALMACÉN ============================

        public async Task<List<AlmacenDto>> ListarAsync(bool soloActivos = false, int? sucursalId = null)
        {
            var q = _context.Almacen.AsNoTracking().Where(a => a.Habilitado);
            if (soloActivos) q = q.Where(a => a.Activo);

            if (sucursalId.HasValue)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                q = q.Where(a => a.SucursalId == sucursalId.Value);
            }
            else
            {
                var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                if (!alcance.AlcanceGlobalConsulta && alcance.SucursalesConsultaIds.Count == 0 && !alcance.PuedeVerAlmacenesSinSucursal)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "No tiene sucursales asignadas para consultar almacenes.");
                }

                q = _sucursalScope.AplicarFiltroConsultaAlmacenes(q, alcance);
            }

            return await ProyectarAlmacenes(q.OrderBy(a => a.Nombre)).ToListAsync();
        }

        public async Task<AlmacenDto?> ObtenerAsync(int id)
        {
            var existe = await _context.Almacen.AsNoTracking().AnyAsync(a => a.Id == id && a.Habilitado);
            if (!existe) return null;

            await _sucursalScope.ValidarConsultaAlmacenAsync(id);
            return await ProyectarAlmacenes(
                    _context.Almacen.AsNoTracking().Where(a => a.Id == id && a.Habilitado))
                .FirstOrDefaultAsync();
        }

        private static IQueryable<AlmacenDto> ProyectarAlmacenes(IQueryable<Almacen> q)
            => q.Select(a => new AlmacenDto(
                a.Id, a.Codigo, a.Nombre, a.TipoAlmacen, a.Direccion, a.Ubigeo,
                a.TiendaId, a.CapacidadTotalM3, a.Activo,
                a.Zonas.Count(z => z.Habilitado),
                a.Zonas.SelectMany(z => z.Ubicaciones).Count(u => u.Habilitado),
                a.SucursalId,
                a.Sucursal != null ? a.Sucursal.Codigo : null,
                a.Sucursal != null ? a.Sucursal.Nombre : null,
                a.Sucursal != null ? a.Sucursal.TipoSucursal : null));

        public async Task<AlmacenDto> CrearAsync(AlmacenGuardarDto dto)
        {
            var codigo = Normalizar(dto.Codigo).ToUpperInvariant();
            if (await _context.Almacen.AnyAsync(a => a.Codigo == codigo))
                throw new InvalidOperationException($"Ya existe un almacén con el código {codigo}.");

            await ValidarSucursalAsync(dto.SucursalId);
            if (dto.SucursalId.HasValue)
            {
                await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId.Value);
            }
            else
            {
                var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                if (!alcance.PuedeOperarAlmacenesSinSucursal)
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "No tiene permiso para crear almacenes sin sucursal asignada.");
            }

            var almacen = new Almacen
            {
                Codigo = codigo,
                Nombre = Normalizar(dto.Nombre),
                TipoAlmacen = Normalizar(dto.TipoAlmacen),
                Direccion = Normalizar(dto.Direccion),
                Ubigeo = Normalizar(dto.Ubigeo),
                TiendaId = dto.TiendaId,
                SucursalId = dto.SucursalId,
                CapacidadTotalM3 = dto.CapacidadTotalM3,
                Activo = dto.Activo
            };
            _context.Almacen.Add(almacen);
            await _context.SaveChangesAsync();
            return (await ObtenerAsync(almacen.Id))!;
        }

        public async Task<AlmacenDto?> EditarAsync(int id, AlmacenGuardarDto dto)
        {
            var almacen = await _context.Almacen.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (almacen is null) return null;

            await _sucursalScope.ValidarOperacionAlmacenAsync(id);
            if (dto.SucursalId.HasValue)
                await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId.Value);

            var codigo = Normalizar(dto.Codigo).ToUpperInvariant();
            if (await _context.Almacen.AnyAsync(a => a.Codigo == codigo && a.Id != id))
                throw new InvalidOperationException($"Ya existe otro almacén con el código {codigo}.");

            if (!dto.Activo && almacen.Activo && await TieneStockAsync(almacenId: id))
                throw new InvalidOperationException("No se puede desactivar un almacén que aún tiene stock.");

            await ValidarSucursalAsync(dto.SucursalId);

            almacen.Codigo = codigo;
            almacen.Nombre = Normalizar(dto.Nombre);
            almacen.TipoAlmacen = Normalizar(dto.TipoAlmacen);
            almacen.Direccion = Normalizar(dto.Direccion);
            almacen.Ubigeo = Normalizar(dto.Ubigeo);
            almacen.TiendaId = dto.TiendaId;
            almacen.SucursalId = dto.SucursalId;
            almacen.CapacidadTotalM3 = dto.CapacidadTotalM3;
            almacen.Activo = dto.Activo;
            almacen.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        private async Task ValidarSucursalAsync(int? sucursalId)
        {
            if (!sucursalId.HasValue) return;
            if (sucursalId.Value <= 0)
                throw new ArgumentException("El identificador de la sucursal no es válido.", nameof(sucursalId));

            var sucursal = await _context.Sucursal.AsNoTracking()
                .Where(s => s.Id == sucursalId.Value && s.Habilitado)
                .Select(s => new { s.Activo })
                .FirstOrDefaultAsync();

            if (sucursal is null)
                throw new KeyNotFoundException($"No existe la sucursal {sucursalId.Value}.");
            if (!sucursal.Activo)
                throw new InvalidOperationException($"La sucursal {sucursalId.Value} está inactiva.");
        }

        /// <summary>Baja lógica: se bloquea si todavía hay stock en el almacén.</summary>
        public async Task<bool> DesactivarAsync(int id)
        {
            var almacen = await _context.Almacen.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (almacen is null) return false;

            await _sucursalScope.ValidarOperacionAlmacenAsync(id);

            if (await TieneStockAsync(almacenId: id))
                throw new InvalidOperationException("No se puede dar de baja un almacén que aún tiene stock.");

            almacen.Activo = false;
            almacen.FechaModificacion = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        // ============================== ZONAS ==============================

        public async Task<List<ZonaDto>> ListarZonasAsync(int almacenId, bool soloActivas = false)
        {
            if (await _context.Almacen.AsNoTracking().AnyAsync(a => a.Id == almacenId && a.Habilitado))
                await _sucursalScope.ValidarConsultaAlmacenAsync(almacenId);

            var q = _context.ZonaAlmacen.AsNoTracking()
                .Where(z => z.AlmacenId == almacenId && z.Habilitado);
            if (soloActivas) q = q.Where(z => z.Activo);

            return await q.OrderBy(z => z.Codigo)
                .Select(z => new ZonaDto(
                    z.Id, z.AlmacenId, z.Codigo, z.Nombre, z.CondicionAmbiente,
                    z.TemperaturaMinimaC, z.TemperaturaMaximaC, z.CapacidadM3, z.Activo,
                    z.Ubicaciones.Count(u => u.Habilitado)))
                .ToListAsync();
        }

        public async Task<ZonaDto> CrearZonaAsync(int almacenId, ZonaGuardarDto dto)
        {
            if (!await _context.Almacen.AnyAsync(a => a.Id == almacenId && a.Habilitado))
                throw new KeyNotFoundException($"No existe el almacén {almacenId}.");

            await _sucursalScope.ValidarOperacionAlmacenAsync(almacenId);

            ValidarZona(dto);
            var codigo = Normalizar(dto.Codigo).ToUpperInvariant();
            if (await _context.ZonaAlmacen.AnyAsync(z => z.AlmacenId == almacenId && z.Codigo == codigo))
                throw new InvalidOperationException($"Ya existe la zona {codigo} en este almacén.");

            var zona = new ZonaAlmacen
            {
                AlmacenId = almacenId,
                Codigo = codigo,
                Nombre = Normalizar(dto.Nombre),
                CondicionAmbiente = Normalizar(dto.CondicionAmbiente).ToUpperInvariant(),
                TemperaturaMinimaC = dto.TemperaturaMinimaC,
                TemperaturaMaximaC = dto.TemperaturaMaximaC,
                CapacidadM3 = dto.CapacidadM3,
                Activo = dto.Activo
            };
            _context.ZonaAlmacen.Add(zona);
            await _context.SaveChangesAsync();
            return (await ListarZonasAsync(almacenId)).First(z => z.Id == zona.Id);
        }

        public async Task<ZonaDto?> EditarZonaAsync(int zonaId, ZonaGuardarDto dto)
        {
            var zona = await _context.ZonaAlmacen.FirstOrDefaultAsync(z => z.Id == zonaId && z.Habilitado);
            if (zona is null) return null;

            await _sucursalScope.ValidarOperacionAlmacenAsync(zona.AlmacenId);

            ValidarZona(dto);
            var codigo = Normalizar(dto.Codigo).ToUpperInvariant();
            if (await _context.ZonaAlmacen.AnyAsync(z => z.AlmacenId == zona.AlmacenId && z.Codigo == codigo && z.Id != zonaId))
                throw new InvalidOperationException($"Ya existe otra zona {codigo} en este almacén.");

            var nuevaCondicion = Normalizar(dto.CondicionAmbiente).ToUpperInvariant();
            if (!string.Equals(zona.CondicionAmbiente, nuevaCondicion, StringComparison.OrdinalIgnoreCase)
                && await TieneStockAsync(zonaId: zonaId))
                throw new InvalidOperationException("No se puede cambiar la condición de una zona que tiene stock.");
            if (!dto.Activo && zona.Activo && await TieneStockAsync(zonaId: zonaId))
                throw new InvalidOperationException("No se puede desactivar una zona que tiene stock.");

            zona.Codigo = codigo;
            zona.Nombre = Normalizar(dto.Nombre);
            zona.CondicionAmbiente = nuevaCondicion;
            zona.TemperaturaMinimaC = dto.TemperaturaMinimaC;
            zona.TemperaturaMaximaC = dto.TemperaturaMaximaC;
            zona.CapacidadM3 = dto.CapacidadM3;
            zona.Activo = dto.Activo;
            zona.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (await ListarZonasAsync(zona.AlmacenId)).First(z => z.Id == zonaId);
        }

        private static void ValidarZona(ZonaGuardarDto dto)
        {
            if (dto.TemperaturaMinimaC.HasValue && dto.TemperaturaMaximaC.HasValue
                && dto.TemperaturaMinimaC > dto.TemperaturaMaximaC)
                throw new InvalidOperationException("La temperatura mínima no puede ser mayor que la máxima.");
        }

        // ============================ UBICACIONES ============================

        /// <summary>
        /// Ubicaciones de un almacén. Con 'condicion' devuelve solo las de zonas compatibles
        /// (por ejemplo FRIO para productos refrigerados): sirve para clasificar la mercadería.
        /// </summary>
        public async Task<List<UbicacionDto>> ListarUbicacionesAsync(
            int almacenId, string? condicion = null, bool soloActivas = true)
        {
            if (await _context.Almacen.AsNoTracking().AnyAsync(a => a.Id == almacenId && a.Habilitado))
                await _sucursalScope.ValidarConsultaAlmacenAsync(almacenId);

            var q = _context.UbicacionAnaquel.AsNoTracking()
                .Where(u => u.ZonaAlmacen!.AlmacenId == almacenId && u.Habilitado);

            if (soloActivas) q = q.Where(u => u.Activo && u.ZonaAlmacen!.Activo);
            if (!string.IsNullOrWhiteSpace(condicion))
            {
                var c = condicion.Trim().ToUpper();
                q = q.Where(u => u.ZonaAlmacen!.CondicionAmbiente.ToUpper() == c);
            }

            return await q.OrderBy(u => u.ZonaAlmacen!.Codigo).ThenBy(u => u.CodigoUbicacion)
                .Select(u => new UbicacionDto(
                    u.Id, u.ZonaAlmacenId, u.ZonaAlmacen!.AlmacenId,
                    u.ZonaAlmacen!.Nombre, u.ZonaAlmacen!.CondicionAmbiente,
                    u.CodigoUbicacion, u.Pasillo, u.Rack, u.Nivel,
                    u.PesoMaximoKg, u.VolumenMaximoM3, u.BloqueadoParaConteo, u.Activo,
                    _context.StockUbicacion
                        .Where(s => s.UbicacionAnaquelId == u.Id)
                        .Sum(s => (int?)s.CantidadFisica) ?? 0))
                .ToListAsync();
        }

        public async Task<UbicacionDto> CrearUbicacionAsync(UbicacionGuardarDto dto)
        {
            var zona = await _context.ZonaAlmacen.AsNoTracking()
                .FirstOrDefaultAsync(z => z.Id == dto.ZonaAlmacenId && z.Habilitado)
                ?? throw new KeyNotFoundException($"No existe la zona {dto.ZonaAlmacenId}.");

            await _sucursalScope.ValidarOperacionAlmacenAsync(zona.AlmacenId);

            var codigo = Normalizar(dto.CodigoUbicacion).ToUpperInvariant();
            var existe = await _context.UbicacionAnaquel.AnyAsync(u =>
                u.ZonaAlmacen!.AlmacenId == zona.AlmacenId && u.CodigoUbicacion == codigo);
            if (existe)
                throw new InvalidOperationException($"Ya existe la ubicación {codigo} en este almacén.");

            var ubicacion = new UbicacionAnaquel
            {
                ZonaAlmacenId = dto.ZonaAlmacenId,
                CodigoUbicacion = codigo,
                Pasillo = Normalizar(dto.Pasillo),
                Rack = Normalizar(dto.Rack),
                Nivel = Normalizar(dto.Nivel),
                PesoMaximoKg = dto.PesoMaximoKg,
                VolumenMaximoM3 = dto.VolumenMaximoM3,
                BloqueadoParaConteo = dto.BloqueadoParaConteo,
                Activo = dto.Activo
            };
            _context.UbicacionAnaquel.Add(ubicacion);
            await _context.SaveChangesAsync();

            return (await ListarUbicacionesAsync(zona.AlmacenId, null, false)).First(u => u.Id == ubicacion.Id);
        }

        public async Task<UbicacionDto?> EditarUbicacionAsync(int ubicacionId, UbicacionGuardarDto dto)
        {
            var ubicacion = await _context.UbicacionAnaquel
                .Include(u => u.ZonaAlmacen)
                .FirstOrDefaultAsync(u => u.Id == ubicacionId && u.Habilitado);
            if (ubicacion is null) return null;

            var almacenId = ubicacion.ZonaAlmacen!.AlmacenId;
            await _sucursalScope.ValidarOperacionAlmacenAsync(almacenId);
            var codigo = Normalizar(dto.CodigoUbicacion).ToUpperInvariant();

            if (await _context.UbicacionAnaquel.AnyAsync(u =>
                    u.ZonaAlmacen!.AlmacenId == almacenId && u.CodigoUbicacion == codigo && u.Id != ubicacionId))
                throw new InvalidOperationException($"Ya existe otra ubicación {codigo} en este almacén.");

            if (dto.ZonaAlmacenId != ubicacion.ZonaAlmacenId)
            {
                if (await TieneStockAsync(ubicacionId: ubicacionId))
                    throw new InvalidOperationException("No se puede mover de zona una ubicación que tiene stock.");
                var zonaNueva = await _context.ZonaAlmacen.AsNoTracking()
                    .FirstOrDefaultAsync(z => z.Id == dto.ZonaAlmacenId && z.Habilitado)
                    ?? throw new KeyNotFoundException($"No existe la zona {dto.ZonaAlmacenId}.");
                if (zonaNueva.AlmacenId != almacenId)
                    throw new InvalidOperationException("La zona destino pertenece a otro almacén.");
            }
            if (!dto.Activo && ubicacion.Activo && await TieneStockAsync(ubicacionId: ubicacionId))
                throw new InvalidOperationException("No se puede desactivar una ubicación que tiene stock.");

            ubicacion.ZonaAlmacenId = dto.ZonaAlmacenId;
            ubicacion.CodigoUbicacion = codigo;
            ubicacion.Pasillo = Normalizar(dto.Pasillo);
            ubicacion.Rack = Normalizar(dto.Rack);
            ubicacion.Nivel = Normalizar(dto.Nivel);
            ubicacion.PesoMaximoKg = dto.PesoMaximoKg;
            ubicacion.VolumenMaximoM3 = dto.VolumenMaximoM3;
            ubicacion.BloqueadoParaConteo = dto.BloqueadoParaConteo;
            ubicacion.Activo = dto.Activo;
            ubicacion.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (await ListarUbicacionesAsync(almacenId, null, false)).FirstOrDefault(u => u.Id == ubicacionId);
        }

        // ============================== apoyo ==============================

        private Task<bool> TieneStockAsync(int? almacenId = null, int? zonaId = null, int? ubicacionId = null)
        {
            var q = _context.StockUbicacion.AsNoTracking().Where(s => s.CantidadFisica > 0);
            if (almacenId.HasValue) q = q.Where(s => s.AlmacenId == almacenId.Value);
            if (zonaId.HasValue) q = q.Where(s => s.UbicacionAnaquel!.ZonaAlmacenId == zonaId.Value);
            if (ubicacionId.HasValue) q = q.Where(s => s.UbicacionAnaquelId == ubicacionId.Value);
            return q.AnyAsync();
        }
    }
}
