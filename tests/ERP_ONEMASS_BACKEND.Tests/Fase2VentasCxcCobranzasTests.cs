using System.Reflection;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.DTOs.Ventas;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Cobranzas;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase2VentasCxcCobranzasTests
{
    private const int UserCxc = 101;
    private const int UserTesoreria = 102;
    private const int UserContador = 103;

    // =========================================================================
    // CUENTAS POR COBRAR (Escenarios 1..9)
    // =========================================================================

    [Fact]
    public async Task VentaCredito_GeneraCxc_Cuotas_MovimientoInicial_Auditoria_Y_NoDuplica()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        // Venta al crédito (2 cuotas, 30 días): Base 100.00 + IGV 18.00 = Total 118.00
        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCredito2CuotasId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000001",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 2, PrecioUnitario = 50m, AfectoIgv = true }]
        }, UserCxc);

        Assert.Equal(100m, venta.Subtotal);
        Assert.Equal(18m, venta.Impuesto);
        Assert.Equal(118m, venta.ImporteTotal);
        Assert.NotNull(venta.Comprobante);

        // 1. Genera una CxC
        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, UserCxc);
        Assert.Equal("Pendiente", cxc.Estado);
        Assert.Equal(118m, cxc.ImporteOriginal);
        Assert.Equal(118m, cxc.SaldoPendiente);
        Assert.Equal(fx.Sucursal1Id, cxc.SucursalId);

        // 3. Crea 2 cuotas que suman exactamente ImporteOriginal
        Assert.Equal(2, cxc.Cuotas.Count);
        Assert.Equal(118m, cxc.Cuotas.Sum(q => q.ImporteCuota));
        Assert.Equal(118m, cxc.Cuotas.Sum(q => q.SaldoCuota));

        // 5. Fecha de vencimiento >= FechaRegistro
        Assert.True(cxc.FechaVencimiento >= cxc.FechaRegistro);
        Assert.All(cxc.Cuotas, q => Assert.True(q.FechaVencimiento >= cxc.FechaRegistro));

        // 7 & 8. Auditoría y RowVersion
        Assert.Equal(UserCxc, cxc.CreadoPorUsuarioId);
        Assert.NotEqual(default, cxc.FechaCreacion);
        Assert.False(string.IsNullOrWhiteSpace(cxc.RowVersion));

        // 4. Crea movimiento inicial RegistroInicial
        var movs = await fx.Cxc.ListarMovimientosAsync(cxc.CuentaPorCobrarId);
        var movInicial = Assert.Single(movs);
        Assert.Equal("RegistroInicial", movInicial.TipoMovimiento);
        Assert.Equal(118m, movInicial.Importe);
        Assert.Equal(0m, movInicial.SaldoAnterior);
        Assert.Equal(118m, movInicial.SaldoPosterior);
        Assert.Equal(UserCxc, movInicial.CreadoPorUsuarioId);

        // 2. No duplica CxC
        var exDup = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante.ComprobanteVentaId, UserCxc));
        Assert.Equal(TipoErrorFase2.Conflicto, exDup.Tipo);
    }

    [Fact]
    public async Task VentaContado_GeneraCxcTransitoriaConUnaCuotaYVencimientoHoy()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondContadoId,
            TipoComprobanteCodigo = "BOLETA",
            Serie = "B001",
            Numero = "00000010",
            MonedaCodigo = "PEN",
            FechaVenta = HoraPeru.Hoy().AddDays(-3), // Fecha pasada: debe acotarse >= FechaRegistro
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 1, PrecioUnitario = 100m, AfectoIgv = true }]
        }, UserCxc);

        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, UserCxc);
        Assert.Single(cxc.Cuotas);
        Assert.Equal(HoraPeru.Hoy(), cxc.FechaRegistro);
        Assert.Equal(cxc.FechaRegistro, cxc.FechaVencimiento);
        Assert.Equal(cxc.FechaRegistro, cxc.Cuotas[0].FechaVencimiento);
    }

    [Fact]
    public async Task VentaAnulada_Y_Anticipo_NoGeneranCxc()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        var ventaAnulable = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000002",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 1, PrecioUnitario = 50m }]
        }, UserCxc);

        await fx.Ventas.AnularVentaAsync(ventaAnulable.VentaId, new AnularVentaDto { RowVersion = ventaAnulable.RowVersion, Motivo = "Error de digitación" }, UserCxc);

        var exAnulada = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cxc.GenerarDesdeComprobanteAsync(ventaAnulable.Comprobante!.ComprobanteVentaId, UserCxc));
        Assert.Equal(TipoErrorFase2.Conflicto, exAnulada.Tipo);

        // Anticipo
        var anticipo = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondContadoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000003",
            MonedaCodigo = "PEN",
            EsAnticipo = true,
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 1, PrecioUnitario = 50m }]
        }, UserCxc);

        var exAnticipo = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cxc.GenerarDesdeComprobanteAsync(anticipo.Comprobante!.ComprobanteVentaId, UserCxc));
        Assert.Equal(TipoErrorFase2.NoProcesable, exAnticipo.Tipo);
    }

    // =========================================================================
    // RECONOCIMIENTO CONTABLE DE VENTA (Escenarios 10..15)
    // =========================================================================

    [Fact]
    public async Task ReconocimientoVenta_GeneraAsientoCuadrado_1212_7011_40111_E_Idempotente()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000100",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 2, PrecioUnitario = 50m, AfectoIgv = true }]
        }, UserCxc);

        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, UserCxc);

        // 10..14. Reconocimiento venta: Debe 1212 (118.00), Haber 7011 (100.00), Haber 40111 (18.00)
        var rec1 = await fx.ReconocimientoVenta.ReconocerVentaAsync(venta.Comprobante.ComprobanteVentaId, UserContador);
        Assert.Equal("CREADO", rec1.TipoResultado);
        Assert.Equal("Propuesto", rec1.Estado);
        Assert.Equal(118m, rec1.TotalDebe);
        Assert.Equal(118m, rec1.TotalHaber);
        Assert.Equal(3, rec1.Detalles.Count);
        Assert.Contains(rec1.Detalles, d => d.CodigoCuenta == "1212" && d.Debe == 118m && d.Haber == 0m);
        Assert.Contains(rec1.Detalles, d => d.CodigoCuenta == "7011" && d.Debe == 0m && d.Haber == 100m);
        Assert.Contains(rec1.Detalles, d => d.CodigoCuenta == "40111" && d.Debe == 0m && d.Haber == 18m);

        var cxcActualizada = await fx.Cxc.ObtenerPorIdAsync(cxc.CuentaPorCobrarId);
        Assert.Equal(rec1.AsientoContableId, cxcActualizada!.AsientoReconocimientoId);

        // 15. Idempotencia
        var rec2 = await fx.ReconocimientoVenta.ReconocerVentaAsync(venta.Comprobante.ComprobanteVentaId, UserContador);
        Assert.Equal("EXISTENTE", rec2.TipoResultado);
        Assert.Equal(rec1.AsientoContableId, rec2.AsientoContableId);
    }

    // =========================================================================
    // COSTO DE VENTA (Escenarios 16..21)
    // =========================================================================

    [Fact]
    public async Task CostoVenta_DerivaDeKardexValorizado_NoPrecioVenta_Cuadra_E_Idempotente()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        // El KardexValorizado inicial tiene costo unitario = 30.00; precio de venta = 50.00 (cantidad 2 -> costo 60.00, venta base 100.00)
        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000200",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 2, PrecioUnitario = 50m, AfectoIgv = true }]
        }, UserCxc);

        var cv1 = await fx.CostoVenta.GenerarCostoVentaAsync(venta.VentaId, UserContador);
        Assert.Equal("CREADO", cv1.TipoResultado);
        Assert.Equal(60m, cv1.CostoValorizadoTotal); // 2 * 30.00 (NO 2 * 50.00 = 100.00!)
        Assert.Equal(60m, cv1.TotalDebe);
        Assert.Equal(60m, cv1.TotalHaber);
        Assert.Contains(cv1.Detalles, d => d.CodigoCuenta == "6911" && d.Debe == 60m && d.Haber == 0m);
        Assert.Contains(cv1.Detalles, d => d.CodigoCuenta == "2011" && d.Debe == 0m && d.Haber == 60m);

        // Idempotencia
        var cv2 = await fx.CostoVenta.GenerarCostoVentaAsync(venta.VentaId, UserContador);
        Assert.Equal("EXISTENTE", cv2.TipoResultado);
        Assert.Equal(cv1.AsientoContableId, cv2.AsientoContableId);
    }

    [Fact]
    public async Task CostoVenta_SinCostoValorizadoEnKardex_Devuelve422NoProcesable()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        // ProductoSinCosto no tiene KardexValorizado ni Kardex
        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000201",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoSinCostoId, Cantidad = 1, PrecioUnitario = 80m, AfectoIgv = true }]
        }, UserCxc);

        var ex = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.CostoVenta.GenerarCostoVentaAsync(venta.VentaId, UserContador));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, ex.Tipo);
    }

    // =========================================================================
    // DESTINO DE COMPRA (Escenarios 22..26)
    // =========================================================================

    [Fact]
    public async Task DestinoCompra_Mercaderia_2011Debe_611Haber_Cuadra_NoDuplica_Y_RechazaServicio()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        // Sembrar compra MATERIAL con recepción Conforme, ingreso valorizado y reconocimiento 6011/40111/4212
        var compMaterialId = await fx.SembrarCompraReconocidaAsync(tipoCompra: "MATERIAL", subtotal: 7.70m, impuesto: 1.39m, conIngresoValorizado: true);

        var des1 = await fx.DestinoCompra.GenerarDestinoCompraAsync(compMaterialId, UserContador);
        Assert.Equal("CREADO", des1.TipoResultado);
        Assert.Equal(7.70m, des1.ImporteBase); // Solo base, SIN IGV
        Assert.Equal(7.70m, des1.TotalDebe);
        Assert.Equal(7.70m, des1.TotalHaber);
        Assert.Contains(des1.Detalles, d => d.CodigoCuenta == "2011" && d.Debe == 7.70m && d.Haber == 0m);
        Assert.Contains(des1.Detalles, d => d.CodigoCuenta == "611" && d.Debe == 0m && d.Haber == 7.70m);

        // No duplica
        var des2 = await fx.DestinoCompra.GenerarDestinoCompraAsync(compMaterialId, UserContador);
        Assert.Equal("EXISTENTE", des2.TipoResultado);
        Assert.Equal(des1.AsientoContableId, des2.AsientoContableId);

        // Servicio -> 422
        var compServicioId = await fx.SembrarCompraReconocidaAsync(tipoCompra: "SERVICIO", subtotal: 100m, impuesto: 18m, conIngresoValorizado: false);
        var exServ = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.DestinoCompra.GenerarDestinoCompraAsync(compServicioId, UserContador));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exServ.Tipo);
    }

    // =========================================================================
    // COBRANZAS PARCIALES, TOTALES Y ASIENTO DE COBRANZA (Escenarios 27..42)
    // =========================================================================

    [Fact]
    public async Task Cobranza_ParcialYTotal_ActualizaSaldosCuotasEstados_ValidaDuplicidad_RowVersion_Y_Asiento()
    {
        await using var fx = await Fase2Fixture.CrearInMemoryAsync();

        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F001",
            Numero = "00000300",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 2, PrecioUnitario = 50m, AfectoIgv = true }]
        }, UserCxc);

        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, UserCxc);
        var cuotaId = cxc.Cuotas[0].CuotaCuentaPorCobrarId;

        // 27. Registro cobranza parcial 50.00
        var cob1 = await fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 50m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "  op-bcp-001  "
        }, UserCxc);
        Assert.Equal("Registrada", cob1.Estado);
        Assert.Equal("OP-BCP-001", cob1.Referencia);
        Assert.Equal(UserCxc, cob1.CreadoPorUsuarioId);

        // 28. Referencia duplicada -> 409
        var exDupRef = await Assert.ThrowsAsync<Fase2OperacionException>(() => fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 10m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "OP-BCP-001"
        }, UserCxc));
        Assert.Equal(TipoErrorFase2.Conflicto, exDupRef.Tipo);

        // Efectivo sin caja -> 422 (no usar 1041 para efectivo)
        var exEfectivo = await Assert.ThrowsAsync<Fase2OperacionException>(() => fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 10m,
            MedioPagoCodigo = "EFECTIVO",
            Referencia = "CAJA-001"
        }, UserCxc));
        Assert.Equal(TipoErrorFase2.NoProcesable, exEfectivo.Tipo);

        // 37. RowVersion obsoleto al confirmar -> 409
        var exRv = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cobranzas.ConfirmarAsync(cob1.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9]) }, UserTesoreria));
        Assert.Equal(TipoErrorFase2.Conflicto, exRv.Tipo);

        // Confirmar con usuario distinto (Tesorería)
        var cob1Conf = await fx.Cobranzas.ConfirmarAsync(cob1.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob1.RowVersion }, UserTesoreria);
        Assert.Equal("Confirmada", cob1Conf.Estado);
        Assert.Equal(UserTesoreria, cob1Conf.ConfirmadoPorUsuarioId);

        // 31. No permitir saldo negativo (aplicar 200 > 118 -> 422)
        var exSobre = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cobranzas.AplicarAsync(cob1.CobranzaClienteId, new AplicarCobranzaDto
            {
                RowVersionCobranza = cob1Conf.RowVersion,
                Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, CuotaCuentaPorCobrarId = cuotaId, ImporteAplicado = 200m, RowVersionCuentaPorCobrar = cxc.RowVersion }]
            }, UserTesoreria));
        Assert.Equal(TipoErrorFase2.NoProcesable, exSobre.Tipo);

        // 29, 33, 34. Aplicación parcial: 118 - 50 = 68 (ParcialmenteCobrada)
        var cob1Ap = await fx.Cobranzas.AplicarAsync(cob1.CobranzaClienteId, new AplicarCobranzaDto
        {
            RowVersionCobranza = cob1Conf.RowVersion,
            Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, CuotaCuentaPorCobrarId = cuotaId, ImporteAplicado = 50m, RowVersionCuentaPorCobrar = cxc.RowVersion }]
        }, UserTesoreria);
        Assert.Equal("Aplicada", cob1Ap.Estado);
        Assert.Equal(50m, cob1Ap.ImporteAplicado);
        Assert.Equal(UserTesoreria, cob1Ap.AplicadoPorUsuarioId);

        var cxcParcial = await fx.Cxc.ObtenerPorIdAsync(cxc.CuentaPorCobrarId);
        Assert.Equal("ParcialmenteCobrada", cxcParcial!.Estado);
        Assert.Equal(68m, cxcParcial.SaldoPendiente);
        Assert.Equal(68m, cxcParcial.Cuotas[0].SaldoCuota);
        Assert.Equal("ParcialmenteCobrada", cxcParcial.Cuotas[0].Estado);

        // 32. No aplicar dos veces la misma cobranza -> 409
        var exDobAp = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cobranzas.AplicarAsync(cob1.CobranzaClienteId, new AplicarCobranzaDto
            {
                RowVersionCobranza = cob1Ap.RowVersion,
                Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, CuotaCuentaPorCobrarId = cuotaId, ImporteAplicado = 50m, RowVersionCuentaPorCobrar = cxcParcial.RowVersion }]
            }, UserTesoreria));
        Assert.Equal(TipoErrorFase2.Conflicto, exDobAp.Tipo);

        // 30, 35. Segunda cobranza total: 68 - 68 = 0 (Cobrada) usando otra cuenta bancaria con cuenta contable 1042
        var cob2 = await fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 68m,
            MedioPagoCodigo = "DEPOSITO",
            CuentaBancariaId = fx.CuentaBancariaPenAltId, // Vinculada a cuenta contable 1042!
            Referencia = "OP-BBVA-002"
        }, UserCxc);
        var cob2Conf = await fx.Cobranzas.ConfirmarAsync(cob2.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob2.RowVersion }, UserTesoreria);
        var cob2Ap = await fx.Cobranzas.AplicarAsync(cob2.CobranzaClienteId, new AplicarCobranzaDto
        {
            RowVersionCobranza = cob2Conf.RowVersion,
            Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, CuotaCuentaPorCobrarId = cuotaId, ImporteAplicado = 68m, RowVersionCuentaPorCobrar = cxcParcial.RowVersion }]
        }, UserTesoreria);

        var cxcTotal = await fx.Cxc.ObtenerPorIdAsync(cxc.CuentaPorCobrarId);
        Assert.Equal("Cobrada", cxcTotal!.Estado);
        Assert.Equal(0m, cxcTotal.SaldoPendiente);
        Assert.Equal(0m, cxcTotal.Cuotas[0].SaldoCuota);
        Assert.Equal("Cobrada", cxcTotal.Cuotas[0].Estado);

        // 38, 39, 40, 42. Asiento de cobranza 1 (1041 Debe / 1212 Haber) e idempotencia
        var aCob1 = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(cob1Ap.CobranzaClienteId, UserContador);
        Assert.Equal("CREADO", aCob1.TipoResultado);
        Assert.Equal(50m, aCob1.TotalDebe);
        Assert.Equal(50m, aCob1.TotalHaber);
        Assert.Contains(aCob1.Detalles, d => d.CodigoCuenta == "1041" && d.Debe == 50m && d.Haber == 0m);
        Assert.Contains(aCob1.Detalles, d => d.CodigoCuenta == "1212" && d.Debe == 0m && d.Haber == 50m);

        var aCob1Rep = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(cob1Ap.CobranzaClienteId, UserContador);
        Assert.Equal("EXISTENTE", aCob1Rep.TipoResultado);
        Assert.Equal(aCob1.AsientoContableId, aCob1Rep.AsientoContableId);

        // 40. Asiento de cobranza 2 deriva cuenta contable 1042 directamente desde CuentaBancaria.CuentaContableId
        var aCob2 = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(cob2Ap.CobranzaClienteId, UserContador);
        Assert.Contains(aCob2.Detalles, d => d.CodigoCuenta == "1042" && d.Debe == 68m && d.Haber == 0m);
        Assert.Contains(aCob2.Detalles, d => d.CodigoCuenta == "1212" && d.Debe == 0m && d.Haber == 68m);

        // 41. Ningún DTO de entrada de cobranza acepta CuentaContableId desde el cliente
        Assert.Null(typeof(RegistrarCobranzaDto).GetProperty("CuentaContableId", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase));
        Assert.Null(typeof(AplicarCobranzaDto).GetProperty("CuentaContableId", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase));
    }

    // =========================================================================
    // PRUEBA RELACIONAL SQLITE (Checks, FKs e índices únicos filtrados)
    // =========================================================================

    [Fact]
    public async Task SqliteRelacional_EnforceChecks_IndicesUnicos_Y_FlujoCompletoFase2()
    {
        await using var fx = await Fase2Fixture.CrearSqliteAsync();

        // 1. Verificar CHECK físico CK_CuentaPorCobrar_Fechas (FechaVencimiento >= FechaRegistro)
        await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var cmd = fx.SqliteConnection!.CreateCommand();
            cmd.CommandText =
                "INSERT INTO CuentaPorCobrar (Codigo, ClienteId, ComprobanteVentaId, SucursalId, MonedaCodigo, TipoCambio, FechaRegistro, FechaVencimiento, ImporteOriginal, ImporteMonedaBase, SaldoPendiente, Estado, Bloqueada, FechaCreacion, Habilitado) " +
                "VALUES ('CHK-FECHAS', 1, 1, 1, 'PEN', 1, '2026-11-21', '2026-11-19', 100, 100, 100, 1, 0, '2026-11-21', 1);";
            await cmd.ExecuteNonQueryAsync();
        });

        // 2. Verificar CHECK físico CK_CuentaPorCobrar_Importes (SaldoPendiente >= 0)
        await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var cmd = fx.SqliteConnection!.CreateCommand();
            cmd.CommandText =
                "INSERT INTO CuentaPorCobrar (Codigo, ClienteId, ComprobanteVentaId, SucursalId, MonedaCodigo, TipoCambio, FechaRegistro, FechaVencimiento, ImporteOriginal, ImporteMonedaBase, SaldoPendiente, Estado, Bloqueada, FechaCreacion, Habilitado) " +
                "VALUES ('CHK-SALDO', 1, 1, 1, 'PEN', 1, '2026-11-21', '2026-11-21', 100, 100, -1, 1, 0, '2026-11-21', 1);";
            await cmd.ExecuteNonQueryAsync();
        });

        // 3. Flujo real en SQLite: Venta -> CxC -> Reconocimiento -> Costo -> Cobranza -> Aplicación
        var venta = await fx.Ventas.RegistrarVentaAsync(new CrearVentaDto
        {
            ClienteId = fx.ClienteId,
            AlmacenId = fx.AlmacenSuc1Id,
            CondicionPagoId = fx.CondCreditoId,
            TipoComprobanteCodigo = "FACTURA",
            Serie = "F009",
            Numero = "00000001",
            MonedaCodigo = "PEN",
            Lineas = [new CrearVentaLineaDto { ProductoId = fx.ProductoId, Cantidad = 2, PrecioUnitario = 50m, AfectoIgv = true }]
        }, UserCxc);

        var cxc = await fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante!.ComprobanteVentaId, UserCxc);
        Assert.Equal(118m, cxc.SaldoPendiente);

        // Índice único UX_CuentaPorCobrar_ComprobanteVenta_Activa bloquea duplicidad
        var exDupCxc = await Assert.ThrowsAsync<Fase2OperacionException>(() =>
            fx.Cxc.GenerarDesdeComprobanteAsync(venta.Comprobante.ComprobanteVentaId, UserCxc));
        Assert.Equal(TipoErrorFase2.Conflicto, exDupCxc.Tipo);

        var rec = await fx.ReconocimientoVenta.ReconocerVentaAsync(venta.Comprobante.ComprobanteVentaId, UserContador);
        Assert.Equal(118m, rec.TotalDebe);

        var cv = await fx.CostoVenta.GenerarCostoVentaAsync(venta.VentaId, UserContador);
        Assert.Equal(60m, cv.CostoValorizadoTotal);

        var cob = await fx.Cobranzas.RegistrarAsync(new RegistrarCobranzaDto
        {
            ClienteId = fx.ClienteId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            ImporteRecibido = 118m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaBancariaPenId,
            Referencia = "SQLITE-REF-01"
        }, UserCxc);

        var conf = await fx.Cobranzas.ConfirmarAsync(cob.CobranzaClienteId, new ConfirmarCobranzaDto { RowVersion = cob.RowVersion }, UserTesoreria);
        var ap = await fx.Cobranzas.AplicarAsync(cob.CobranzaClienteId, new AplicarCobranzaDto
        {
            RowVersionCobranza = conf.RowVersion,
            Aplicaciones = [new AplicacionCobranzaItemDto { CuentaPorCobrarId = cxc.CuentaPorCobrarId, ImporteAplicado = 118m, RowVersionCuentaPorCobrar = cxc.RowVersion }]
        }, UserTesoreria);

        Assert.Equal("Aplicada", ap.Estado);
        var cxcFinal = await fx.Cxc.ObtenerPorIdAsync(cxc.CuentaPorCobrarId);
        Assert.Equal("Cobrada", cxcFinal!.Estado);
        Assert.Equal(0m, cxcFinal.SaldoPendiente);

        var aCob = await fx.CobranzaContable.GenerarAsientoCobranzaAsync(ap.CobranzaClienteId, UserContador);
        Assert.Equal(118m, aCob.TotalDebe);
    }
}

