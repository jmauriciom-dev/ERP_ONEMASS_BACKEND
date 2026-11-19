using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;

public sealed class DAPrecioProveedorProducto(ApplicationDbContext db)
{
    public async Task<List<PrecioProveedorProductoDto>> ListarAsync(int proveedorId, bool soloVigentes)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        var consulta = db.PrecioProveedorProducto.AsNoTracking()
            .Where(x => x.ProveedorId == proveedorId);
        if (soloVigentes)
            consulta = consulta.Where(x => x.Habilitado && x.Producto.Activo && x.Producto.Habilitado
                && (!x.VigenteHasta.HasValue || x.VigenteHasta >= hoy));
        return await consulta.OrderBy(x => x.Producto.Nombre)
            .Select(x => new PrecioProveedorProductoDto(x.Id, x.ProveedorId, x.ProductoId,
                x.Producto.SKU, x.Producto.Nombre, x.PrecioUnitario, x.MonedaCodigo,
                x.PlazoEntregaDias, x.Fuente, x.VigenteHasta, x.Habilitado))
            .ToListAsync();
    }

    public async Task<PrecioProveedorProductoDto> GuardarAsync(
        int proveedorId, int productoId, PrecioProveedorProductoGuardarDto dto)
    {
        var proveedor = await db.Proveedor.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProveedorId == proveedorId && x.Habilitado && x.Estado == "ACTIVO");
        if (proveedor is null) throw new InvalidOperationException("El proveedor no está activo.");
        var producto = await db.Producto.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == productoId && x.Activo && x.Habilitado
                && x.TipoCatalogo == TipoSolicitudPedido.Material);
        if (producto is null) throw new InvalidOperationException("Selecciona un material activo del catálogo.");

        var moneda = dto.MonedaCodigo.Trim().ToUpperInvariant();
        if (!await db.Moneda.AsNoTracking().AnyAsync(x => x.MonedaCodigo == moneda && x.Habilitada))
            throw new InvalidOperationException("La moneda no existe o está inhabilitada.");
        if (moneda != proveedor.MonedaCodigo.Trim())
            throw new InvalidOperationException("La moneda de la lista debe coincidir con la del proveedor.");
        if (dto.PrecioUnitario <= 0 || dto.PlazoEntregaDias is < 1 or > 365)
            throw new InvalidOperationException("Indica un precio positivo y un plazo de 1 a 365 días.");
        if (dto.VigenteHasta < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5)))
            throw new InvalidOperationException("La vigencia no puede haber terminado.");
        var fuente = dto.Fuente.Trim().ToUpperInvariant();
        if (fuente is not ("REFERENCIAL_DEMO" or "INFORMADO_PROVEEDOR"))
            throw new InvalidOperationException("Selecciona un origen válido para el precio.");

        var fila = await db.PrecioProveedorProducto
            .FirstOrDefaultAsync(x => x.ProveedorId == proveedorId && x.ProductoId == productoId);
        if (fila is null)
        {
            fila = new PrecioProveedorProducto
            {
                ProveedorId = proveedorId,
                ProductoId = productoId,
                FechaCreacion = DateTime.UtcNow,
            };
            db.PrecioProveedorProducto.Add(fila);
        }
        else fila.FechaModificacion = DateTime.UtcNow;

        fila.PrecioUnitario = decimal.Round(dto.PrecioUnitario, 2);
        fila.MonedaCodigo = moneda;
        fila.PlazoEntregaDias = dto.PlazoEntregaDias;
        fila.Fuente = fuente;
        fila.VigenteHasta = dto.VigenteHasta;
        fila.Habilitado = dto.Habilitado;
        await db.SaveChangesAsync();
        return (await ListarAsync(proveedorId, false)).Single(x => x.ProductoId == productoId);
    }
}
