using System.Security.Claims;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Controllers.ActivosFijos;
using ERP_ONEMASS_BACKEND.Controllers.Compras;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Controllers.Integraciones;
using ERP_ONEMASS_BACKEND.Controllers.Inventario;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Controllers.Pagos;
using ERP_ONEMASS_BACKEND.Controllers.Tesoreria;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.ActivosFijos;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.DTOs.Distribucion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase5FTerritorialSucursalScopeTests
{
    private const int UserSoloS1 = 9501;
    private const int UserMultiS1S2 = 9502;
    private const int UserGlobalAuditor = 9503;
    private const int UserGlobalPruebas = 9504;

    private const int Suc1 = 1;
    private const int Suc2 = 2;
    private const int Suc3 = 3;

    private const int Alm1 = 101;
    private const int Alm2 = 102;
    private const int Alm3 = 103;

    [Fact]
    public async Task Seccion1_AlmacenesEInventario_ValidanSucursalAlmacenYHeaders_Con403YFiltrado()
    {
        await using var fx = await TerritorialFixture.CrearAsync();

        // Usuario restringido a Suc1 (aunque envíe header malicioso X-Sucursal-Id: 2)
        fx.UsarUsuario(UserSoloS1, "CONTROL_INVENTARIO", headerSucursal: "2");

        var almacenCtrl = fx.CrearAlmacenController();
        var catCtrl = fx.CrearCatalogosController();
        var invCtrl = fx.CrearInventarioController();

        // 1. Omitir sucursalId NO devuelve todos los almacenes (solo Alm1 de Suc1)
        var almsSinFiltro = Assert.IsType<OkObjectResult>(await almacenCtrl.Listar(false, null));
        var listaAlms = Assert.IsType<List<AlmacenDto>>(almsSinFiltro.Value);
        Assert.Single(listaAlms);
        Assert.Equal(Alm1, listaAlms[0].Id);

        var catAlms = Assert.IsType<OkObjectResult>(await catCtrl.ListarAlmacenes(null));
        var listaCatAlms = Assert.IsType<List<AlmacenCatalogoDto>>(catAlms.Value);
        Assert.Single(listaCatAlms);
        Assert.Equal(Alm1, listaCatAlms[0].Id);

        // 2. Consultar sucursalId autorizada -> 200 OK
        Assert.IsType<OkObjectResult>(await almacenCtrl.Listar(false, Suc1));
        Assert.IsType<OkObjectResult>(await catCtrl.ListarAlmacenes(Suc1));

        // 3. Consultar sucursalId no autorizada -> 403 Forbidden
        AssertStatus(403, await almacenCtrl.Listar(false, Suc2));
        AssertStatus(403, await catCtrl.ListarAlmacenes(Suc2));
        AssertStatus(403, await almacenCtrl.Obtener(Alm2));
        AssertStatus(403, await almacenCtrl.ListarZonas(Alm2));
        AssertStatus(403, await almacenCtrl.ListarUbicaciones(Alm2));

        // 4. Inventario: sucursal autorizada vs no autorizada -> 200 vs 403
        var kardexOk = Assert.IsType<OkObjectResult>(await invCtrl.ListarKardex(null, Alm1, null, null, 200, Suc1));
        Assert.Single(Assert.IsType<List<KardexMovimientoDto>>(kardexOk.Value));

        AssertStatus(403, await invCtrl.ListarKardex(null, null, null, null, 200, Suc2));
        AssertStatus(403, await invCtrl.ObtenerKardex(fx.KardexSuc2Id));
        AssertStatus(403, await invCtrl.Existencias(null, null, false, Suc2));
        AssertStatus(403, await invCtrl.StockUbicaciones(null, null, true, Suc2));
        AssertStatus(403, await invCtrl.PorVencer(30, null, Suc2));
        AssertStatus(403, await invCtrl.DashboardKpis(Suc2));

        // 5. almacenId de otra sucursal (con o sin sucursalId autorizada) -> 403 Forbidden
        AssertStatus(403, await invCtrl.ListarKardex(null, Alm2, null, null, 200, Suc1));
        AssertStatus(403, await invCtrl.ListarKardex(null, Alm2, null, null, 200, null));
        AssertStatus(403, await invCtrl.Existencias(Alm2, null, false, Suc1));
        AssertStatus(403, await invCtrl.StockUbicaciones(Alm2, null, true, Suc1));
        AssertStatus(403, await invCtrl.PorVencer(30, Alm2, null));

        // 6. Regularizar diferencias contra StockUbicacion de otra sucursal o almacenId ajeno -> 403 Forbidden
        AssertStatus(403, await invCtrl.RegularizarDiferencias(new RegularizarDiferenciaDto
        {
            SucursalId = Suc2,
            Motivo = "AUDITORIA",
            Items = [new ItemDiferenciaDto { StockUbicacionId = fx.StockSuc2Id, CantidadContada = 5 }]
        }));
        AssertStatus(403, await invCtrl.RegularizarDiferencias(new RegularizarDiferenciaDto
        {
            SucursalId = Suc1,
            AlmacenId = Alm1,
            Motivo = "AUDITORIA",
            Items = [new ItemDiferenciaDto { StockUbicacionId = fx.StockSuc2Id, CantidadContada = 5 }]
        }));

        // 7. Usuario multi-sucursal (Suc1 y Suc2): ve Suc1 y Suc2, bloqueado en Suc3
        fx.UsarUsuario(UserMultiS1S2, "CONTROL_INVENTARIO");
        almacenCtrl = fx.CrearAlmacenController();
        invCtrl = fx.CrearInventarioController();
        var kpisS2 = Assert.IsType<OkObjectResult>(await invCtrl.DashboardKpis(Suc2));
        Assert.NotNull(kpisS2.Value);
        AssertStatus(403, await invCtrl.DashboardKpis(Suc3));
        var multiAlms = Assert.IsType<List<AlmacenDto>>(Assert.IsType<OkObjectResult>(await almacenCtrl.Listar(false, null)).Value);
        Assert.Equal([Alm1, Alm2], multiAlms.Select(a => a.Id).Order().ToArray());

        // 8. Usuario global: ve las 3 sucursales, pero sucursalId=1 + almacenId=Alm2 sigue respondiendo 403
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        almacenCtrl = fx.CrearAlmacenController();
        invCtrl = fx.CrearInventarioController();
        var globalAlms = Assert.IsType<List<AlmacenDto>>(Assert.IsType<OkObjectResult>(await almacenCtrl.Listar(false, null)).Value);
        Assert.Equal(3, globalAlms.Count);
        AssertStatus(403, await invCtrl.Existencias(Alm2, null, false, Suc1));
    }

    [Fact]
    public async Task Seccion2_ContabilidadYFinanzas_ComprobantesCxpPagosTesoreriaActivos_ValidanAlcance()
    {
        await using var fx = await TerritorialFixture.CrearAsync();
        fx.UsarUsuario(UserSoloS1, "CONTADOR");

        var compCtrl = fx.CrearComprobanteProveedorController();
        var cxpCtrl = fx.CrearCuentaPorPagarController();
        var progCtrl = fx.CrearProgramacionPagoController();
        var fondoCtrl = fx.CrearCajaFondoFijoController();
        var bancoCtrl = fx.CrearBancosTesoreriaController();
        var afContCtrl = fx.CrearActivosFijosContabilidadController();

        // Comprobantes proveedor
        var comps = Assert.IsType<List<ComprobanteProveedorListaDto>>(
            Assert.IsType<OkObjectResult>(await compCtrl.Listar(null)).Value);
        Assert.Single(comps);
        Assert.Equal(fx.Comp1Id, comps[0].ComprobanteProveedorId);
        Assert.IsType<OkObjectResult>(await compCtrl.Listar(Suc1));
        AssertStatus(403, await compCtrl.Listar(Suc2));
        AssertStatus(403, await compCtrl.Obtener(fx.Comp2Id));
        AssertStatus(403, await compCtrl.ObtenerValidacion(fx.Comp2Id, CancellationToken.None));
        AssertStatus(403, await compCtrl.ObtenerCuentaPorPagar(fx.Comp2Id, CancellationToken.None));

        // Cuentas por pagar
        var cxps = Assert.IsType<List<CuentaPorPagarListaDto>>(
            Assert.IsType<OkObjectResult>(await cxpCtrl.Listar(null, CancellationToken.None)).Value);
        Assert.Single(cxps);
        Assert.Equal(fx.Cxp1Id, cxps[0].CuentaPorPagarId);
        AssertStatus(403, await cxpCtrl.Listar(Suc2, CancellationToken.None));
        AssertStatus(403, await cxpCtrl.Obtener(fx.Cxp2Id, CancellationToken.None));

        // Programaciones de pago (verifica también CONTADOR_GENERAL y 403 en detalle ajeno)
        var progs = Assert.IsType<List<ProgramacionPagoListaDto>>(
            Assert.IsType<OkObjectResult>(await progCtrl.Listar(null, CancellationToken.None)).Value);
        Assert.Single(progs);
        Assert.Equal(fx.Prog1Id, progs[0].ProgramacionPagoId);
        AssertStatus(403, await progCtrl.Listar(Suc2, CancellationToken.None));
        AssertStatus(403, await progCtrl.Obtener(fx.Prog2Id, CancellationToken.None));
        AssertStatus(403, await progCtrl.ListarAutorizaciones(fx.Prog2Id, CancellationToken.None));

        // Tesorería: rendiciones, movimientos bancarios, transferencias, comisiones
        var rends = Assert.IsType<List<RendicionFondoFijoDto>>(
            Assert.IsType<OkObjectResult>(await fondoCtrl.ListarRendiciones(null, Suc1, CancellationToken.None)).Value);
        Assert.Single(rends);
        AssertStatus(403, await fondoCtrl.ListarRendiciones(null, Suc2, CancellationToken.None));
        AssertStatus(403, await fondoCtrl.ListarRendiciones(fx.Fondo2Id, Suc1, CancellationToken.None));
        AssertStatus(403, await fondoCtrl.ObtenerRendicionPorId(fx.Rendicion2Id, CancellationToken.None));

        var movs = Assert.IsType<List<MovimientoBancarioDto>>(
            Assert.IsType<OkObjectResult>(await bancoCtrl.ListarMovimientosBancarios(null, null, null, Suc1, CancellationToken.None)).Value);
        Assert.Single(movs);
        AssertStatus(403, await bancoCtrl.ListarMovimientosBancarios(null, null, null, Suc2, CancellationToken.None));
        AssertStatus(403, await bancoCtrl.ObtenerMovimientoBancarioPorId(fx.MovBco2Id, CancellationToken.None));

        var transfs = Assert.IsType<List<TransferenciaBancariaDto>>(
            Assert.IsType<OkObjectResult>(await bancoCtrl.ListarTransferencias(Suc1, CancellationToken.None)).Value);
        Assert.Single(transfs);
        AssertStatus(403, await bancoCtrl.ListarTransferencias(Suc3, CancellationToken.None));
        AssertStatus(403, await bancoCtrl.ObtenerTransferenciaPorId(fx.Transf23Id, CancellationToken.None));

        var comis = Assert.IsType<List<ComisionBancariaDto>>(
            Assert.IsType<OkObjectResult>(await bancoCtrl.ListarComisiones(null, Suc1, CancellationToken.None)).Value);
        Assert.Single(comis);
        AssertStatus(403, await bancoCtrl.ListarComisiones(null, Suc2, CancellationToken.None));

        // Pendientes de capitalización
        var pends = Assert.IsType<List<ActivoPendienteCapitalizacionDto>>(
            Assert.IsType<OkObjectResult>(await afContCtrl.ListarPendientesCapitalizacion(null, Suc1, CancellationToken.None)).Value);
        Assert.Single(pends);
        AssertStatus(403, await afContCtrl.ListarPendientesCapitalizacion(null, Suc2, CancellationToken.None));
    }

    [Fact]
    public async Task Seccion2B_LiquidacionIgv_Y_LibrosPleSire_ExigenAlcanceGlobalParaConsolidadoNull()
    {
        await using var fx = await TerritorialFixture.CrearAsync();

        // Usuario restringido (Suc1): puede prevalidar/simular/liquidar su Suc1, pero consolidado (null) o Suc2 => 403 Forbidden
        fx.UsarUsuario(UserSoloS1, "CONTADOR");
        var igvCtrl = fx.CrearLiquidacionIgvController();
        var pleCtrl = fx.CrearLibrosElectronicosController();

        Assert.IsType<OkObjectResult>(await igvCtrl.Prevalidar(2026, 11, Suc1, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await igvCtrl.Simular(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = Suc1 }, CancellationToken.None));

        AssertStatus(403, await igvCtrl.Prevalidar(2026, 11, Suc2, CancellationToken.None));
        AssertStatus(403, await igvCtrl.Prevalidar(2026, 11, null, CancellationToken.None));
        AssertStatus(403, await igvCtrl.Simular(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = null }, CancellationToken.None));
        AssertStatus(403, await igvCtrl.Generar(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = null }, CancellationToken.None));
        AssertStatus(403, await igvCtrl.Generar(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = Suc2 }, CancellationToken.None));
        AssertStatus(403, await igvCtrl.ObtenerPorId(fx.LiqConsolidadaId, CancellationToken.None));

        // Libros electrónicos PLE/SIRE: consolidado (null) sin alcance global -> 403
        AssertStatus(403, await pleCtrl.Prevalidar("140100", 2026, 11, null, CancellationToken.None));
        AssertStatus(403, await pleCtrl.Conciliar(2026, 11, null, CancellationToken.None));
        AssertStatus(403, await pleCtrl.Conciliar(2026, 11, Suc2, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await pleCtrl.Conciliar(2026, 11, Suc1, CancellationToken.None));

        // Usuario global (AUDITOR para lectura / ACCESO_GENERAL_PRUEBAS para operación) -> consolidado 200 OK
        fx.UsarUsuario(UserGlobalAuditor, RolesErp.Auditor);
        igvCtrl = fx.CrearLiquidacionIgvController();
        pleCtrl = fx.CrearLibrosElectronicosController();
        var prevGlobal = Assert.IsType<OkObjectResult>(await igvCtrl.Prevalidar(2026, 11, null, CancellationToken.None));
        Assert.NotNull(prevGlobal.Value);
        Assert.IsType<OkObjectResult>(await igvCtrl.ObtenerPorId(fx.LiqConsolidadaId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await pleCtrl.Prevalidar("140100", 2026, 11, null, CancellationToken.None));

        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        igvCtrl = fx.CrearLiquidacionIgvController();
        var liqConsCreated = await igvCtrl.Generar(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 10, SucursalId = null }, CancellationToken.None);
        Assert.IsType<CreatedAtActionResult>(liqConsCreated);
    }

    [Fact]
    public async Task Seccion3_ComprasRecepcionesEIntegracionFacturas_FiltranYDevuelven403()
    {
        await using var fx = await TerritorialFixture.CrearAsync();
        fx.UsarUsuario(UserSoloS1, "ANALISTA_COMPRAS");

        var ocCtrl = fx.CrearOrdenCompraController();
        var cotCtrl = fx.CrearSolicitudCotizacionController();
        var pedCtrl = fx.CrearSolicitudPedidoController();
        var areaCtrl = fx.CrearSolicitudesAreaController();
        var recCtrl = fx.CrearRecepcionesController();
        var facIntCtrl = fx.CrearFacturasIntegracionController();

        // Órdenes de compra
        var ocs = Assert.IsType<List<OrdenCompraListaDto>>(Assert.IsType<OkObjectResult>(await ocCtrl.Listar(null, null)).Value);
        Assert.Single(ocs);
        Assert.Equal(fx.Oc1Id, ocs[0].OrdenCompraId);
        AssertStatus(403, await ocCtrl.Listar(null, Suc2));
        AssertStatus(403, await ocCtrl.Obtener(fx.Oc2Id));
        AssertStatus(403, await ocCtrl.Emitir(fx.Oc2Id));
        AssertStatus(403, await ocCtrl.Anular(fx.Oc2Id, new AnularOrdenCompraDto { Motivo = "Prueba fuera de alcance" }));

        // Solicitudes de cotización
        var cots = Assert.IsType<List<SolicitudCotizacionListaDto>>(Assert.IsType<OkObjectResult>(await cotCtrl.Listar(null, null)).Value);
        Assert.Single(cots);
        Assert.Equal(fx.SolCot1Id, cots[0].Id);
        AssertStatus(403, await cotCtrl.Listar(null, Suc2));
        AssertStatus(403, await cotCtrl.Obtener(fx.SolCot2Id));
        AssertStatus(403, await cotCtrl.Comparativo(fx.SolCot2Id));
        AssertStatus(403, await cotCtrl.SaldoOrden(fx.SolCot2Id));
        AssertStatus(403, await cotCtrl.Consolidar(new ConsolidarSolicitudesDto { SolicitudPedidoIds = [fx.SolPed2Id], ProveedorIds = [1, 2, 3] }));

        // Solicitudes de pedido y área
        var peds = Assert.IsType<List<SolicitudPedidoListaDto>>(Assert.IsType<OkObjectResult>(await pedCtrl.Listar(null, CancellationToken.None, null)).Value);
        Assert.Single(peds);
        AssertStatus(403, await pedCtrl.Listar(null, CancellationToken.None, Suc2));
        AssertStatus(403, await areaCtrl.Listar(null, CancellationToken.None, Suc2));
        AssertStatus(403, await pedCtrl.Obtener(fx.SolPed2Id, CancellationToken.None));

        // Recepciones
        var recs = Assert.IsType<List<RecepcionDto>>(Assert.IsType<OkObjectResult>(await recCtrl.Listar(null, null)).Value);
        Assert.Single(recs);
        Assert.Equal(fx.Rec1Id, recs[0].Id);
        AssertStatus(403, await recCtrl.Listar(null, Suc2));
        AssertStatus(403, await recCtrl.ListarBandeja(null, null, 1, Suc2));
        AssertStatus(403, await recCtrl.ObtenerDashboardKpis(Suc2));
        AssertStatus(403, await recCtrl.Almacenes(Suc2));
        AssertStatus(403, await recCtrl.OrdenesPendientes(Suc2));

        // Integración facturas proveedor
        var facsObj = Assert.IsType<OkObjectResult>(await facIntCtrl.Listar(null, CancellationToken.None)).Value!;
        var facsCount = ((System.Collections.ICollection)facsObj).Count;
        Assert.Equal(1, facsCount);
        AssertStatus(403, await facIntCtrl.Listar(Suc2, CancellationToken.None));
        AssertStatus(403, await facIntCtrl.ObtenerPorId(fx.DocRec2Id, CancellationToken.None));
        AssertStatus(403, await facIntCtrl.Confirmar(fx.DocRec2PendId, CancellationToken.None));
    }

    [Fact]
    public async Task Seccion4_ActivosFijosYDistribucion_FiltranYBloqueanCon403()
    {
        await using var fx = await TerritorialFixture.CrearAsync();
        fx.UsarUsuario(UserSoloS1, "CONTROL_INVENTARIO");

        var afCtrl = fx.CrearActivosFijosController();
        var pedRepCtrl = fx.CrearPedidoReposicionController();
        var despCtrl = fx.CrearDespachoController();

        // Activos fijos (operativo)
        var afs = Assert.IsType<List<ActivoFijoVistaDto>>(Assert.IsType<OkObjectResult>(await afCtrl.Listar(null, null, null)).Value);
        Assert.Single(afs);
        Assert.Equal(fx.Af1Id, afs[0].Id);
        AssertStatus(403, await afCtrl.Listar(null, Suc2, null));
        AssertStatus(403, await afCtrl.Listar(null, Suc1, Alm2));
        AssertStatus(403, await afCtrl.ObtenerPorId(fx.Af2Id));
        AssertStatus(403, await afCtrl.Pendientes(Suc2));
        AssertStatus(403, await afCtrl.DarDeBaja(fx.Af2Id, new BajaActivoDto { MotivoBaja = "No autorizado en sucursal 2" }));
        AssertStatus(403, await afCtrl.Eliminar(fx.Af2Id));

        // Distribución: pedidos de reposición & despacho (un pedido de Suc2 -> Suc3 es totalmente ajeno a Suc1)
        var reps = Assert.IsType<List<PedidoReposicionListaDto>>(Assert.IsType<OkObjectResult>(await pedRepCtrl.Listar(null, null)).Value);
        Assert.Single(reps);
        Assert.Equal(fx.PedRep12Id, reps[0].Id); // Alm1 -> Alm2 involucra Suc1, PedRep23 (Alm2 -> Alm3) NO aparece
        AssertStatus(403, await pedRepCtrl.Listar(null, Suc2));
        AssertStatus(403, await pedRepCtrl.Obtener(fx.PedRep23Id));
        AssertStatus(403, await pedRepCtrl.ValidarStock(fx.PedRep23Id));
        AssertStatus(403, await despCtrl.ObtenerGuia(fx.PedRep23Id));
        AssertStatus(403, await despCtrl.EmitirGuia(fx.PedRep23Id, new EmitirGuiaDto()));
        AssertStatus(403, await despCtrl.RegistrarRecepcion(fx.PedRep23Id, new RecepcionTiendaGuardarDto { Lineas = [] }));
    }

    private static void AssertStatus(int expectedStatus, IActionResult result)
    {
        var obj = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(expectedStatus, obj.StatusCode);
    }
}