/// <summary>
/// Fixture aislada compartida para pruebas de Fase 2 (InMemory o SQLite relacional, sin SQL Server operativo).
/// </summary>
internal sealed class Fase2Fixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection? SqliteConnection { get; }
    public StubSucursalScope Scope { get; }
    public VentasService Ventas { get; }
    public CuentaPorCobrarService Cxc { get; }
    public CobranzaService Cobranzas { get; }
    public MotorContableService Motor { get; }
    public ReconocimientoVentaService ReconocimientoVenta { get; }
    public CostoVentaService CostoVenta { get; }
    public DestinoCompraService DestinoCompra { get; }
    public CobranzaContableService CobranzaContable { get; }
    public DAAsientoContable DaAsiento { get; }
    public DALibrosContables DaLibros { get; }

    public int Sucursal1Id => 1;
    public int Sucursal2Id => 2;
    public int AlmacenSuc1Id => 1;
    public int AlmacenSuc2Id => 2;
    public int ClienteId => 1;
    public int ProductoId => 1;
    public int ProductoSinCostoId => 2;
    public int CondContadoId => 1;
    public int CondCreditoId => 2;
    public int CondCredito2CuotasId => 3;
    public int CuentaBancariaPenId => 1;
    public int CuentaBancariaPenAltId => 2;

    private Fase2Fixture(ApplicationDbContext db, SqliteConnection? sqlite, StubSucursalScope scope)
    {
        Db = db;
        SqliteConnection = sqlite;
        Scope = scope;
        Ventas = new VentasService(db, scope);
        Cxc = new CuentaPorCobrarService(db, scope);
        Cobranzas = new CobranzaService(db, scope);
        Motor = new MotorContableService(db, new GeneradorAsientoService(db), scope, NullLogger<MotorContableService>.Instance);
        ReconocimientoVenta = new ReconocimientoVentaService(db, Motor, scope);
        CostoVenta = new CostoVentaService(db, Motor, scope);
        DestinoCompra = new DestinoCompraService(db, Motor, scope);
        CobranzaContable = new CobranzaContableService(db, Motor, scope);
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        DaLibros = new DALibrosContables(db, scope);
    }

    public static async Task<Fase2Fixture> CrearInMemoryAsync(HashSet<int>? sucursalesPermitidas = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase2_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var db = new ApplicationDbContext(opts);
        var scope = new StubSucursalScope(sucursalesPermitidas);
        var fx = new Fase2Fixture(db, null, scope);
        await fx.SembrarBaseAsync();
        return fx;
    }

    public static async Task<Fase2Fixture> CrearSqliteAsync(HashSet<int>? sucursalesPermitidas = null)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options;
        var db = new SqliteFase2DbContext(opts);

        var bloques = db.Database.GenerateCreateScript()
            .Replace("\r\n", "\n")
            .Split(";\n\n", StringSplitOptions.RemoveEmptyEntries);

        foreach (var bloque in bloques)
        {
            var trimmed = bloque.TrimStart();
            if (trimmed.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase))
            {
                var ddl = Regex.Replace(
                    bloque,
                    @",\s*CONSTRAINT ""CK_[^""]+"" CHECK \([^\n]*(?:CONVERT|ISNULL|DATEDIFF|GETDATE|LEN\(|YEAR\(|MONTH\(|TRY_CONVERT)[^\n]*",
                    string.Empty,
                    RegexOptions.IgnoreCase)
                    .Replace("nvarchar(max)", "TEXT", StringComparison.OrdinalIgnoreCase)
                    .Replace("varbinary(max)", "BLOB", StringComparison.OrdinalIgnoreCase)
                    .Replace("\"RowVersion\" BLOB NOT NULL", "\"RowVersion\" BLOB NOT NULL DEFAULT (X'0100000000000001')", StringComparison.OrdinalIgnoreCase);

                if (trimmed.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase) &&
                    ddl.Contains("WHERE ", StringComparison.OrdinalIgnoreCase) &&
                    ddl.Contains("IS NOT NULL", StringComparison.OrdinalIgnoreCase) &&
                    ddl.Contains("TipoDocumentoOrigen", StringComparison.OrdinalIgnoreCase))
                {
                    // Preservar índice único de AsientoContable
                }

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = ddl + ";";
                await cmd.ExecuteNonQueryAsync();
            }
        }

        var scope = new StubSucursalScope(sucursalesPermitidas);
        var fx = new Fase2Fixture(db, conn, scope);
        await fx.SembrarBaseAsync();
        return fx;
    }

    private async Task SembrarBaseAsync()
    {
        var ahora = DateTime.UtcNow;
        var hoy = HoraPeru.Hoy();
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.TipoComprobante.AddRange(
            new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true },
            new TipoComprobante { TipoComprobanteCodigo = "BOLETA", Nombre = "Boleta", CodigoSunat = "03", IncrementaDeuda = true, Habilitado = true });

        Db.CondicionPago.AddRange(
            new CondicionPago { CondicionPagoId = 1, Codigo = "CONT", Nombre = "Contado", DiasCredito = 0, EsContado = true, PermiteCuotas = false, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CondicionPago { CondicionPagoId = 2, Codigo = "CRED30", Nombre = "Crédito 30 días", DiasCredito = 30, EsContado = false, PermiteCuotas = false, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CondicionPago { CondicionPagoId = 3, Codigo = "CRED2C", Nombre = "Crédito 2 cuotas", DiasCredito = 60, EsContado = false, PermiteCuotas = true, CantidadCuotas = 2, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.Sucursal.AddRange(
            new Sucursal { Id = 1, Codigo = "SUC-A", Nombre = "Sucursal A", TipoSucursal = "TIENDA", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new Sucursal { Id = 2, Codigo = "SUC-B", Nombre = "Sucursal B", TipoSucursal = "TIENDA", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.Almacen.AddRange(
            new Almacen { Id = 1, Codigo = "ALM-A", Nombre = "Almacén A", SucursalId = 1, Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new Almacen { Id = 2, Codigo = "ALM-B", Nombre = "Almacén B", SucursalId = 2, Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.CategoriaProducto.Add(new CategoriaProducto { Id = 1, Codigo = "CAT1", Nombre = "Abarrotes", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        Db.UnidadMedida.Add(new UnidadMedida { Id = 1, Nombre = "Unidad", Abreviatura = "UND", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.Producto.AddRange(
            new Producto { Id = 1, SKU = "SKU-001", Nombre = "Arroz Costeño 5kg", CategoriaProductoId = 1, UnidadMedidaId = 1, TipoCatalogo = TipoSolicitudPedido.Material, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new Producto { Id = 2, SKU = "SKU-NOCOST", Nombre = "Producto Sin Costo", CategoriaProductoId = 1, UnidadMedidaId = 1, TipoCatalogo = TipoSolicitudPedido.Material, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.Cliente.Add(new Cliente
        {
            ClienteId = 1, TipoDocumento = "RUC", NumeroDocumento = "20600000001",
            RazonSocial = "CLIENTE DEMO S.A.C.", MonedaCodigo = "PEN", CondicionPagoId = 2,
            LimiteCredito = 100000m, FechaCreacion = ahora, CreadoPorUsuarioId = 1, Habilitado = true, RowVersion = rv
        });

        Db.Proveedor.Add(new Proveedor
        {
            ProveedorId = 4, Ruc = "20900000011", RazonSocial = "DISTRIBUIDORA ALIMENTOS DEMO S.A.C.",
            MonedaCodigo = "PEN", FechaCreacion = ahora, Habilitado = true, RowVersion = rv
        });

        // Periodo abierto para fecha actual (sin fecha fija)
        Db.PeriodoContable.Add(new PeriodoContable
        {
            PeriodoContableId = 1, Anio = hoy.Year, Mes = hoy.Month, Estado = EstadoPeriodoContable.Abierto,
            FechaCreacion = ahora, CreadoPorUsuarioId = 1, Habilitado = true, RowVersion = rv
        });

        // Cuentas contables PCGE necesarias
        Db.CuentaContable.AddRange(
            new CuentaContable { CuentaContableId = 1, Codigo = "4212", Nombre = "Facturas por pagar", NaturalezaCodigo = "ACREEDORA", TipoCuenta = "PASIVO", Nivel = 4, PermiteMovimiento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 2, Codigo = "1041", Nombre = "Cuenta corriente BCP", NaturalezaCodigo = "DEUDORA", TipoCuenta = "ACTIVO", Nivel = 4, PermiteMovimiento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 3, Codigo = "1042", Nombre = "Cuenta corriente BBVA", NaturalezaCodigo = "DEUDORA", TipoCuenta = "ACTIVO", Nivel = 4, PermiteMovimiento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 9, Codigo = "1212", Nombre = "Facturas por cobrar", NaturalezaCodigo = "DEUDORA", TipoCuenta = "ACTIVO", Nivel = 4, PermiteMovimiento = true, RequiereTercero = true, RequiereDocumento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 14, Codigo = "2011", Nombre = "Mercaderías - Costo", NaturalezaCodigo = "DEUDORA", TipoCuenta = "ACTIVO", Nivel = 4, PermiteMovimiento = true, RequiereSucursal = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 28, Codigo = "40111", Nombre = "IGV - Cuenta propia", NaturalezaCodigo = "DEUDORA", TipoCuenta = "PASIVO", Nivel = 5, PermiteMovimiento = true, RequiereDocumento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 46, Codigo = "6011", Nombre = "Mercaderías manufacturadas", NaturalezaCodigo = "DEUDORA", TipoCuenta = "GASTO", Nivel = 4, PermiteMovimiento = true, RequiereDocumento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 48, Codigo = "611", Nombre = "Variación de mercaderías", NaturalezaCodigo = "ACREEDORA", TipoCuenta = "GASTO", Nivel = 3, PermiteMovimiento = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 62, Codigo = "6911", Nombre = "Costo de ventas - Mercaderías", NaturalezaCodigo = "DEUDORA", TipoCuenta = "COSTO", Nivel = 4, PermiteMovimiento = true, RequiereSucursal = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaContable { CuentaContableId = 65, Codigo = "7011", Nombre = "Ventas - Mercaderías", NaturalezaCodigo = "ACREEDORA", TipoCuenta = "INGRESO", Nivel = 4, PermiteMovimiento = true, RequiereSucursal = true, Estado = "ACTIVA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 1, CodigoSbs = "0002", Nombre = "BCP", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        Db.CuentaBancaria.AddRange(
            new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, MonedaCodigo = "PEN", NumeroCuenta = "191-0001-0-01", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, CuentaContableId = 2, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaBancaria { CuentaBancariaId = 2, EntidadBancariaId = 1, MonedaCodigo = "PEN", NumeroCuenta = "011-0002-0-02", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, CuentaContableId = 3, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        // Ingreso inicial valorizado al Kardex para Producto 1 (100 unid @ S/ 30.00 = S/ 3,000.00)
        var movIngreso = new MovimientoInventario { Id = 1, ProductoId = 1, AlmacenId = 1, TipoMovimiento = "INGRESO_COMPRA", Cantidad = 100, DocumentoReferencia = "INV-INI-001", FechaMovimiento = ahora.AddDays(-1), Observacion = "Stock inicial", FechaCreacion = ahora, Habilitado = true, RowVersion = rv };
        Db.MovimientoInventario.Add(movIngreso);
        Db.KardexValorizado.Add(new KardexValorizado
        {
            KardexValorizadoId = 1, MovimientoInventarioId = 1, ProductoId = 1, AlmacenId = 1,
            FechaMovimiento = DateTimeOffset.UtcNow.AddDays(-1), TipoMovimientoCodigo = "INGRESO_COMPRA",
            CantidadEntrada = 100m, CantidadSalida = 0m, CostoUnitario = 30m, ValorMovimiento = 3000m,
            CantidadSaldo = 100m, ValorSaldo = 3000m, FechaCreacion = ahora, Habilitado = true, RowVersion = rv
        });

        // Parametrizaciones contables multilínea (Fase 1 + Fase 2)
        var inicioVig = new DateOnly(hoy.Year, 1, 1);
        Db.ParametrizacionContable.AddRange(
            new ParametrizacionContable
            {
                ParametrizacionContableId = 10, TipoOperacionCodigo = DAParametrizacionContable.VentaMercaderia,
                MonedaCodigo = "PEN", CuentaDebeId = 9, CuentaHaberId = 65, FechaInicio = inicioVig, FechaCreacion = ahora, Habilitado = true, RowVersion = rv,
                Detalles =
                [
                    new() { Orden = 1, TipoLinea = "DEBE", Concepto = "TOTAL", CuentaContableId = 9, RequiereTercero = true, Habilitado = true },
                    new() { Orden = 2, TipoLinea = "HABER", Concepto = "BASE", CuentaContableId = 65, Habilitado = true },
                    new() { Orden = 3, TipoLinea = "HABER", Concepto = "IMPUESTO", CuentaContableId = 28, Habilitado = true }
                ]
            },
            new ParametrizacionContable
            {
                ParametrizacionContableId = 11, TipoOperacionCodigo = DAParametrizacionContable.CostoVenta,
                MonedaCodigo = "PEN", CuentaDebeId = 62, CuentaHaberId = 14, FechaInicio = inicioVig, FechaCreacion = ahora, Habilitado = true, RowVersion = rv,
                Detalles =
                [
                    new() { Orden = 1, TipoLinea = "DEBE", Concepto = "COSTO_VENTA", CuentaContableId = 62, Habilitado = true },
                    new() { Orden = 2, TipoLinea = "HABER", Concepto = "INVENTARIO", CuentaContableId = 14, Habilitado = true }
                ]
            },
            new ParametrizacionContable
            {
                ParametrizacionContableId = 12, TipoOperacionCodigo = DAParametrizacionContable.DestinoCompraMercaderia,
                MonedaCodigo = "PEN", CuentaDebeId = 14, CuentaHaberId = 48, FechaInicio = inicioVig, FechaCreacion = ahora, Habilitado = true, RowVersion = rv,
                Detalles =
                [
                    new() { Orden = 1, TipoLinea = "DEBE", Concepto = "INVENTARIO", CuentaContableId = 14, Habilitado = true },
                    new() { Orden = 2, TipoLinea = "HABER", Concepto = "BASE", CuentaContableId = 48, Habilitado = true }
                ]
            },
            new ParametrizacionContable
            {
                ParametrizacionContableId = 13, TipoOperacionCodigo = DAParametrizacionContable.CobranzaCliente,
                MonedaCodigo = "PEN", CuentaDebeId = 2, CuentaHaberId = 9, FechaInicio = inicioVig, FechaCreacion = ahora, Habilitado = true, RowVersion = rv,
                Detalles =
                [
                    new() { Orden = 1, TipoLinea = "DEBE", Concepto = "COBRANZA", CuentaContableId = 2, Habilitado = true },
                    new() { Orden = 2, TipoLinea = "HABER", Concepto = "TOTAL", CuentaContableId = 9, RequiereTercero = true, Habilitado = true }
                ]
            });

        await Db.SaveChangesAsync();
    }

    public async Task<long> SembrarCompraReconocidaAsync(string tipoCompra, decimal subtotal, decimal impuesto, bool conIngresoValorizado)
    {
        var ahora = DateTime.UtcNow;
        var hoy = HoraPeru.Hoy();
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var seq = (await Db.ComprobanteProveedor.CountAsync()) + 100;

        var oc = new OrdenCompra
        {
            Id = seq, Numero = $"OC-F2-{seq}", TipoCompra = tipoCompra, ProveedorId = 4, SucursalId = 1,
            CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaEmision = hoy,
            Subtotal = subtotal, ImpuestoTotal = impuesto, ImporteTotal = subtotal + impuesto,
            Estado = "RECIBIDA", FechaCreacion = ahora, Habilitado = true, RowVersion = rv
        };
        Db.OrdenCompra.Add(oc);

        var rec = new Recepcion
        {
            Id = seq, Numero = $"REC-F2-{seq}", OrdenCompraId = seq, ProveedorId = 4, SucursalId = 1,
            FechaLlegada = ahora, FechaCierre = ahora, Placa = "ABC-123", Transportista = "Trans",
            RucTransportista = "20100000001", ConductorNombre = "Juan", ConductorDocumento = "12345678",
            SerieGuia = "T001", NumeroGuia = $"{seq:D6}", FechaEmisionGuia = hoy,
            EstadoGuia = EstadoGuia.Valida, Estado = EstadoRecepcion.Conforme,
            FechaCreacion = ahora, Habilitado = true, RowVersion = rv
        };
        Db.Recepcion.Add(rec);

        var comp = new ComprobanteProveedor
        {
            ComprobanteProveedorId = seq, ProveedorId = 4, TipoComprobanteCodigo = "FACTURA",
            Serie = "F999", Numero = $"{seq:D6}", FechaEmision = hoy, FechaRecepcionDocumento = ahora,
            MonedaCodigo = "PEN", Subtotal = subtotal, Impuesto = impuesto, ImporteTotal = subtotal + impuesto,
            OrdenCompraId = seq, RecepcionId = seq, FechaCreacion = ahora, Habilitado = true, RowVersion = rv
        };
        Db.ComprobanteProveedor.Add(comp);

        if (conIngresoValorizado)
        {
            Db.CostoAdquisicion.Add(new CostoAdquisicion
            {
                RecepcionId = seq, MonedaCodigo = "PEN", PrecioNetoCompra = subtotal,
                CostoTotal = subtotal, EstadoCodigo = "CALCULADO", FechaCreacion = ahora, Habilitado = true, RowVersion = rv
            });
        }

        // Asiento de reconocimiento previo (6011/40111/4212)
        var asientoRec = new AsientoContable
        {
            NumeroAsiento = $"COM-{hoy.Year}-{seq:D8}", FechaContable = hoy,
            TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
            MonedaCodigo = "PEN", TipoCambio = 1m, PeriodoContableId = 1, SucursalId = 1,
            TipoDocumentoOrigen = "COMPROBANTE_PROVEEDOR", DocumentoOrigenId = seq,
            TerceroTipo = "PROVEEDOR", TerceroId = 4, Glosa = $"Reconocimiento compra {seq}",
            TotalDebe = subtotal + impuesto, TotalHaber = subtotal + impuesto,
            Estado = EstadoAsientoContable.Contabilizado, FechaCreacion = ahora, CreadoPorUsuarioId = 103, Habilitado = true, RowVersion = rv
        };
        Db.AsientoContable.Add(asientoRec);
        await Db.SaveChangesAsync();
        return comp.ComprobanteProveedorId;
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        if (SqliteConnection is not null)
            await SqliteConnection.DisposeAsync();
    }
}

internal sealed class StubSucursalScope : ISucursalScopeService
{
    public HashSet<int>? Permitidas { get; set; }

    public StubSucursalScope(HashSet<int>? permitidas = null) => Permitidas = permitidas;

    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        var global = Permitidas is null;
        var set = Permitidas ?? new HashSet<int>();
        return Task.FromResult(new AlcanceTerritorialUsuario(1, true, false, global, global, set.FirstOrDefault(), [], set, set));
    }

    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);

    public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        => Task.FromResult(Permitidas is null || Permitidas.Contains(sucursalId));

    public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        => Task.FromResult(Permitidas is null || Permitidas.Contains(sucursalId));

    public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (Permitidas is not null && !Permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso de consulta en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }

    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (Permitidas is not null && !Permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso de operación en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }

    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}

internal sealed class SqliteFase2DbContext : ApplicationDbContext
{
    public SqliteFase2DbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var props = entityType.ClrType.GetProperties()
                .Where(p => p.PropertyType == typeof(DateTimeOffset) || p.PropertyType == typeof(DateTimeOffset?));
            foreach (var prop in props)
            {
                modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion(new DateTimeOffsetToBinaryConverter());
            }

            var decProps = entityType.ClrType.GetProperties()
                .Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?));
            foreach (var prop in decProps)
            {
                modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion<double>();
            }
        }
    }
}
