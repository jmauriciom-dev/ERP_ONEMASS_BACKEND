using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Cobranzas;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Controllers.Ventas;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Ventas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase2SeguridadYLibrosTests
{
    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 500) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));

    // =========================================================================
    // SEGURIDAD, ROLES Y SEPARACIÓN DE FUNCIONES (Escenarios 43..49)
    // =========================================================================

    [Fact]
    public void Seguridad_MatrizRolesFase2_EnforceRestriccionesEnAccesoModulosApi()
    {
        var analistaCxc = UsuarioConRol(RolesErp.AnalistaCxc);
        var tesoreria = UsuarioConRol("EJECUTOR_TESORERIA");
        var contador = UsuarioConRol("CONTADOR");
        var auditor = UsuarioConRol(RolesErp.Auditor);
        var gerencia = UsuarioConRol(RolesErp.Gerencia);
        var admin = UsuarioConRol(RolesErp.Administrador);

        // 43. ANALISTA_CXC no contabiliza ni genera asientos ni confirma/aplica cobranzas
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-venta/1/generar-cuenta-por-cobrar"), "POST", analistaCxc));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cobranzas"), "POST", analistaCxc));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cuentas-por-cobrar"), "GET", analistaCxc));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/confirmar"), "POST", analistaCxc));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/aplicar"), "POST", analistaCxc));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/reconocimiento-venta/1"), "POST", analistaCxc));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/costo-venta/1"), "POST", analistaCxc));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/cobranza/1"), "POST", analistaCxc));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", analistaCxc));

        // 44. EJECUTOR_TESORERIA confirma y aplica cobranzas, pero NO contabiliza ni genera asientos
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/confirmar"), "POST", tesoreria));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/aplicar"), "POST", tesoreria));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/cobranza/1"), "POST", tesoreria));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", tesoreria));

        // 45. CONTADOR genera y contabiliza, pero NO registra/confirma/aplica cobranzas operativas ni genera CxC
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/reconocimiento-venta/1"), "POST", contador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/costo-venta/1"), "POST", contador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/destino-compra/1"), "POST", contador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/cobranza/1"), "POST", contador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", contador));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas"), "POST", contador));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/confirmar"), "POST", contador));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/aplicar"), "POST", contador));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-venta/1/generar-cuenta-por-cobrar"), "POST", contador));

        // 46. AUDITOR y GERENCIA solo lectura (no escriben)
        foreach (var sup in new[] { auditor, gerencia })
        {
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cuentas-por-cobrar"), "GET", sup));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cobranzas"), "GET", sup));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/ventas"), "GET", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/ventas"), "POST", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas"), "POST", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/aplicar"), "POST", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/reconocimiento-venta/1"), "POST", sup));
        }

        // 47. ADMIN_ERP no obtiene facultades financieras en Fase 2
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/ventas"), "GET", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/ventas"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cuentas-por-cobrar"), "GET", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-venta/1/generar-cuenta-por-cobrar"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cobranzas/1/confirmar"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/reconocimiento-venta/1"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/costo-venta/1"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/destino-compra/1"), "POST", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/cobranza/1"), "POST", admin));
    }

    [Fact]
    public void Seguridad_AtributosAuthorizeEnControladoresFase2_CoherentesConPolitica()
    {
        var authCobReg = typeof(CobranzaClienteController).GetMethod(nameof(CobranzaClienteController.Registrar))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.AnalistaCxc, authCobReg.Roles!);
        Assert.DoesNotContain("CONTADOR", authCobReg.Roles!);
        Assert.DoesNotContain(RolesErp.Administrador, authCobReg.Roles!);

        var authCobConf = typeof(CobranzaClienteController).GetMethod(nameof(CobranzaClienteController.Confirmar))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains("EJECUTOR_TESORERIA", authCobConf.Roles!);
        Assert.DoesNotContain("CONTADOR", authCobConf.Roles!);

        var authAsientoVenta = typeof(AsientoContableBackController).GetMethod(nameof(AsientoContableBackController.GenerarReconocimientoVenta))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains("CONTADOR", authAsientoVenta.Roles!);
        Assert.DoesNotContain(RolesErp.AnalistaCxc, authAsientoVenta.Roles!);
        Assert.DoesNotContain("EJECUTOR_TESORERIA", authAsientoVenta.Roles!);

        var authGenCxc = typeof(VentasController).GetMethod(nameof(VentasController.GenerarCuentaPorCobrar))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.AnalistaCxc, authGenCxc.Roles!);
        Assert.DoesNotContain(RolesErp.Administrador, authGenCxc.Roles!);

        var authListCxc = typeof(CuentaPorCobrarController).GetMethod(nameof(CuentaPorCobrarController.Listar))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.AnalistaCxc, authListCxc.Roles!);
        Assert.DoesNotContain(RolesErp.Administrador, authListCxc.Roles!);
    }

    [Fact]
    public async Task Seguridad_Territorialidad_SucursalA_NoOperaNiConsulta_SucursalB()
    {
        // Usuario autorizado únicamente para Sucursal 1
        await using var fx = await Fase2Fixture.CrearInMemoryAsync(sucursalesPermitidas: [1]);

        // 48. Intentar registrar venta en Almacén de Sucursal 2 -> 403 AlcanceSucursalException
        var exVentaSucB = await Assert.ThrowsAsync<AlcanceSucursalException>(() => fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc2Id, // Pertenece a Sucursal 2
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F002",
            Numero = "00000001",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 1, PrecioUnitario = 100m }]
        }, 101));
        Assert.Equal(TipoErrorAlcanceSucursal.AccesoDenegado, exVentaSucB.Tipo);

        // Crear venta en Sucursal 2 temporalmente con alcance global, luego restringir a Sucursal 1
        fx.Scope.Permitidas = null;
        var ventaSuc2 = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc2Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F002",
            Numero = "00000002",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 1, PrecioUnitario = 100m }]
        }, 101);
        var cxcSuc2 = await fx.Cxc.GenerarDesdeComprobanteAsync(ventaSuc2.Comprobante!.ComprobanteVentaId, 101);

        // Restringir nuevamente a Sucursal 1
        fx.Scope.Permitidas = [1];

        var exGetCxc = await Assert.ThrowsAsync<AlcanceSucursalException>(() => fx.Cxc.ObtenerPorIdAsync(cxcSuc2.CuentaPorCobrarId));
        Assert.Equal(TipoErrorAlcanceSucursal.AccesoDenegado, exGetCxc.Tipo);

        var exCobSuc2 = await Assert.ThrowsAsync<AlcanceSucursalException>(() => fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal2Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 50m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "REF-SUC2-DENIED"
        }, 101));
        Assert.Equal(TipoErrorAlcanceSucursal.AccesoDenegado, exCobSuc2.Tipo);
    }

    [Fact]
    public async Task Seguridad_SeparacionDeFunciones_CreadorNoConfirma_Y_EjecutorNoContabiliza()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F003",
            Numero = "00000001",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 1, PrecioUnitario = 100m }]
        }, 201);
        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, 201);

        var cob = await fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 118m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "SOD-REF-01"
        }, 201);

        // 49a. Creador (201) NO puede confirmar su propia cobranza -> 403
        var exMismoConf = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cobranzas.ConfirmarAsync(cob.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob.RowVersion }, 201));
        Assert.Equal(TipoErrorFase2.NoAutorizado, exMismoConf.Tipo);

        // Confirmar y aplicar con usuario 202 (Tesorería)
        var conf = await fx.Cobranzas.ConfirmarAsync(cob.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob.RowVersion }, 202);
        var ap = await fx.Cobranzas.AplicarAsync(cob.CobranzaClienteId, new AplicarCobranzaDto
        {
            RowVersionCobranza = conf.RowVersion,
            Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, ImporteAplicado = 118m, RowVersionCuentaPorCobrar = cxc.RowVersion }]
        }, 202);

        // 49b. Usuario 202 (quien confirmó/aplicó) NO puede generar el asiento contable -> 403
        var exMismoGen = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.CobranzaContable.GenerarAsientoCobranzaAsync(ap.CobranzaClienteId, 202));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exMismoGen.Tipo);

        // Usuario 203 (Contador) genera el asiento, pero usuario 202 tampoco puede contabilizarlo -> 403
        var aCob = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(ap.CobranzaClienteId, 203);
        var exMismoPost = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.DaAsiento.ContabilizarAsync(aCob.AsientoContableId, 202, new ContabilizarAsientoDto { RowVersion = aCob.RowVersionAsiento }));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exMismoPost.Tipo);

        // Usuario 203 sí puede contabilizarlo
        var posted = await fx.DaAsiento.ContabilizarAsync(aCob.AsientoContableId, 203, new ContabilizarAsientoDto { RowVersion = aCob.RowVersionAsiento });
        Assert.Equal("Contabilizado", posted.Estado);
    }

    // =========================================================================
    // INTEGRACIÓN CON LIBRO DIARIO, MAYOR, BALANCE Y CONCILIACIÓN 1212 (50..53)
    // =========================================================================

    [Fact]
    public async Task LibrosContables_IntegracionCompletaFase2_DiarioMayorBalanceYConciliacionAuxiliar1212()
    {
        await using var fx = await Fase2Fixture.CrearSqliteAsync();
        var hoy = HoraPeru.Hoy();

        // 1. Venta al crédito: Base 100.00, IGV 18.00, Total 118.00; Costo Kardex = 2 * 30 = 60.00
        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F010",
            Numero = "00000001",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 2, PrecioUnitario = 50m, AfectoIgv = true }]
        }, 301);

        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, 301);

        // 2. Generar y contabilizar Reconocimiento de Venta + Costo de Venta + Destino de Compra (7.70)
        var aVenta = await fx.ReconocimientoVenta.ReconocerVentaAsync(venta.Comprobante.ComprobanteVentaId, 303);
        var aCosto = await fx.CostoVenta.GenerarCostoVentaAsync(venta.VentaId, 303);
        var compMatId = await fx.SembrarCompraReconocidaAsync("MATERIAL", 7.70m, 1.39m, conIngresoValorizado: true);
        var aDestino = await fx.DestinoCompra.GenerarDestinoCompraAsync(compMatId, 303);

        await fx.DaAsiento.ContabilizarAsync(aVenta.AsientoContableId, 303, new ContabilizarAsientoDto { RowVersion = aVenta.RowVersionAsiento });
        await fx.DaAsiento.ContabilizarAsync(aCosto.AsientoContableId, 303, new ContabilizarAsientoDto { RowVersion = aCosto.RowVersionAsiento });
        await fx.DaAsiento.ContabilizarAsync(aDestino.AsientoContableId, 303, new ContabilizarAsientoDto { RowVersion = aDestino.RowVersionAsiento });

        // 3. Cobranza parcial de 50.00 -> saldo CxC = 68.00
        var cob1 = await fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 50m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "LIBROS-COB-01"
        }, 301);
        var cob1Conf = await fx.Cobranzas.ConfirmarAsync(cob1.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob1.RowVersion }, 302);
        var cob1Ap = await fx.Cobranzas.AplicarAsync(cob1.CobranzaClienteId, new AplicarCobranzaDto
        {
            RowVersionCobranza = cob1Conf.RowVersion,
            Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, ImporteAplicado = 50m, RowVersionCuentaPorCobrar = cxc.RowVersion }]
        }, 302);
        var aCob1 = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(cob1Ap.CobranzaClienteId, 303);
        await fx.DaAsiento.ContabilizarAsync(aCob1.AsientoContableId, 303, new ContabilizarAsientoDto { RowVersion = aCob1.RowVersionAsiento });

        // 50. Libro Diario contiene venta, costo, destino y cobranza
        var diario = await fx.DaLibros.ConsultarLibroDiarioAsync(new LibroDiarioFiltroDto { Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, TamanoPagina = 100 });
        Assert.Contains(diario.Items, i => i.TipoOperacionCodigo == DAParametrizacionContable.VentaMercaderia);
        Assert.Contains(diario.Items, i => i.TipoOperacionCodigo == DAParametrizacionContable.CostoVenta);
        Assert.Contains(diario.Items, i => i.TipoOperacionCodigo == DAParametrizacionContable.DestinoCompraMercaderia);
        Assert.Contains(diario.Items, i => i.TipoOperacionCodigo == DAParametrizacionContable.CobranzaCliente);
        Assert.Equal(diario.TotalDebeConsulta, diario.TotalHaberConsulta);

        // 51 & 53. Libro Mayor 1212 concilia exactamente con auxiliar de CxC (68.00 == 68.00)
        var mayor1212 = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto { Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, CuentaCodigo = "1212" });
        var cta1212 = Assert.Single(mayor1212.Cuentas);
        Assert.Equal(118m, cta1212.MovimientoDebe);
        Assert.Equal(50m, cta1212.MovimientoHaber);
        Assert.Equal(68m, cta1212.SaldoFinal);

        var auxiliarCxc = (await fx.Cxc.ListarAsync(sucursalId: 1)).Sum(x => x.SaldoPendiente);
        Assert.Equal(cta1212.SaldoFinal, auxiliarCxc);

        // Mayor 1041 = 50.00, 7011 = 100.00, 6911 = 60.00, 611 = 7.70
        var mayor1041 = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto { Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, CuentaCodigo = "1041" });
        Assert.Equal(50m, Assert.Single(mayor1041.Cuentas).SaldoFinal);

        // 52. Balance de Comprobación continúa cuadrado
        var balance = await fx.DaLibros.ConsultarBalanceComprobacionAsync(new BalanceComprobacionFiltroDto { Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1 });
        Assert.True(balance.CuadraMovimientos);
        Assert.True(balance.CuadraSaldos);
        Assert.Equal(balance.TotalMovimientoDebe, balance.TotalMovimientoHaber);
        Assert.Equal(balance.TotalSaldoFinalDebe, balance.TotalSaldoFinalHaber);

        // 4. Cobranza final de 68.00 -> Auxiliar CxC = 0.00 == Mayor 1212 = 0.00
        var cxcPostParcial = await fx.Cxc.ObtenerPorIdAsync(cxc.CuentaPorCobrarId);
        var cob2 = await fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 68m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "LIBROS-COB-02"
        }, 301);
        var cob2Conf = await fx.Cobranzas.ConfirmarAsync(cob2.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob2.RowVersion }, 302);
        var cob2Ap = await fx.Cobranzas.AplicarAsync(cob2.CobranzaClienteId, new AplicarCobranzaDto
        {
            RowVersionCobranza = cob2Conf.RowVersion,
            Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, ImporteAplicado = 68m, RowVersionCuentaPorCobrar = cxcPostParcial!.RowVersion }]
        }, 302);
        var aCob2 = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(cob2Ap.CobranzaClienteId, 303);
        await fx.DaAsiento.ContabilizarAsync(aCob2.AsientoContableId, 303, new ContabilizarAsientoDto { RowVersion = aCob2.RowVersionAsiento });

        var mayor1212Final = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto { Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, CuentaCodigo = "1212" });
        Assert.Equal(0m, Assert.Single(mayor1212Final.Cuentas).SaldoFinal);
        Assert.Equal(0m, (await fx.Cxc.ListarAsync(sucursalId: 1)).Sum(x => x.SaldoPendiente));

        var balanceFinal = await fx.DaLibros.ConsultarBalanceComprobacionAsync(new BalanceComprobacionFiltroDto { Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1 });
        Assert.True(balanceFinal.CuadraMovimientos);
        Assert.True(balanceFinal.CuadraSaldos);
    }
}
