using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class OrdenCompraSucursalTests
{
    [Fact]
    public async Task ConsolidacionNoMezclaSolicitudesDeDosSucursales()
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"CotizacionSucursal-{Guid.NewGuid():N}")
            .Options;
        await using var db = new ApplicationDbContext(opciones);
        db.SolicitudPedido.AddRange(
            new SolicitudPedido
            {
                Numero = "SP-2026-0001", AreaSolicitante = "CEDI", Tipo = "MATERIAL",
                Estado = "APROBADA", SucursalId = 10, Habilitado = true
            },
            new SolicitudPedido
            {
                Numero = "SP-2026-0002", AreaSolicitante = "Tienda", Tipo = "MATERIAL",
                Estado = "APROBADA", SucursalId = 11, Habilitado = true
            });
        await db.SaveChangesAsync();

        var ids = await db.SolicitudPedido.Select(s => s.Id).ToListAsync();
        var datos = new DASolicitudCotizacion(db, new DAOrdenCompra(db, null!));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            datos.ConsolidarAsync(new ConsolidarSolicitudesDto
            {
                SolicitudPedidoIds = ids,
                ProveedorIds = [1, 2, 3]
            }));

        Assert.Contains("sucursal", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(db.SolicitudCotizacion);
    }
}
