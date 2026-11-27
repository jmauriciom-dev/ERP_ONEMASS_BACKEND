using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    /// <summary>
    /// Catálogos de lectura compartidos por Compras y Distribución.
    /// Los módulos consumidores no administran estos maestros.
    /// </summary>
    public class DACatalogosCompartidos
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService? _sucursalScope;

        public DACatalogosCompartidos(
            ApplicationDbContext context,
            ISucursalScopeService? sucursalScope = null)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        public Task<List<ProductoCatalogoDto>> ListarProductosAsync(string? tipo = null)
        {
            var consulta = _context.Producto
                .AsNoTracking()
                .Where(x => x.Activo && x.Habilitado);
            if (tipo is not null)
                consulta = consulta.Where(x => x.TipoCatalogo == tipo);

            return consulta
                .OrderBy(x => x.Nombre)
                .Select(x => new ProductoCatalogoDto(
                    x.Id,
                    x.SKU,
                    x.Nombre,
                    x.TipoCatalogo,
                    x.UnidadMedida == null ? null : x.UnidadMedida.Abreviatura,
                    x.PesoKg
                ))
                .ToListAsync();
        }

        public Task<List<CategoriaProductoResumenDto>> ListarCategoriasProductoAsync() =>
            _context.CategoriaProducto.AsNoTracking()
                .Where(c => c.Activo && c.Habilitado)
                .OrderBy(c => c.Nombre)
                .Select(c => new CategoriaProductoResumenDto(
                    c.Id, c.Codigo, c.Nombre, c.CondicionAlmacenamientoDefault, c.EsPerecedero))
                .ToListAsync();

        public Task<List<UnidadMedidaResumenDto>> ListarUnidadesMedidaAsync() =>
            _context.UnidadMedida.AsNoTracking()
                .Where(u => u.Activo && u.Habilitado)
                .OrderBy(u => u.Nombre)
                .Select(u => new UnidadMedidaResumenDto(
                    u.Id, u.CodigoSunat, u.Abreviatura, u.Nombre, u.PermiteDecimales))
                .ToListAsync();

        public async Task<List<AlmacenCatalogoDto>> ListarAlmacenesAsync(int? sucursalId = null)
        {
            var consulta = _context.Almacen
                .AsNoTracking()
                .Where(x => x.Activo && x.Habilitado);

            if (sucursalId.HasValue)
            {
                if (_sucursalScope is not null)
                    await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);

                consulta = consulta.Where(x => x.SucursalId == sucursalId.Value);
            }
            else if (_sucursalScope is not null)
            {
                var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                consulta = _sucursalScope.AplicarFiltroConsultaAlmacenes(consulta, alcance);
            }

            return await consulta
                .OrderBy(x => x.Nombre)
                .Select(x => new AlmacenCatalogoDto(
                    x.Id,
                    x.Codigo,
                    x.Nombre,
                    x.TipoAlmacen,
                    x.Direccion,
                    x.SucursalId,
                    x.Sucursal == null ? null : x.Sucursal.Codigo,
                    x.Sucursal == null ? null : x.Sucursal.Nombre,
                    x.Sucursal == null ? null : x.Sucursal.TipoSucursal
                ))
                .ToListAsync();
        }

        public Task<List<SucursalCatalogoDto>> ListarSucursalesAsync()
        {
            return _context.Sucursal
                .AsNoTracking()
                .Where(x => x.Activo && x.Habilitado)
                .OrderBy(x => x.Nombre)
                .Select(x => new SucursalCatalogoDto(
                    x.Id,
                    x.Codigo,
                    x.Nombre,
                    x.TipoSucursal,
                    x.Activo
                ))
                .ToListAsync();
        }

        public Task<List<VehiculoCatalogoDto>> ListarVehiculosAsync()
        {
            return _context.Vehiculo
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.Placa)
                .Select(x => new VehiculoCatalogoDto(
                    x.IdVehiculo,
                    x.Placa,
                    x.Marca,
                    x.Modelo,
                    x.TipoVehiculo,
                    x.CapacidadKg,
                    x.EsRefrigerado,
                    x.Estado
                ))
                .ToListAsync();
        }

        public Task<List<ConductorCatalogoDto>> ListarConductoresAsync()
        {
            return _context.Conductor
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.Apellidos)
                .ThenBy(x => x.Nombres)
                .Select(x => new ConductorCatalogoDto(
                    x.IdConductor,
                    x.Nombres + " " + x.Apellidos,
                    x.NumeroLicencia,
                    x.CategoriaLicencia,
                    x.FechaVencimientoLicencia,
                    x.Estado
                ))
                .ToListAsync();
        }

        public Task<List<RutaCatalogoDto>> ListarRutasAsync()
        {
            return _context.Ruta
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.NombreRuta)
                .Select(x => new RutaCatalogoDto(
                    x.IdRuta,
                    x.CodigoRuta,
                    x.NombreRuta,
                    x.Origen,
                    x.Destino,
                    x.TiempoEstimadoMinutos,
                    x.Estado
                ))
                .ToListAsync();
        }
    }
}
