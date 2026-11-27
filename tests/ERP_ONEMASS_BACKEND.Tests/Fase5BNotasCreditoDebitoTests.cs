using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Controllers.Ventas;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase5BNotasCreditoDebitoTests
{
    private const int UsuarioOperador = 911;
    private const int UsuarioContadorGeneral = 912;

    [Fact]
    public async Task NotaCreditoVenta_ParcialYTotal_ActualizaCxc_PartidaDoble_Idempotencia_Y_ExcesoSaldo()
    {
        await using var fx = await Fase5BFixture.CrearSqliteAsync();
        var origen = await fx.CrearVentaYCxcAsync("F001", "000100", subtotal: 1000.00m, igv: 180.00m, total: 1180.00m, moneda: "PEN", tc: 1m, fecha: new DateOnly(2026, 11, 5));

        // 1. Nota de crédito parcial por 590.00 (base 500 + IGV 90)
        var nc1 = await fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA",
            TipoNota = "NOTA_CREDITO",
            CodigoMotivoSunat = "04",
            Serie = "FC01",
            Numero = "000001",
            FechaEmision = new DateOnly(2026, 11, 10),
            ComprobanteOrigenId = origen.ComprobanteVentaId,
            MotivoSustento = "Descuento comercial del 50%",
            MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Descuento 50%", Cantidad = 1m, ValorUnitario = 500.00m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None);

        Assert.Equal("BORRADOR", nc1.Estado);
        Assert.Equal(500.00m, nc1.BaseImponible);
        Assert.Equal(90.00m, nc1.Igv);
        Assert.Equal(590.00m, nc1.ImporteTotal);

        // Emitir y contabilizar NC parcial (aplica automáticamente sobre CxC)
        var nc1Emitida = await fx.Service.ValidarYEmitirAsync(nc1.NotaCreditoDebitoId, new EmitirNotaCreditoDebitoDto { RowVersion = nc1.RowVersion }, UsuarioOperador, CancellationToken.None);
        var contNc1 = await fx.Service.ContabilizarAsync(nc1Emitida.NotaCreditoDebitoId, new ContabilizarNotaCreditoDebitoDto { RowVersion = nc1Emitida.RowVersion }, UsuarioOperador, CancellationToken.None);

        Assert.Equal("CREADO", contNc1.TipoResultado);
        Assert.Equal(590.00m, contNc1.Asiento.TotalDebe);
        Assert.Equal(590.00m, contNc1.Asiento.TotalHaber);
        Assert.Equal("Propuesto", contNc1.Asiento.Estado);
        Assert.Contains(contNc1.Asiento.Detalles, d => d.CodigoCuenta == "7011" && d.Debe == 500.00m);
        Assert.Contains(contNc1.Asiento.Detalles, d => d.CodigoCuenta == "40111" && d.Debe == 90.00m);
        Assert.Contains(contNc1.Asiento.Detalles, d => d.CodigoCuenta == "1212" && d.Haber == 590.00m);

        var cxcPost1 = await fx.Db.CuentaPorCobrar.AsNoTracking().FirstAsync(c => c.CuentaPorCobrarId == origen.CxcId);
        Assert.Equal(590.00m, cxcPost1.SaldoPendiente);
        Assert.Equal(EstadoCuentaPorCobrar.ParcialmenteCobrada, cxcPost1.Estado);

        // Idempotencia al reintentar ContabilizarAsync
        var contDup = await fx.Service.ContabilizarAsync(nc1.NotaCreditoDebitoId, new ContabilizarNotaCreditoDebitoDto { RowVersion = contNc1.Nota.RowVersion }, UsuarioOperador, CancellationToken.None);
        Assert.Equal("EXISTENTE", contDup.TipoResultado);
        Assert.Equal(contNc1.Asiento.AsientoContableId, contDup.Asiento.AsientoContableId);

        // Documento duplicado (mismo tipo + serie + número en venta) -> Conflicto (409)
        var exDup = await Assert.ThrowsAsync<AsientoContableException>(() => fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA",
            TipoNota = "NOTA_CREDITO",
            CodigoMotivoSunat = "04",
            Serie = "FC01",
            Numero = "000001",
            FechaEmision = new DateOnly(2026, 11, 11),
            ComprobanteOrigenId = origen.ComprobanteVentaId,
            MotivoSustento = "Duplicado",
            MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Dup", Cantidad = 1m, ValorUnitario = 10m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exDup.Tipo);

        // Nota que excede saldo disponible (saldo restante 590.00, intentamos 600.00 + IGV = 708.00) -> NoProcesable (422)
        var exExceso = await Assert.ThrowsAsync<AsientoContableException>(() => fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA",
            TipoNota = "NOTA_CREDITO",
            CodigoMotivoSunat = "09",
            Serie = "FC01",
            Numero = "000002",
            FechaEmision = new DateOnly(2026, 11, 12),
            ComprobanteOrigenId = origen.ComprobanteVentaId,
            MotivoSustento = "Exceso de saldo",
            MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Exceso", Cantidad = 1m, ValorUnitario = 600.00m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exExceso.Tipo);

        // 2. Segunda nota de crédito por el saldo restante (590.00) -> CxC pasa a Cobrada (saldo 0.00)
        var nc2 = await fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA",
            TipoNota = "NOTA_CREDITO",
            CodigoMotivoSunat = "06",
            Serie = "FC01",
            Numero = "000003",
            FechaEmision = new DateOnly(2026, 11, 15),
            ComprobanteOrigenId = origen.ComprobanteVentaId,
            MotivoSustento = "Devolución restante total",
            MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Saldo final", Cantidad = 1m, ValorUnitario = 500.00m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None);
        var nc2Em = await fx.Service.ValidarYEmitirAsync(nc2.NotaCreditoDebitoId, new EmitirNotaCreditoDebitoDto { RowVersion = nc2.RowVersion }, UsuarioOperador, CancellationToken.None);
        await fx.Service.ContabilizarAsync(nc2Em.NotaCreditoDebitoId, new ContabilizarNotaCreditoDebitoDto { RowVersion = nc2Em.RowVersion }, UsuarioOperador, CancellationToken.None);

        var cxcFinal = await fx.Db.CuentaPorCobrar.AsNoTracking().FirstAsync(c => c.CuentaPorCobrarId == origen.CxcId);
        Assert.Equal(0.00m, cxcFinal.SaldoPendiente);
        Assert.Equal(EstadoCuentaPorCobrar.Cobrada, cxcFinal.Estado);
    }

    [Fact]
    public async Task NotaDebitoVentaYCompra_ActualizaCxcCxp_MonedaExtranjera_Y_ReversionCompleta()
    {
        await using var fx = await Fase5BFixture.CrearSqliteAsync();

        // Venta en USD
        var ventaUsd = await fx.CrearVentaYCxcAsync("F002", "000200", 100.00m, 18.00m, 118.00m, "USD", 3.75m, new DateOnly(2026, 11, 2));

        // Moneda extranjera sin TC disponible en tabla TipoCambio para fecha futura sin TC provisto -> NoProcesable si no hay TC (probamos moneda EUR sin TC)
        // Venta USD con TC inválido (<= 0 en DTO rechazado o sin TC en maestro) -> probamos creando Nota Débito USD con TC 3.78
        var ndVenta = await fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA",
            TipoNota = "NOTA_DEBITO",
            CodigoMotivoSunat = "02",
            Serie = "FD02",
            Numero = "000010",
            FechaEmision = new DateOnly(2026, 11, 10),
            ComprobanteOrigenId = ventaUsd.ComprobanteVentaId,
            MotivoSustento = "Aumento de valor en USD",
            MonedaCodigo = "USD",
            TipoCambio = 3.78m,
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Cargo adicional", Cantidad = 1m, ValorUnitario = 50.00m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None);

        Assert.Equal("USD", ndVenta.MonedaCodigo);
        Assert.Equal(3.78m, ndVenta.TipoCambio);
        Assert.Equal(59.00m, ndVenta.ImporteTotal);

        var ndEm = await fx.Service.ValidarYEmitirAsync(ndVenta.NotaCreditoDebitoId, new EmitirNotaCreditoDebitoDto { RowVersion = ndVenta.RowVersion }, UsuarioOperador, CancellationToken.None);
        var ndCont = await fx.Service.ContabilizarAsync(ndEm.NotaCreditoDebitoId, new ContabilizarNotaCreditoDebitoDto { RowVersion = ndEm.RowVersion }, UsuarioOperador, CancellationToken.None);

        var cxcPostNd = await fx.Db.CuentaPorCobrar.AsNoTracking().FirstAsync(c => c.CuentaPorCobrarId == ventaUsd.CxcId);
        Assert.Equal(177.00m, cxcPostNd.ImporteOriginal);
        Assert.Equal(177.00m, cxcPostNd.SaldoPendiente);
        Assert.Equal(3.78m, ndCont.Asiento.TipoCambio);

        // Contabilizar asiento en motor contable -> sincroniza nota a CONTABILIZADA
        await fx.DaAsiento.ContabilizarAsync(ndCont.Asiento.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = ndCont.Asiento.RowVersion }, CancellationToken.None);
        var ndDb = await fx.Service.ObtenerPorIdAsync(ndVenta.NotaCreditoDebitoId, CancellationToken.None);
        Assert.Equal("CONTABILIZADA", ndDb!.Estado);

        // Revertir nota ya contabilizada -> genera asiento espejo y restaura CxC a 118.00
        var revNd = await fx.Service.RevertirAsync(ndDb.NotaCreditoDebitoId, new RevertirNotaCreditoDebitoDto
        {
            RowVersion = ndDb.RowVersion,
            Motivo = "Error en cargo adicional USD",
            FechaReversion = new DateOnly(2026, 11, 20),
            PeriodoReversionId = fx.PeriodoNovId
        }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("REVERTIDO_ESPEJO", revNd.AccionAsiento);
        Assert.Equal("REVERTIDA", revNd.Nota.Estado);

        var cxcRestaurada = await fx.Db.CuentaPorCobrar.AsNoTracking().FirstAsync(c => c.CuentaPorCobrarId == ventaUsd.CxcId);
        Assert.Equal(118.00m, cxcRestaurada.ImporteOriginal);
        Assert.Equal(118.00m, cxcRestaurada.SaldoPendiente);

        // Compra: Nota de Crédito y Nota de Débito en CxP
        var compra = await fx.CrearCompraYCxpAsync("E001", "009901", 200.00m, 36.00m, 236.00m, new DateOnly(2026, 11, 4));
        var ncCompra = await fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "COMPRA",
            TipoNota = "NOTA_CREDITO",
            CodigoMotivoSunat = "07",
            Serie = "NC01",
            Numero = "000501",
            FechaEmision = new DateOnly(2026, 11, 14),
            ComprobanteOrigenId = compra.ComprobanteProveedorId,
            MotivoSustento = "Devolución parcial de proveedor",
            MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Devolución item", Cantidad = 1m, ValorUnitario = 100.00m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None);

        // RowVersion obsoleto al editar -> Conflicto (409)
        var exRv = await Assert.ThrowsAsync<AsientoContableException>(() => fx.Service.EditarAsync(ncCompra.NotaCreditoDebitoId, new EditarNotaCreditoDebitoDto
        {
            RowVersion = Convert.ToBase64String([8, 8, 8, 8, 8, 8, 8, 8]),
            CodigoMotivoSunat = "07",
            Serie = "NC01",
            Numero = "000501",
            FechaEmision = new DateOnly(2026, 11, 14),
            MotivoSustento = "Editado",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Devolución item", Cantidad = 1m, ValorUnitario = 100.00m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exRv.Tipo);

        var ncCompEm = await fx.Service.ValidarYEmitirAsync(ncCompra.NotaCreditoDebitoId, new EmitirNotaCreditoDebitoDto { RowVersion = ncCompra.RowVersion }, UsuarioOperador, CancellationToken.None);
        var cxpEnt = await fx.Db.CuentaPorPagar.AsNoTracking().FirstAsync(x => x.CuentaPorPagarId == compra.CxpId);
        var ncCompApp = await fx.Service.AplicarAsync(ncCompEm.NotaCreditoDebitoId, new AplicarNotaCreditoDebitoDto
        {
            RowVersionNota = ncCompEm.RowVersion,
            CuentaPorPagarId = compra.CxpId,
            RowVersionCuentaOrigen = Convert.ToBase64String(cxpEnt.RowVersion)
        }, UsuarioOperador, CancellationToken.None);

        Assert.Equal("APLICADA", ncCompApp.Estado);
        var cxpPost = await fx.Db.CuentaPorPagar.AsNoTracking().FirstAsync(x => x.CuentaPorPagarId == compra.CxpId);
        Assert.Equal(118.00m, cxpPost.SaldoPendiente);
        Assert.Equal(EstadoCuentaPorPagar.ParcialmentePagada, cxpPost.Estado);

        var contNcComp = await fx.Service.ContabilizarAsync(ncCompApp.NotaCreditoDebitoId, new ContabilizarNotaCreditoDebitoDto { RowVersion = ncCompApp.RowVersion }, UsuarioOperador, CancellationToken.None);
        Assert.Contains(contNcComp.Asiento.Detalles, d => d.CodigoCuenta == "4212" && d.Debe == 118.00m);
        Assert.Contains(contNcComp.Asiento.Detalles, d => d.CodigoCuenta == "6011" && d.Haber == 100.00m);
        Assert.Contains(contNcComp.Asiento.Detalles, d => d.CodigoCuenta == "40111" && d.Haber == 18.00m);
    }

    [Fact]
    public async Task PeriodoCerrado_PermisosRbac_Y_MigracionNoDestructiva_Fase5B()
    {
        await using var fx = await Fase5BFixture.CrearSqliteAsync();
        var ventaSep = await fx.CrearVentaYCxcAsync("F003", "000300", 100.00m, 18.00m, 118.00m, "PEN", 1m, new DateOnly(2026, 9, 10));

        var ncSep = await fx.Service.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA",
            TipoNota = "NOTA_CREDITO",
            CodigoMotivoSunat = "01",
            Serie = "FC03",
            Numero = "000001",
            FechaEmision = new DateOnly(2026, 9, 15),
            ComprobanteOrigenId = ventaSep.ComprobanteVentaId,
            MotivoSustento = "En período cerrado",
            MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Anulación", Cantidad = 1m, ValorUnitario = 100m, AfectoIgv = true }]
        }, UsuarioOperador, CancellationToken.None);

        var exCerrado = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.ValidarYEmitirAsync(ncSep.NotaCreditoDebitoId, new EmitirNotaCreditoDebitoDto { RowVersion = ncSep.RowVersion }, UsuarioOperador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exCerrado.Tipo);

        // Permisos RBAC
        var ctrl = typeof(NotasCreditoDebitoController);
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(NotasCreditoDebitoController.Listar), UsuarioConRol(RolesErp.Auditor)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(NotasCreditoDebitoController.Crear), UsuarioConRol(RolesErp.Auditor)));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(NotasCreditoDebitoController.Crear), UsuarioConRol(RolesErp.AnalistaCxc)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(NotasCreditoDebitoController.Contabilizar), UsuarioConRol(RolesErp.AnalistaCxc)));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(NotasCreditoDebitoController.Contabilizar), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(NotasCreditoDebitoController.Listar), UsuarioConRol(RolesErp.Administrador)));

        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/notas-credito-debito"), "GET", UsuarioConRol(RolesErp.Administrador), entornoPruebas: true));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/notas-credito-debito/1/contabilizar"), "POST", UsuarioConRol(RolesErp.AnalistaCxc), entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/notas-credito-debito/1/contabilizar"), "POST", UsuarioConRol("CONTADOR"), entornoPruebas: false));

        // Migración Fase5BNotasCreditoDebito sin drops destructivos
        var mig = new Fase5BNotasCreditoDebito();
        var builder = new MigrationBuilder("Microsoft.EntityFrameworkCore.SqlServer");
        typeof(Fase5BNotasCreditoDebito).GetMethod("Up", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(mig, [builder]);
        Assert.DoesNotContain(builder.Operations, op => op is DropTableOperation or DropColumnOperation or SqlOperation);
    }

    [Fact]
    public async Task SelectoresHeredadosNotasCreditoDebito_LecturaSin403_PorRolYAmbito()
    {
        var rutasVentasCxc = new[]
        {
            "/api/clientes",
            "/api/comprobantes-venta",
            "/api/comprobantes-venta/1",
            "/api/cuentas-por-cobrar",
            "/api/cuentas-por-cobrar/1"
        };

        var rutasComprasCxp = new[]
        {
            "/api/proveedores",
            "/api/proveedores/1",
            "/api/comprobantes-proveedor",
            "/api/comprobantes-proveedor/1",
            "/api/cuentas-por-pagar",
            "/api/cuentas-por-pagar/1"
        };

        var accionesVentasCxc = new (Type Controller, string Action)[]
        {
            (typeof(ClientesController), nameof(ClientesController.Listar)),
            (typeof(VentasController), nameof(VentasController.ListarComprobantes)),
            (typeof(VentasController), nameof(VentasController.ObtenerComprobante)),
            (typeof(CuentaPorCobrarController), nameof(CuentaPorCobrarController.Listar)),
            (typeof(CuentaPorCobrarController), nameof(CuentaPorCobrarController.ObtenerPorId))
        };

        var accionesComprasCxp = new (Type Controller, string Action)[]
        {
            (typeof(ProveedorBackController), nameof(ProveedorBackController.Listar)),
            (typeof(ProveedorBackController), nameof(ProveedorBackController.Obtener)),
            (typeof(ComprobanteProveedorBackController), nameof(ComprobanteProveedorBackController.Listar)),
            (typeof(ComprobanteProveedorBackController), nameof(ComprobanteProveedorBackController.Obtener)),
            (typeof(CuentaPorPagarBackController), nameof(CuentaPorPagarBackController.Listar)),
            (typeof(CuentaPorPagarBackController), nameof(CuentaPorPagarBackController.Obtener))
        };

        // CONTADOR, CONTADOR_GENERAL, AUDITOR y GERENCIA cargan selectores de ambos ámbitos sin 403
        foreach (var rol in new[] { "CONTADOR", RolesErp.ContadorGeneral, RolesErp.Auditor, RolesErp.Gerencia })
        {
            var user = UsuarioConRol(rol);
            foreach (var r in rutasVentasCxc.Concat(rutasComprasCxp))
                Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", user, entornoPruebas: false), $"Debe permitir GET {r} para {rol}");
            foreach (var (c, a) in accionesVentasCxc.Concat(accionesComprasCxp))
                Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(c, a, user));
        }

        // ANALISTA_CXC solo selectores de Ventas/CxC; recibe 403 en Compras/CxP
        var cxcUser = UsuarioConRol(RolesErp.AnalistaCxc);
        foreach (var r in rutasVentasCxc)
            Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", cxcUser, entornoPruebas: false));
        foreach (var (c, a) in accionesVentasCxc)
            Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(c, a, cxcUser));
        foreach (var r in rutasComprasCxp)
            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", cxcUser, entornoPruebas: false));
        foreach (var (c, a) in accionesComprasCxp)
            Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(c, a, cxcUser));

        // ANALISTA_CXP solo selectores de Compras/CxP; recibe 403 en Ventas/CxC
        var cxpUser = UsuarioConRol("ANALISTA_CXP");
        foreach (var r in rutasComprasCxp)
            Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", cxpUser, entornoPruebas: false));
        foreach (var (c, a) in accionesComprasCxp)
            Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(c, a, cxpUser));
        foreach (var r in rutasVentasCxc)
            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", cxpUser, entornoPruebas: false));
        foreach (var (c, a) in accionesVentasCxc)
            Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(c, a, cxpUser));

        // AUDITOR, GERENCIA, CONTADOR y CONTADOR_GENERAL siguen sin escritura en estos recursos heredados
        var contadorGeneral = UsuarioConRol(RolesErp.ContadorGeneral);
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/clientes"), "POST", contadorGeneral, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/proveedores"), "POST", contadorGeneral, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-venta/1/generar-cuenta-por-cobrar"), "POST", contadorGeneral, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-proveedor/1/validar"), "POST", contadorGeneral, entornoPruebas: false));

        // ADMIN_ERP bloqueado en los selectores heredados (sin acceso funcional contable)
        var admin = UsuarioConRol(RolesErp.Administrador);
        foreach (var r in rutasVentasCxc.Concat(rutasComprasCxp))
            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", admin, entornoPruebas: true));
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 991) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Name, rol),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));

    private static async Task<int> AuthorizeActionAsync(Type controllerType, string action, ClaimsPrincipal user)
    {
        var method = controllerType.GetMethod(action, BindingFlags.Instance | BindingFlags.Public)!;
        var auth = method.GetCustomAttribute<AuthorizeAttribute>() ?? controllerType.GetCustomAttribute<AuthorizeAttribute>()!;
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(auth), action);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, Fase5BTestAuthHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class Fase5BTestAuthHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}