file sealed class TerritorialFixture : IAsyncDisposable
{
    private readonly HttpContextAccessor _httpAccessor = new();
    private readonly SqliteConnection _conn;
    public ApplicationDbContext Db { get; }
    public ISucursalScopeService Scope { get; private set; }

    public int KardexSuc2Id { get; private set; }
    public int StockSuc2Id { get; private set; }
    public long Comp1Id { get; private set; }
    public long Comp2Id { get; private set; }
    public long Cxp1Id { get; private set; }
    public long Cxp2Id { get; private set; }
    public long Prog1Id { get; private set; }
    public long Prog2Id { get; private set; }
    public int Fondo2Id { get; private set; }
    public long Rendicion2Id { get; private set; }
    public long MovBco2Id { get; private set; }
    public long Transf23Id { get; private set; }
    public long LiqConsolidadaId { get; private set; }
    public long Oc1Id { get; private set; }
    public long Oc2Id { get; private set; }
    public long SolPed2Id { get; private set; }
    public long SolCot1Id { get; private set; }
    public long SolCot2Id { get; private set; }
    public long Rec1Id { get; private set; }
    public long DocRec2Id { get; private set; }
    public long DocRec2PendId { get; private set; }
    public int Af1Id { get; private set; }
    public int Af2Id { get; private set; }
    public long PedRep12Id { get; private set; }
    public long PedRep23Id { get; private set; }

    private TerritorialFixture(ApplicationDbContext db, SqliteConnection conn)
    {
        Db = db;
        _conn = conn;
        Scope = new SucursalScopeService(_httpAccessor, db);
    }

    public void UsarUsuario(int userId, string rol, string? headerSucursal = null)
    {
        var ctx = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Role, rol)],
                "TestAuth"))
        };
        if (headerSucursal is not null)
            ctx.Request.Headers["X-Sucursal-Id"] = headerSucursal;
        _httpAccessor.HttpContext = ctx;
        Scope = new SucursalScopeService(_httpAccessor, Db);
    }

    private T ConCtx<T>(T ctrl) where T : ControllerBase
    {
        ctrl.ControllerContext = new ControllerContext
        {
            HttpContext = _httpAccessor.HttpContext ?? new DefaultHttpContext()
        };
        return ctrl;
    }

    public AlmacenController CrearAlmacenController() => ConCtx(new AlmacenController(new DAAlmacen(Db, Scope), new DAInventario(Db, Scope)));
    public CatalogosCompartidosBackController CrearCatalogosController() => ConCtx(new CatalogosCompartidosBackController(new DACatalogosCompartidos(Db, Scope)));
    public InventarioController CrearInventarioController() => ConCtx(new InventarioController(new DAInventario(Db, Scope), new DARecepcion(Db, Scope)));

    public ComprobanteProveedorBackController CrearComprobanteProveedorController() =>
        ConCtx(new ComprobanteProveedorBackController(new DAComprobanteProveedor(Db, Scope), Db, Scope));

    public CuentaPorPagarBackController CrearCuentaPorPagarController() =>
        ConCtx(new CuentaPorPagarBackController(new DACuentaPorPagar(Db, Scope)));

    public ProgramacionPagoBackController CrearProgramacionPagoController()
    {
        var opts = Options.Create(new PaymentsOptions { DefaultAuthorizationLevel = 1 });
        var daProg = new DAProgramacionPago(Db, opts, NullLogger<DAProgramacionPago>.Instance, Scope);
        var daOrd = new DAOrdenPago(Db, NullLogger<DAOrdenPago>.Instance, Scope);
        return ConCtx(new ProgramacionPagoBackController(daProg, daOrd, NullLogger<ProgramacionPagoBackController>.Instance));
    }

    public CajaFondoFijoController CrearCajaFondoFijoController()
    {
        var svc = new CajaFondoFijoService(Db, Scope);
        return ConCtx(new CajaFondoFijoController(svc, NullLogger<CajaFondoFijoController>.Instance));
    }

    public BancosTesoreriaController CrearBancosTesoreriaController()
    {
        var motor = new MotorContableService(Db, new GeneradorAsientoService(Db), Scope, NullLogger<MotorContableService>.Instance);
        var fase3 = new ContabilidadFase3Service(Db, motor, Scope);
        var svc = new BancosTesoreriaService(Db, Scope, fase3);
        return ConCtx(new BancosTesoreriaController(svc, NullLogger<BancosTesoreriaController>.Instance));
    }

    public ActivosFijosContabilidadController CrearActivosFijosContabilidadController()
    {
        var da = new DAAsientoContable(Db, NullLogger<DAAsientoContable>.Instance, Scope);
        var manual = new AsientoManualReversionService(Db, Scope, da, NullLogger<AsientoManualReversionService>.Instance);
        var svc = new ActivosFijosContabilidadService(Db, Scope, da, manual, NullLogger<ActivosFijosContabilidadService>.Instance);
        return ConCtx(new ActivosFijosContabilidadController(svc, NullLogger<ActivosFijosContabilidadController>.Instance));
    }

    public LiquidacionIgvController CrearLiquidacionIgvController()
    {
        var da = new DAAsientoContable(Db, NullLogger<DAAsientoContable>.Instance, Scope);
        var manual = new AsientoManualReversionService(Db, Scope, da, NullLogger<AsientoManualReversionService>.Instance);
        var svc = new LiquidacionIgvService(Db, Scope, da, manual, NullLogger<LiquidacionIgvService>.Instance);
        return ConCtx(new LiquidacionIgvController(svc, NullLogger<LiquidacionIgvController>.Instance));
    }

    public LibrosElectronicosPleSireController CrearLibrosElectronicosController()
    {
        var daLibro = new DALibrosContables(Db, Scope);
        var svc = new LibrosElectronicosPleSireService(Db, Scope, daLibro, NullLogger<LibrosElectronicosPleSireService>.Instance);
        return ConCtx(new LibrosElectronicosPleSireController(svc, NullLogger<LibrosElectronicosPleSireController>.Instance));
    }

    public OrdenCompraBackController CrearOrdenCompraController() => ConCtx(new OrdenCompraBackController(new DAOrdenCompra(Db, Scope), Db));

    public SolicitudCotizacionBackController CrearSolicitudCotizacionController() =>
        ConCtx(new SolicitudCotizacionBackController(new DASolicitudCotizacion(Db, new DAOrdenCompra(Db, Scope), Scope), Db));

    public SolicitudPedidoBackController CrearSolicitudPedidoController() =>
        ConCtx(new SolicitudPedidoBackController(new DASolicitudPedido(Db, Scope), NullLogger<SolicitudPedidoBackController>.Instance));

    public SolicitudesAreaController CrearSolicitudesAreaController() =>
        ConCtx(new SolicitudesAreaController(new DASolicitudPedido(Db, Scope), new DACatalogosCompartidos(Db, Scope), Db, Scope, NullLogger<SolicitudesAreaController>.Instance));

    public RecepcionesController CrearRecepcionesController()
    {
        var da = new DARecepcion(Db, Scope);
        var sunat = new SunatSimulado();
        return ConCtx(new RecepcionesController(
            da,
            new DARecepcionDocumental(Db, da, sunat, Scope),
            new DAConteoRecepcion(Db, da),
            new DAInspeccionCalidad(Db, da),
            new DAComprobanteRecepcion(Db, da),
            new DACierreRecepcion(Db, da, Scope),
            new DASimulacionFacturaProveedor(Db, Scope, NullLogger<DASimulacionFacturaProveedor>.Instance),
            new DummyHostEnv(),
            NullLogger<RecepcionesController>.Instance));
    }

    public FacturasProveedorIntegracionController CrearFacturasIntegracionController() =>
        ConCtx(new FacturasProveedorIntegracionController(Db, new LectorFacturaXmlService(), Scope));

    public ActivosFijosController CrearActivosFijosController() =>
        ConCtx(new ActivosFijosController(new DAActivoFijo(Db, Scope)));

    public PedidoReposicionBackController CrearPedidoReposicionController() =>
        ConCtx(new PedidoReposicionBackController(new DAPedidoReposicion(Db, Scope)));

    public DespachoBackController CrearDespachoController() =>
        ConCtx(new DespachoBackController(new DADespacho(Db, Scope, NullLogger<DADespacho>.Instance)));

    public static async Task<TerritorialFixture> CrearAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        await using (var fkCmd = conn.CreateCommand())
        {
            fkCmd.CommandText = "PRAGMA foreign_keys = OFF;";
            await fkCmd.ExecuteNonQueryAsync();
        }
        var db = new SqliteScopeDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
        var bloques = db.Database.GenerateCreateScript().Replace("\r\n", "\n").Split(";\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var bloque in bloques)
        {
            var trimmed = bloque.TrimStart();
            if (trimmed.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase))
            {
                var ddl = Regex.Replace(bloque, @",\s*CONSTRAINT ""CK_[^""]+"" CHECK \([^\n]*(?:CONVERT|ISNULL|DATEDIFF|GETDATE|LEN\(|YEAR\(|MONTH\(|TRY_CONVERT)[^\n]*", string.Empty, RegexOptions.IgnoreCase)
                    .Replace("nvarchar(max)", "TEXT", StringComparison.OrdinalIgnoreCase)
                    .Replace("varbinary(max)", "BLOB", StringComparison.OrdinalIgnoreCase)
                    .Replace("\"RowVersion\" BLOB NOT NULL", "\"RowVersion\" BLOB NOT NULL DEFAULT (X'0100000000000001')", StringComparison.OrdinalIgnoreCase);
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = ddl + ";";
                await cmd.ExecuteNonQueryAsync();
            }
        }

        var fx = new TerritorialFixture(db, conn);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 9501, Nombre = "User1", Apellidos = "S1", Correo = "u1@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 9502, Nombre = "User2", Apellidos = "S1S2", Correo = "u2@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 9503, Nombre = "Auditor", Apellidos = "Global", Correo = "aud@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 9504, Nombre = "Pruebas", Apellidos = "Global", Correo = "pr@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Sucursal.AddRange(
            new Sucursal { Id = 1, Codigo = "SUC-1", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Sucursal { Id = 2, Codigo = "SUC-2", Nombre = "Sucursal 2", TipoSucursal = "CEDI", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Sucursal { Id = 3, Codigo = "SUC-3", Nombre = "Sucursal 3", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.UsuarioSucursal.AddRange(
            new UsuarioSucursal { UsuarioId = 9501, SucursalId = 1, EsPrincipal = true, PuedeConsultar = true, PuedeOperar = true, FechaInicio = ahora.AddDays(-5), Habilitado = true },
            new UsuarioSucursal { UsuarioId = 9502, SucursalId = 1, EsPrincipal = true, PuedeConsultar = true, PuedeOperar = true, FechaInicio = ahora.AddDays(-5), Habilitado = true },
            new UsuarioSucursal { UsuarioId = 9502, SucursalId = 2, EsPrincipal = false, PuedeConsultar = true, PuedeOperar = true, FechaInicio = ahora.AddDays(-5), Habilitado = true });

        Db.Almacen.AddRange(
            new Almacen { Id = 101, Codigo = "ALM-1", Nombre = "Almacén 1", TipoAlmacen = "TIENDA", Direccion = "Dir 1", Ubigeo = "150101", SucursalId = 1, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Almacen { Id = 102, Codigo = "ALM-2", Nombre = "Almacén 2", TipoAlmacen = "CEDI", Direccion = "Dir 2", Ubigeo = "150101", SucursalId = 2, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Almacen { Id = 103, Codigo = "ALM-3", Nombre = "Almacén 3", TipoAlmacen = "TIENDA", Direccion = "Dir 3", Ubigeo = "150101", SucursalId = 3, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.ZonaAlmacen.AddRange(
            new ZonaAlmacen { Id = 1, AlmacenId = 101, Codigo = "Z1", Nombre = "Zona 1", CondicionAmbiente = "SECO", Activo = true, Habilitado = true },
            new ZonaAlmacen { Id = 2, AlmacenId = 102, Codigo = "Z2", Nombre = "Zona 2", CondicionAmbiente = "SECO", Activo = true, Habilitado = true });

        Db.UbicacionAnaquel.AddRange(
            new UbicacionAnaquel { Id = 1, ZonaAlmacenId = 1, CodigoUbicacion = "U-1", Activo = true, Habilitado = true },
            new UbicacionAnaquel { Id = 2, ZonaAlmacenId = 2, CodigoUbicacion = "U-2", Activo = true, Habilitado = true });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.UnidadMedida.Add(new UnidadMedida { Id = 1, CodigoSunat = "NIU", Nombre = "Unidad", Abreviatura = "UND", Activo = true, Habilitado = true });
        Db.CategoriaProducto.Add(new CategoriaProducto { Id = 1, Codigo = "CAT1", Nombre = "Cat 1", CondicionAlmacenamientoDefault = "SECO", Activo = true, Habilitado = true });
        Db.Producto.Add(new Producto { Id = 1, SKU = "SKU-001", Nombre = "Producto 1", CategoriaProductoId = 1, UnidadMedidaId = 1, TipoCatalogo = "MATERIAL", Activo = true, Habilitado = true });
        Db.Lote.Add(new Lote { Id = 1, CodigoLote = "L-001", ProductoId = 1, FechaVencimiento = ahora.AddDays(15), Activo = true, Habilitado = true });

        Db.StockUbicacion.AddRange(
            new StockUbicacion { Id = 1, ProductoId = 1, AlmacenId = 101, UbicacionAnaquelId = 1, LoteId = 1, CantidadFisica = 10, CantidadDisponible = 10, Habilitado = true },
            new StockUbicacion { Id = 2, ProductoId = 1, AlmacenId = 102, UbicacionAnaquelId = 2, LoteId = 1, CantidadFisica = 20, CantidadDisponible = 20, Habilitado = true });
        StockSuc2Id = 2;

        Db.MovimientoInventario.AddRange(
            new MovimientoInventario { Id = 1, ProductoId = 1, AlmacenId = 101, LoteId = 1, TipoMovimiento = "ENTRADA", Cantidad = 10, DocumentoReferencia = "OC-1", FechaMovimiento = ahora, Observacion = "Obs 1", Habilitado = true },
            new MovimientoInventario { Id = 2, ProductoId = 1, AlmacenId = 102, LoteId = 1, TipoMovimiento = "ENTRADA", Cantidad = 20, DocumentoReferencia = "OC-2", FechaMovimiento = ahora, Observacion = "Obs 2", Habilitado = true });

        Db.Kardex.AddRange(
            new Kardex { Id = 1, ProductoId = 1, AlmacenId = 101, MovimientoInventarioId = 1, FechaTransaccion = ahora, CantidadEntrada = 10, SaldoFisico = 10, CostoUnitario = 5m, CostoTotal = 50m, Habilitado = true },
            new Kardex { Id = 2, ProductoId = 1, AlmacenId = 102, MovimientoInventarioId = 2, FechaTransaccion = ahora, CantidadEntrada = 20, SaldoFisico = 20, CostoUnitario = 5m, CostoTotal = 100m, Habilitado = true });
        KardexSuc2Id = 2;

        Db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "C30", Nombre = "Crédito 30", DiasCredito = 30, CantidadCuotas = 1, Habilitado = true });
        Db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
        Db.Proveedor.AddRange(
            new Proveedor { ProveedorId = 1, Ruc = "20111222331", RazonSocial = "Prov 1", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Proveedor { ProveedorId = 2, Ruc = "20111222332", RazonSocial = "Prov 2", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Proveedor { ProveedorId = 3, Ruc = "20111222333", RazonSocial = "Prov 3", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Cliente.Add(new Cliente { ClienteId = 1, TipoDocumento = "RUC", NumeroDocumento = "20555666771", RazonSocial = "Cli 1", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        // Compras & Recepciones
        var oc1 = new OrdenCompra { Numero = "OC-2026-0001", ProveedorId = 1, TipoCompra = "MATERIAL", CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaEmision = DateOnly.FromDateTime(ahora), SucursalId = 1, Estado = EstadoOC.Enviada, ImporteTotal = 118m, Habilitado = true, CreadoPorUsuarioId = 9504 };
        var oc2 = new OrdenCompra { Numero = "OC-2026-0002", ProveedorId = 1, TipoCompra = "MATERIAL", CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaEmision = DateOnly.FromDateTime(ahora), SucursalId = 2, Estado = EstadoOC.Borrador, ImporteTotal = 118m, Habilitado = true, CreadoPorUsuarioId = 9504 };
        Db.OrdenCompra.AddRange(oc1, oc2);
        await Db.SaveChangesAsync();
        Oc1Id = oc1.Id;
        Oc2Id = oc2.Id;

        var rec1 = new Recepcion { Numero = "REC-2026-0001", OrdenCompraId = oc1.Id, ProveedorId = 1, SucursalId = 1, Estado = EstadoRecepcion.EnProceso, Habilitado = true, FechaLlegada = ahora };
        var rec2 = new Recepcion { Numero = "REC-2026-0002", OrdenCompraId = oc2.Id, ProveedorId = 1, SucursalId = 2, Estado = EstadoRecepcion.Conforme, FechaCierre = ahora, Habilitado = true, FechaLlegada = ahora };
        Db.Recepcion.AddRange(rec1, rec2);
        await Db.SaveChangesAsync();
        Rec1Id = rec1.Id;

        // Comprobantes Proveedor + CxP + Programación Pago
        var cp1 = new ComprobanteProveedor { ProveedorId = 1, TipoComprobanteCodigo = "FACTURA", Serie = "F001", Numero = "1", FechaEmision = DateOnly.FromDateTime(ahora), FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = 100m, Impuesto = 18m, ImporteTotal = 118m, OrdenCompraId = oc1.Id, RecepcionId = rec1.Id, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cp2 = new ComprobanteProveedor { ProveedorId = 1, TipoComprobanteCodigo = "FACTURA", Serie = "F002", Numero = "2", FechaEmision = DateOnly.FromDateTime(ahora), FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = 100m, Impuesto = 18m, ImporteTotal = 118m, OrdenCompraId = oc2.Id, RecepcionId = rec2.Id, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteProveedor.AddRange(cp1, cp2);
        await Db.SaveChangesAsync();
        Comp1Id = cp1.ComprobanteProveedorId;
        Comp2Id = cp2.ComprobanteProveedorId;

        var cxp1 = new CuentaPorPagar { Codigo = "CXP-1", ProveedorId = 1, ComprobanteProveedorId = cp1.ComprobanteProveedorId, FechaRegistro = DateOnly.FromDateTime(ahora), FechaVencimiento = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", TipoCambio = 1m, ImporteOriginal = 118m, ImporteMonedaBase = 118m, SaldoPendiente = 118m, Estado = EstadoCuentaPorPagar.Pendiente, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cxp2 = new CuentaPorPagar { Codigo = "CXP-2", ProveedorId = 1, ComprobanteProveedorId = cp2.ComprobanteProveedorId, FechaRegistro = DateOnly.FromDateTime(ahora), FechaVencimiento = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", TipoCambio = 1m, ImporteOriginal = 118m, ImporteMonedaBase = 118m, SaldoPendiente = 118m, Estado = EstadoCuentaPorPagar.Pendiente, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.CuentaPorPagar.AddRange(cxp1, cxp2);
        await Db.SaveChangesAsync();
        Cxp1Id = cxp1.CuentaPorPagarId;
        Cxp2Id = cxp2.CuentaPorPagarId;

        var cuo1 = new CuotaCuentaPorPagar { CuentaPorPagarId = cxp1.CuentaPorPagarId, NumeroCuota = 1, FechaVencimiento = DateOnly.FromDateTime(ahora), ImporteCuota = 118m, SaldoCuota = 118m, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cuo2 = new CuotaCuentaPorPagar { CuentaPorPagarId = cxp2.CuentaPorPagarId, NumeroCuota = 1, FechaVencimiento = DateOnly.FromDateTime(ahora), ImporteCuota = 118m, SaldoCuota = 118m, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.CuotaCuentaPorPagar.AddRange(cuo1, cuo2);

        var p1 = new ProgramacionPago { Codigo = "PRG-1", FechaProgramacion = DateOnly.FromDateTime(ahora), FechaPropuestaPago = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", ImporteTotal = 118m, Estado = EstadoProgramacionPago.Borrador, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var p2 = new ProgramacionPago { Codigo = "PRG-2", FechaProgramacion = DateOnly.FromDateTime(ahora), FechaPropuestaPago = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", ImporteTotal = 118m, Estado = EstadoProgramacionPago.Borrador, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ProgramacionPago.AddRange(p1, p2);
        await Db.SaveChangesAsync();
        Prog1Id = p1.ProgramacionPagoId;
        Prog2Id = p2.ProgramacionPagoId;

        Db.ProgramacionPagoDetalle.AddRange(
            new ProgramacionPagoDetalle { ProgramacionPagoId = p1.ProgramacionPagoId, CuentaPorPagarId = cxp1.CuentaPorPagarId, CuotaCuentaPorPagarId = cuo1.CuotaCuentaPorPagarId, ImporteProgramado = 118m, Prioridad = 1, Habilitado = true, FechaCreacion = ahora },
            new ProgramacionPagoDetalle { ProgramacionPagoId = p2.ProgramacionPagoId, CuentaPorPagarId = cxp2.CuentaPorPagarId, CuotaCuentaPorPagarId = cuo2.CuotaCuentaPorPagarId, ImporteProgramado = 118m, Prioridad = 1, Habilitado = true, FechaCreacion = ahora });

        // Solicitudes pedido + cotización
        var sp1 = new SolicitudPedido { Numero = "SP-2026-0001", AreaSolicitante = "S1", Tipo = "MATERIAL", Estado = "APROBADA", SucursalId = 1, Habilitado = true, FechaSolicitud = DateOnly.FromDateTime(ahora) };
        var sp2 = new SolicitudPedido { Numero = "SP-2026-0002", AreaSolicitante = "S2", Tipo = "MATERIAL", Estado = "APROBADA", SucursalId = 2, Habilitado = true, FechaSolicitud = DateOnly.FromDateTime(ahora) };
        Db.SolicitudPedido.AddRange(sp1, sp2);
        await Db.SaveChangesAsync();
        SolPed2Id = sp2.Id;

        var sc1 = new SolicitudCotizacion { Numero = "SC-2026-0001", FechaSolicitud = DateOnly.FromDateTime(ahora), FechaLimiteRespuesta = DateOnly.FromDateTime(ahora).AddDays(2), Estado = EstadoSolicitudCotizacion.Abierta, Habilitado = true };
        sc1.Solicitudes.Add(new SolicitudCotizacionSolicitud { SolicitudPedidoId = sp1.Id });
        var sc2 = new SolicitudCotizacion { Numero = "SC-2026-0002", FechaSolicitud = DateOnly.FromDateTime(ahora), FechaLimiteRespuesta = DateOnly.FromDateTime(ahora).AddDays(2), Estado = EstadoSolicitudCotizacion.Abierta, Habilitado = true };
        sc2.Solicitudes.Add(new SolicitudCotizacionSolicitud { SolicitudPedidoId = sp2.Id });
        Db.SolicitudCotizacion.AddRange(sc1, sc2);
        await Db.SaveChangesAsync();
        SolCot1Id = sc1.Id;
        SolCot2Id = sc2.Id;

        // Integración Facturas Proveedor
        var doc1 = new DocumentoProveedorRecibido { ProveedorId = 1, ComprobanteProveedorId = cp1.ComprobanteProveedorId, FechaRecepcionUtc = ahora, CanalRecepcion = CanalRecepcionDocumento.ApiProveedor, NombreArchivoOriginal = "f1.xml", ContenidoXml = "<Invoice/>", TipoContenido = "application/xml", TamanoBytes = 10, HashSha256 = "H1", EstadoProcesamiento = EstadoProcesamientoDocumento.Procesado, IdempotencyKey = "K1", FechaCreacion = ahora };
        var doc2 = new DocumentoProveedorRecibido { ProveedorId = 1, ComprobanteProveedorId = cp2.ComprobanteProveedorId, FechaRecepcionUtc = ahora, CanalRecepcion = CanalRecepcionDocumento.ApiProveedor, NombreArchivoOriginal = "f2.xml", ContenidoXml = "<Invoice/>", TipoContenido = "application/xml", TamanoBytes = 10, HashSha256 = "H2", EstadoProcesamiento = EstadoProcesamientoDocumento.Procesado, IdempotencyKey = "K2", FechaCreacion = ahora };
        var xmlPend2 = "<FacturaPrueba><FechaEmision>2026-11-20</FechaEmision><RucEmisor>20111222331</RucEmisor><RazonSocial>Prov 1</RazonSocial><TipoComprobante>FACTURA</TipoComprobante><Serie>F099</Serie><Numero>1</Numero><Moneda>PEN</Moneda><OrdenCompra>OC-2026-0002</OrdenCompra><Recepcion>REC-2026-0002</Recepcion><Subtotal>100.00</Subtotal><Impuesto>18.00</Impuesto><ImporteTotal>118.00</ImporteTotal><Detalle><CodigoProducto>SKU-001</CodigoProducto><Descripcion>Prod</Descripcion><Cantidad>1</Cantidad><PrecioUnitario>100.00</PrecioUnitario><Importe>100.00</Importe></Detalle></FacturaPrueba>";
        var doc2Pend = new DocumentoProveedorRecibido { ProveedorId = 1, ComprobanteProveedorId = null, FechaRecepcionUtc = ahora, CanalRecepcion = CanalRecepcionDocumento.ApiProveedor, NombreArchivoOriginal = "f2p.xml", ContenidoXml = xmlPend2, TipoContenido = "application/xml", TamanoBytes = 100, HashSha256 = "H3", EstadoProcesamiento = EstadoProcesamientoDocumento.PendienteAsociacion, IdempotencyKey = "K3", FechaCreacion = ahora };
        Db.DocumentoProveedorRecibido.AddRange(doc1, doc2, doc2Pend);
        await Db.SaveChangesAsync();
        DocRec2Id = doc2.DocumentoProveedorRecibidoId;
        DocRec2PendId = doc2Pend.DocumentoProveedorRecibidoId;

        // Tesorería (Cuentas bancarias, Fondos, Rendiciones, Movimientos, Transferencias, Comisiones)
        var ctaCont = new CuentaContable { CuentaContableId = 1, Codigo = "1041", Nombre = "Banco", NaturalezaCodigo = "DEUDORA", TipoCuenta = "ACTIVO", Nivel = 4, PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cta401 = new CuentaContable { CuentaContableId = 2, Codigo = "40111", Nombre = "IGV", NaturalezaCodigo = "DEUDORA", TipoCuenta = "PASIVO", Nivel = 5, PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cta404 = new CuentaContable { CuentaContableId = 3, Codigo = "40114", Nombre = "IGV Liq", NaturalezaCodigo = "ACREEDORA", TipoCuenta = "PASIVO", Nivel = 5, PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cta167 = new CuentaContable { CuentaContableId = 4, Codigo = "1673", Nombre = "IGV SF", NaturalezaCodigo = "DEUDORA", TipoCuenta = "ACTIVO", Nivel = 4, PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.CuentaContable.AddRange(ctaCont, cta401, cta404, cta167);
        var bco = new EntidadBancaria { EntidadBancariaId = 1, CodigoSbs = "0002", Nombre = "BCP", Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.EntidadBancaria.Add(bco);
        var cb1 = new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, NumeroCuenta = "001", Titular = "OneMASS", MonedaCodigo = "PEN", TipoCuentaCodigo = "CORRIENTE", CuentaContableId = 1, LimiteOperacion = 100000m, PermitePagos = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var cb2 = new CuentaBancaria { CuentaBancariaId = 2, EntidadBancariaId = 1, NumeroCuenta = "002", Titular = "OneMASS", MonedaCodigo = "PEN", TipoCuentaCodigo = "CORRIENTE", CuentaContableId = 1, LimiteOperacion = 100000m, PermitePagos = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.CuentaBancaria.AddRange(cb1, cb2);

        var ff1 = new FondoFijo { FondoFijoId = 1, Codigo = "FF-1", Nombre = "Fondo 1", SucursalId = 1, ResponsableUsuarioId = 9501, MonedaCodigo = "PEN", ImporteAutorizado = 500m, SaldoDisponible = 500m, CuentaContableId = 1, Estado = EstadoFondoFijo.Activo, FechaVigenciaDesde = DateOnly.FromDateTime(ahora), Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var ff2 = new FondoFijo { FondoFijoId = 2, Codigo = "FF-2", Nombre = "Fondo 2", SucursalId = 2, ResponsableUsuarioId = 9502, MonedaCodigo = "PEN", ImporteAutorizado = 500m, SaldoDisponible = 500m, CuentaContableId = 1, Estado = EstadoFondoFijo.Activo, FechaVigenciaDesde = DateOnly.FromDateTime(ahora), Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.FondoFijo.AddRange(ff1, ff2);
        await Db.SaveChangesAsync();
        Fondo2Id = ff2.FondoFijoId;

        var rend1 = new RendicionFondoFijo { Codigo = "R-1", FondoFijoId = 1, EntregaFondoFijoId = 1, SucursalId = 1, FechaRendicion = DateOnly.FromDateTime(ahora), ImporteEntregado = 50m, ImporteRendido = 50m, ImporteGastado = 50m, ImporteDevuelto = 0m, Estado = EstadoRendicionFondoFijo.Registrada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var rend2 = new RendicionFondoFijo { Codigo = "R-2", FondoFijoId = 2, EntregaFondoFijoId = 2, SucursalId = 2, FechaRendicion = DateOnly.FromDateTime(ahora), ImporteEntregado = 50m, ImporteRendido = 50m, ImporteGastado = 50m, ImporteDevuelto = 0m, Estado = EstadoRendicionFondoFijo.Registrada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.RendicionFondoFijo.AddRange(rend1, rend2);
        await Db.SaveChangesAsync();
        Rendicion2Id = rend2.RendicionFondoFijoId;

        var mb1 = new MovimientoBancario { Codigo = "MB-1", CuentaBancariaId = 1, SucursalId = 1, FechaOperacion = DateOnly.FromDateTime(ahora), FechaValor = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", TipoCambio = 1m, Importe = 100m, Abono = 100m, Referencia = "R1", Descripcion = "D1", Estado = EstadoMovimientoBancario.Confirmado, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var mb2 = new MovimientoBancario { Codigo = "MB-2", CuentaBancariaId = 2, SucursalId = 2, FechaOperacion = DateOnly.FromDateTime(ahora), FechaValor = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", TipoCambio = 1m, Importe = 100m, Abono = 100m, Referencia = "R2", Descripcion = "D2", Estado = EstadoMovimientoBancario.Confirmado, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.MovimientoBancario.AddRange(mb1, mb2);
        await Db.SaveChangesAsync();
        MovBco2Id = mb2.MovimientoBancarioId;

        var tr12 = new TransferenciaBancaria { Codigo = "T-12", CuentaOrigenId = 1, CuentaDestinoId = 2, SucursalOrigenId = 1, SucursalDestinoId = 2, Fecha = DateOnly.FromDateTime(ahora), MonedaOrigenCodigo = "PEN", MonedaDestinoCodigo = "PEN", TipoCambio = 1m, ImporteOrigen = 50m, ImporteDestino = 50m, Referencia = "TR1", Concepto = "C1", Estado = EstadoTransferenciaBancaria.Registrada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        var tr23 = new TransferenciaBancaria { Codigo = "T-23", CuentaOrigenId = 1, CuentaDestinoId = 2, SucursalOrigenId = 2, SucursalDestinoId = 3, Fecha = DateOnly.FromDateTime(ahora), MonedaOrigenCodigo = "PEN", MonedaDestinoCodigo = "PEN", TipoCambio = 1m, ImporteOrigen = 50m, ImporteDestino = 50m, Referencia = "TR2", Concepto = "C2", Estado = EstadoTransferenciaBancaria.Registrada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.TransferenciaBancaria.AddRange(tr12, tr23);
        await Db.SaveChangesAsync();
        Transf23Id = tr23.TransferenciaBancariaId;

        Db.ComisionBancaria.AddRange(
            new ComisionBancaria { Codigo = "COM-1", CuentaBancariaId = 1, SucursalId = 1, Fecha = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", TipoCambio = 1m, Importe = 10m, Referencia = "C1", Concepto = "Com 1", Estado = EstadoComisionBancaria.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new ComisionBancaria { Codigo = "COM-2", CuentaBancariaId = 2, SucursalId = 2, Fecha = DateOnly.FromDateTime(ahora), MonedaCodigo = "PEN", TipoCambio = 1m, Importe = 10m, Referencia = "C2", Concepto = "Com 2", Estado = EstadoComisionBancaria.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        // Activos fijos
        var clase = new ClaseActivo { Id = 1, Codigo = "EQ", Nombre = "Equipos", VidaUtilMeses = 60, PorcentajeDepreciacionAnual = 20m, CuentaContableActivo = "336", CuentaContableDepreciacion = "395", Activo = true, Habilitado = true };
        Db.ClaseActivo.Add(clase);
        var af1 = new ActivoFijo { CodigoPatrimonial = "AF-1", Nombre = "Equipo 1", ClaseActivoId = 1, AlmacenId = 101, CustodioResponsable = "C1", AreaUbicacion = "A1", DocumentoOrigen = "D1", FechaAdquisicion = ahora, ValorAdquisicion = 1000m, ValorNetoLibros = 1000m, Estado = "PENDIENTE_CAPITALIZAR", Activo = true, Habilitado = true };
        var af2 = new ActivoFijo { CodigoPatrimonial = "AF-2", Nombre = "Equipo 2", ClaseActivoId = 1, AlmacenId = 102, CustodioResponsable = "C2", AreaUbicacion = "A2", DocumentoOrigen = "D2", FechaAdquisicion = ahora, ValorAdquisicion = 1000m, ValorNetoLibros = 1000m, Estado = "PENDIENTE_CAPITALIZAR", Activo = true, Habilitado = true };
        Db.ActivoFijo.AddRange(af1, af2);
        await Db.SaveChangesAsync();
        Af1Id = af1.Id;
        Af2Id = af2.Id;

        // Nota: Crear controller después de UsarUsuario en cada método; aquí creamos controllers bajo demanda, así que si UsarUsuario se llama antes de crear los controllers están enlazados.
        // Pero en los tests 2, 2B, 3, 4 llamamos Crear...Controller() ANTES de UsarUsuario(). Redirigimos ConCtx dinámicamente? No, llamaremos UsarUsuario ANTES o mejor: Actualizamos UsarUsuario para que no importe, asignando ControllerContext en UsarUsuario no alcanza si no se registran; mejor en tests 2/2B/3/4 mover UsarUsuario ANTES o pasar el getter!

        // IGV & PLE/SIRE
        Db.PeriodoContable.AddRange(
            new PeriodoContable { Anio = 2026, Mes = 10, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        var paramIgv = new ParametrizacionTributariaIgv { TasaIgvPorcentaje = 18m, CuentaIgvDebitoFiscalId = 2, CuentaIgvCreditoFiscalId = 2, CuentaIgvPorPagarId = 3, CuentaSaldoFavorIgvId = 4, FechaInicioVigencia = new DateOnly(2026, 1, 1), Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ParametrizacionTributariaIgv.Add(paramIgv);
        await Db.SaveChangesAsync();

        var liqCons = new LiquidacionMensualIgv { Codigo = "IGV-CONS", Anio = 2026, Mes = 11, Periodo = "2026-11", SucursalId = null, ParametrizacionTributariaIgvId = paramIgv.ParametrizacionTributariaIgvId, TasaIgvAplicada = 18m, Estado = LiquidacionIgvConstantes.EstadoGenerada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.LiquidacionMensualIgv.Add(liqCons);
        await Db.SaveChangesAsync();
        LiqConsolidadaId = liqCons.LiquidacionMensualIgvId;

        Db.ConfiguracionLibroElectronico.Add(new ConfiguracionLibroElectronico { RucEmpresa = "20100100100", RazonSocialEmpresa = "ONEMASS SAC", Sistema = "PLE", CodigoLibro = "140100", NombreLibro = "Ventas", VersionEstructura = "5.0", CodigoOportunidad = "00", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        // Distribución: PedidoReposicion (101->102 y 102->103)
        var pr12 = new PedidoReposicion { Numero = "PR-2026-0001", AlmacenOrigenId = 101, AlmacenDestinoId = 102, Prioridad = "NORMAL", FechaPedido = DateOnly.FromDateTime(ahora), Estado = EstadoPedidoReposicion.Registrado, Habilitado = true, FechaCreacion = ahora };
        var pr23 = new PedidoReposicion { Numero = "PR-2026-0002", AlmacenOrigenId = 102, AlmacenDestinoId = 103, Prioridad = "NORMAL", FechaPedido = DateOnly.FromDateTime(ahora), Estado = EstadoPedidoReposicion.PorDespachar, Habilitado = true, FechaCreacion = ahora };
        Db.PedidoReposicion.AddRange(pr12, pr23);
        await Db.SaveChangesAsync();
        PedRep12Id = pr12.Id;
        PedRep23Id = pr23.Id;
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _conn.DisposeAsync();
    }
}

file sealed class SqliteScopeDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var prop in entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(DateTimeOffset) || p.PropertyType == typeof(DateTimeOffset?)))
                modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion(new DateTimeOffsetToBinaryConverter());

            foreach (var prop in entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?)))
                modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion<double>();
        }
    }
}

file sealed class DummyHostEnv : IHostEnvironment
{
    public string EnvironmentName { get; set; } = Environments.Development;
    public string ApplicationName { get; set; } = "ERP_ONEMASS_BACKEND";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = default!;
}