file sealed class Fase5BFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection SqliteConnection { get; }
    public DAAsientoContable DaAsiento { get; }
    public NotasCreditoDebitoService Service { get; }

    public int Sucursal1Id => 1;
    public int Cliente1Id => 1;
    public int Proveedor1Id => 1;
    public int PeriodoSepCerradoId => 1;
    public int PeriodoNovId => 2;
    public int Id1212 => 1;
    public int Id40111 => 2;
    public int Id4212 => 3;
    public int Id6011 => 4;
    public int Id7011 => 5;

    private int _seq = 1;

    private Fase5BFixture(ApplicationDbContext db, SqliteConnection conn)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase5BStubScope();
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        var manual = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
        Service = new NotasCreditoDebitoService(db, scope, DaAsiento, manual, NullLogger<NotasCreditoDebitoService>.Instance);
    }

    public static async Task<Fase5BFixture> CrearSqliteAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase5BDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

        var fx = new Fase5BFixture(db, conn);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 911, Nombre = "Operador", Apellidos = "Notas", Correo = "op5b@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 912, Nombre = "Contador", Apellidos = "General", Correo = "cg5b@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Moneda.AddRange(
            new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true },
            new Moneda { MonedaCodigo = "USD", Nombre = "Dólar", Simbolo = "$", EsMonedaBase = false, Habilitada = true });
        Db.TipoCambio.Add(new TipoCambio { Fecha = new DateOnly(2026, 11, 1), MonedaOrigenCodigo = "USD", MonedaDestinoCodigo = "PEN", TasaCompra = 3.74m, TasaVenta = 3.76m, Fuente = "SUNAT" });

        Db.Sucursal.Add(new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Almacen.Add(new Almacen { Id = 1, Codigo = "ALM-01", Nombre = "Almacén 1", TipoAlmacen = "TIENDA", SucursalId = Sucursal1Id, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CRED30", Nombre = "Crédito 30d", EsContado = false, DiasCredito = 30, Habilitado = true });
        Db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });

        Db.Cliente.Add(new Cliente { ClienteId = Cliente1Id, TipoDocumento = "RUC", NumeroDocumento = "20111222331", RazonSocial = "Cliente Test SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Proveedor.Add(new Proveedor { ProveedorId = Proveedor1Id, Ruc = "20444555661", RazonSocial = "Proveedor Test SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.PeriodoContable.AddRange(
            new PeriodoContable { PeriodoContableId = PeriodoSepCerradoId, Anio = 2026, Mes = 9, Estado = EstadoPeriodoContable.Cerrado, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoNovId, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(Id1212, "1212", "Emitidas en cartera", "DEUDORA", "ACTIVO"),
            Cta(Id40111, "40111", "IGV - Cuenta propia", "DEUDORA", "PASIVO"),
            Cta(Id4212, "4212", "Emitidas por pagar", "ACREEDORA", "PASIVO"),
            Cta(Id6011, "6011", "Mercaderías manufacturadas", "DEUDORA", "GASTO"),
            Cta(Id7011, "7011", "Venta local", "ACREEDORA", "INGRESO"));

        await Db.SaveChangesAsync();

        Db.ParametrizacionContable.AddRange(
            new ParametrizacionContable
            {
                TipoOperacionCodigo = DAParametrizacionContable.VentaMercaderia,
                CuentaDebeId = Id1212,
                CuentaHaberId = Id7011,
                MonedaCodigo = "PEN",
                FechaInicio = new DateOnly(2026, 1, 1),
                Habilitado = true,
                FechaCreacion = ahora,
                Detalles =
                [
                    new() { Orden = 1, TipoLinea = "DEBE", Concepto = "TOTAL", CuentaContableId = Id1212, Habilitado = true },
                    new() { Orden = 2, TipoLinea = "HABER", Concepto = "BASE", CuentaContableId = Id7011, Habilitado = true },
                    new() { Orden = 3, TipoLinea = "HABER", Concepto = "IMPUESTO", CuentaContableId = Id40111, Habilitado = true }
                ]
            },
            new ParametrizacionContable
            {
                TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
                CuentaDebeId = Id6011,
                CuentaHaberId = Id4212,
                MonedaCodigo = "PEN",
                FechaInicio = new DateOnly(2026, 1, 1),
                Habilitado = true,
                FechaCreacion = ahora,
                Detalles =
                [
                    new() { Orden = 1, TipoLinea = "DEBE", Concepto = "BASE", CuentaContableId = Id6011, Habilitado = true },
                    new() { Orden = 2, TipoLinea = "DEBE", Concepto = "IMPUESTO", CuentaContableId = Id40111, Habilitado = true },
                    new() { Orden = 3, TipoLinea = "HABER", Concepto = "TOTAL", CuentaContableId = Id4212, Habilitado = true }
                ]
            });

        await Db.SaveChangesAsync();
    }

    public async Task<(long ComprobanteVentaId, long CxcId)> CrearVentaYCxcAsync(string serie, string numero, decimal subtotal, decimal igv, decimal total, string moneda, decimal tc, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        var asiento = new AsientoContable
        {
            NumeroAsiento = $"VTA-2026-{n:D8}",
            FechaContable = fecha,
            TipoOperacionCodigo = DAParametrizacionContable.VentaMercaderia,
            TipoDocumentoOrigen = "COMPROBANTE_VENTA",
            DocumentoOrigenId = n,
            SucursalId = Sucursal1Id,
            MonedaCodigo = moneda,
            TipoCambio = tc,
            Glosa = $"Venta {serie}-{numero}",
            TotalDebe = total,
            TotalHaber = total,
            Estado = EstadoAsientoContable.Contabilizado,
            FechaCreacion = ahora,
            CreadoPorUsuarioId = 911,
            Habilitado = true,
            RowVersion = rv
        };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        Db.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id1212, Concepto = "TOTAL", Debe = total, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id7011, Concepto = "BASE", Debe = 0m, Haber = subtotal },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id40111, Concepto = "IMPUESTO", Debe = 0m, Haber = igv });

        var venta = new Venta { Codigo = $"VTA-2026-{n:D6}", ClienteId = Cliente1Id, SucursalId = Sucursal1Id, AlmacenId = 1, CondicionPagoId = 1, MonedaCodigo = moneda, TipoCambio = tc, FechaVenta = fecha, Subtotal = subtotal, Impuesto = igv, ImporteTotal = total, Estado = EstadoVenta.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.Venta.Add(venta);
        await Db.SaveChangesAsync();

        var comp = new ComprobanteVenta { VentaId = venta.VentaId, ClienteId = Cliente1Id, SucursalId = Sucursal1Id, CondicionPagoId = 1, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, MonedaCodigo = moneda, TipoCambio = tc, Subtotal = subtotal, Impuesto = igv, ImporteTotal = total, Estado = EstadoComprobanteVenta.Emitido, AsientoReconocimientoId = asiento.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteVenta.Add(comp);
        await Db.SaveChangesAsync();

        var cxc = new CuentaPorCobrar
        {
            Codigo = $"CXC-2026-{n:D6}",
            ClienteId = Cliente1Id,
            ComprobanteVentaId = comp.ComprobanteVentaId,
            SucursalId = Sucursal1Id,
            MonedaCodigo = moneda,
            TipoCambio = tc,
            FechaRegistro = fecha,
            FechaVencimiento = fecha.AddDays(30),
            ImporteOriginal = total,
            ImporteMonedaBase = decimal.Round(total * tc, 2),
            SaldoPendiente = total,
            Estado = EstadoCuentaPorCobrar.Pendiente,
            AsientoReconocimientoId = asiento.AsientoContableId,
            Habilitado = true,
            FechaCreacion = ahora,
            RowVersion = rv,
            Cuotas = [new CuotaCuentaPorCobrar { NumeroCuota = 1, FechaVencimiento = fecha.AddDays(30), ImporteCuota = total, SaldoCuota = total, Estado = EstadoCuotaCuentaPorCobrar.Pendiente, Habilitado = true, FechaCreacion = ahora, RowVersion = rv }]
        };
        Db.CuentaPorCobrar.Add(cxc);
        await Db.SaveChangesAsync();
        return (comp.ComprobanteVentaId, cxc.CuentaPorCobrarId);
    }

    public async Task<(long ComprobanteProveedorId, long CxpId)> CrearCompraYCxpAsync(string serie, string numero, decimal subtotal, decimal igv, decimal total, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        var asiento = new AsientoContable
        {
            NumeroAsiento = $"COM-2026-{n:D8}",
            FechaContable = fecha,
            TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
            TipoDocumentoOrigen = "COMPROBANTE_PROVEEDOR",
            DocumentoOrigenId = n,
            SucursalId = Sucursal1Id,
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            Glosa = $"Compra {serie}-{numero}",
            TotalDebe = total,
            TotalHaber = total,
            Estado = EstadoAsientoContable.Contabilizado,
            FechaCreacion = ahora,
            CreadoPorUsuarioId = 911,
            Habilitado = true,
            RowVersion = rv
        };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        Db.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id6011, Concepto = "BASE", Debe = subtotal, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id40111, Concepto = "IMPUESTO", Debe = igv, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id4212, Concepto = "TOTAL", Debe = 0m, Haber = total });

        var cp = new ComprobanteProveedor { ProveedorId = Proveedor1Id, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = subtotal, Impuesto = igv, ImporteTotal = total, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteProveedor.Add(cp);
        await Db.SaveChangesAsync();

        var cxp = new CuentaPorPagar
        {
            Codigo = $"CXP-2026-{n:D6}",
            ProveedorId = Proveedor1Id,
            ComprobanteProveedorId = cp.ComprobanteProveedorId,
            FechaRegistro = fecha,
            FechaVencimiento = fecha.AddDays(30),
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            ImporteOriginal = total,
            ImporteMonedaBase = total,
            SaldoPendiente = total,
            Estado = EstadoCuentaPorPagar.Pendiente,
            AsientoReconocimientoId = asiento.AsientoContableId,
            Habilitado = true,
            FechaCreacion = ahora,
            RowVersion = rv,
            Cuotas = [new CuotaCuentaPorPagar { NumeroCuota = 1, FechaVencimiento = fecha.AddDays(30), ImporteCuota = total, SaldoCuota = total, Habilitado = true, FechaCreacion = ahora, RowVersion = rv }]
        };
        Db.CuentaPorPagar.Add(cxp);
        await Db.SaveChangesAsync();
        return (cp.ComprobanteProveedorId, cxp.CuentaPorPagarId);
    }

    private static CuentaContable Cta(int id, string codigo, string nombre, string nat, string tipo) => new()
    {
        CuentaContableId = id, Codigo = codigo, Nombre = nombre, NaturalezaCodigo = nat,
        TipoCuenta = tipo, Nivel = (byte)codigo.Length, PermiteMovimiento = true, Estado = "ACTIVA",
        Habilitado = true, FechaCreacion = DateTime.UtcNow, RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
    };

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase5BStubScope : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken ct = default)
        => Task.FromResult(new AlcanceTerritorialUsuario(912, true, true, true, true, 1, [], new HashSet<int> { 1 }, new HashSet<int> { 1 }));
    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);
    public Task<bool> PuedeConsultarSucursalAsync(int s, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> PuedeOperarSucursalAsync(int s, CancellationToken ct = default) => Task.FromResult(true);
    public Task ValidarConsultaSucursalAsync(int s, CancellationToken ct = default) => Task.CompletedTask;
    public Task ValidarOperacionSucursalAsync(int s, CancellationToken ct = default) => Task.CompletedTask;
    public Task ValidarConsultaAlmacenAsync(int a, int? s = null, CancellationToken ct = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int a, int? s = null, CancellationToken ct = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> q, AlcanceTerritorialUsuario a) => q;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> q, AlcanceTerritorialUsuario a) => q;
}

file sealed class SqliteFase5BDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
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
