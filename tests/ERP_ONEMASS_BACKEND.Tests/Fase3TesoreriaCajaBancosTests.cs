using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase3TesoreriaCajaBancosTests
{
    private const int UserAnalistaIngresos = 201;
    private const int UserAnalistaEgresos = 202;
    private const int UserAprobador = 203;
    private const int UserCajero = 204;
    private const int UserRespFondo = 205;
    private const int UserEjecutor = 206;
    private const int UserProgramador = 207;
    private const int UserContador = 208;

    // =========================================================================
    // 1..6 INGRESOS DE TESORERÍA NO COMERCIALES
    // =========================================================================

    [Fact]
    public async Task IngresoTesoreria_BancoYUsd_Confirmacion_Contabilizacion_Idempotencia_Y_SoD()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        var cat = await fx.IngresosEgresos.CrearCategoriaIngresoAsync(new CrearCategoriaIngresoDto
        {
            Codigo = "INT_BAN",
            Nombre = "Intereses ganados",
            CuentaContableId = fx.Id772,
            EsAnticipo = false
        }, UserContador, CancellationToken.None);

        // Escenario 1 + 3: Ingreso en USD a cuenta bancaria USD, derivado servidor
        var ingreso = await fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
        {
            CategoriaIngresoId = cat.CategoriaIngresoId,
            TerceroTipo = "BANCO",
            TerceroNombre = "Banco Crédito USD",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "USD",
            TipoCambio = 3.75m,
            Importe = 100.00m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaUsdId,
            Referencia = "INT-USD-001",
            DocumentoTipo = "NOTA_ABONO",
            DocumentoNumero = "NA-001",
            Concepto = "Intereses noviembre USD"
        }, UserAnalistaIngresos, CancellationToken.None);

        Assert.Equal("Registrado", ingreso.Estado);
        Assert.Equal(3.75m, ingreso.TipoCambio);
        Assert.Equal(100.00m, ingreso.Importe);

        // Escenario 4: Confirmación genera MovimientoBancario (Abono) y actualiza RowVersion
        var confirmado = await fx.IngresosEgresos.ConfirmarIngresoAsync(ingreso.IngresoTesoreriaId,
            new ConfirmarIngresoTesoreriaDto { RowVersion = ingreso.RowVersion }, UserAnalistaIngresos, CancellationToken.None);

        Assert.Equal("Confirmado", confirmado.Estado);
        Assert.NotNull(confirmado.MovimientoBancarioId);
        Assert.NotEqual(ingreso.RowVersion, confirmado.RowVersion);

        var movBanco = await fx.Bancos.ObtenerMovimientoBancarioPorIdAsync(confirmado.MovimientoBancarioId!.Value, CancellationToken.None);
        Assert.Equal(100.00m, movBanco.Abono);
        Assert.Equal(0m, movBanco.Cargo);
        Assert.Equal("INGRESO_TESORERIA", movBanco.DocumentoOrigenTipo);

        // Concurrencia / RowVersion obsoleto -> 409
        var exRv = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.ConfirmarIngresoAsync(ingreso.IngresoTesoreriaId,
                new ConfirmarIngresoTesoreriaDto { RowVersion = ingreso.RowVersion }, UserAnalistaIngresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exRv.Tipo);

        // SoD: mismo usuario que confirmó no puede generar asiento
        var exSodGen = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Contabilidad.GenerarAsientoIngresoAsync(ingreso.IngresoTesoreriaId, UserAnalistaIngresos));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exSodGen.Tipo);

        // Contador genera asiento (Propuesto): Debe 1042 / Haber 772 + Idempotencia
        var as1 = await fx.Contabilidad.GenerarAsientoIngresoAsync(ingreso.IngresoTesoreriaId, UserContador);
        Assert.Equal("CREADO", as1.TipoResultado);
        Assert.Equal(2, as1.Detalles.Count);
        Assert.Equal("1042", as1.Detalles.Single(d => d.Debe > 0).CodigoCuenta);
        Assert.Equal("772", as1.Detalles.Single(d => d.Haber > 0).CodigoCuenta);

        var as2 = await fx.Contabilidad.GenerarAsientoIngresoAsync(ingreso.IngresoTesoreriaId, UserContador);
        Assert.Equal("EXISTENTE", as2.TipoResultado);
        Assert.Equal(as1.AsientoContableId, as2.AsientoContableId);

        // Contabilizar sincroniza estado Contabilizado
        var cont = await fx.DaAsiento.ContabilizarAsync(as1.AsientoContableId, UserContador,
            new Models.DTOs.Contabilidad.ContabilizarAsientoDto { RowVersion = as1.RowVersionAsiento });
        Assert.Equal("Contabilizado", cont.Estado);

        var ingFinal = await fx.IngresosEgresos.ObtenerIngresoPorIdAsync(ingreso.IngresoTesoreriaId, CancellationToken.None);
        Assert.Equal("Contabilizado", ingFinal.Estado);
    }

    [Fact]
    public async Task IngresoTesoreria_EfectivoCaja_ValidacionesExclusividadReferenciaYCerrada()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        var cat = await fx.IngresosEgresos.CrearCategoriaIngresoAsync(new CrearCategoriaIngresoDto
        {
            Codigo = "ING_DIV",
            Nombre = "Ingresos diversos",
            CuentaContableId = fx.Id759
        }, UserContador, CancellationToken.None);

        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-S1",
            Nombre = "Caja Tienda S1",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            CuentaContableId = fx.Id1011,
            ResponsableUsuarioId = UserCajero
        }, UserContador, CancellationToken.None);

        // Caja cerrada -> debe fallar 422
        var exCerrada = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
            {
                CategoriaIngresoId = cat.CategoriaIngresoId,
                SucursalId = fx.Sucursal1Id,
                MonedaCodigo = "PEN",
                Importe = 50m,
                MedioPagoCodigo = "EFECTIVO",
                CajaId = caja.CajaId,
                Referencia = "REF-CAJ-01",
                DocumentoTipo = "RECIBO",
                DocumentoNumero = "R-01",
                Concepto = "Recaudo menor"
            }, UserAnalistaIngresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exCerrada.Tipo);

        // Abrir caja y registrar ingreso efectivo
        await fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 100m }, UserCajero, CancellationToken.None);

        // Efectivo pasando CuentaBancariaId -> 400
        var exMezcla = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
            {
                CategoriaIngresoId = cat.CategoriaIngresoId,
                SucursalId = fx.Sucursal1Id,
                MonedaCodigo = "PEN",
                Importe = 50m,
                MedioPagoCodigo = "EFECTIVO",
                CajaId = caja.CajaId,
                CuentaBancariaId = fx.CuentaPen1Id,
                Referencia = "REF-CAJ-02",
                DocumentoTipo = "RECIBO",
                DocumentoNumero = "R-02",
                Concepto = "Invalido"
            }, UserAnalistaIngresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exMezcla.Tipo);

        var ing = await fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
        {
            CategoriaIngresoId = cat.CategoriaIngresoId,
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            Importe = 80m,
            MedioPagoCodigo = "EFECTIVO",
            CajaId = caja.CajaId,
            Referencia = "  ref-caj-01  ",
            DocumentoTipo = "RECIBO",
            DocumentoNumero = "R-03",
            Concepto = "Ingreso efectivo"
        }, UserAnalistaIngresos, CancellationToken.None);

        // Duplicado referencia normalizada en la misma caja -> 409
        var exDup = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
            {
                CategoriaIngresoId = cat.CategoriaIngresoId,
                SucursalId = fx.Sucursal1Id,
                MonedaCodigo = "PEN",
                Importe = 20m,
                MedioPagoCodigo = "EFECTIVO",
                CajaId = caja.CajaId,
                Referencia = "REF-CAJ-01",
                DocumentoTipo = "RECIBO",
                DocumentoNumero = "R-04",
                Concepto = "Duplicado"
            }, UserAnalistaIngresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exDup.Tipo);

        var conf = await fx.IngresosEgresos.ConfirmarIngresoAsync(ing.IngresoTesoreriaId,
            new ConfirmarIngresoTesoreriaDto { RowVersion = ing.RowVersion }, UserAnalistaIngresos, CancellationToken.None);
        Assert.NotNull(conf.MovimientoCajaId);

        var sesiones = await fx.CajaFondo.ListarSesionesCajaAsync(caja.CajaId, CancellationToken.None);
        Assert.Equal(180m, sesiones.Single().SaldoTeorico);
    }

    // =========================================================================
    // 7..14 SOLICITUDES, APROBACIONES, SOD Y EGRESOS NO COMERCIALES
    // =========================================================================

    [Fact]
    public async Task EgresosTesoreria_FlujoCompleto_Observacion_CentroCosto_SoDEstricta3Actores()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        var catConCc = await fx.IngresosEgresos.CrearCategoriaEgresoAsync(new CrearCategoriaEgresoDto
        {
            Codigo = "SERV_CC",
            Nombre = "Servicios con CC",
            CuentaContableId = fx.Id636,
            RequiereCentroCosto = true
        }, UserContador, CancellationToken.None);

        // Falta centro de costo cuando categoría exige -> 400
        var exCc = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.CrearSolicitudEgresoAsync(new CrearSolicitudEgresoDto
            {
                SucursalId = fx.Sucursal1Id,
                CategoriaEgresoId = catConCc.CategoriaEgresoId,
                BeneficiarioNombre = "Luz del Sur",
                MonedaCodigo = "PEN",
                ImporteSolicitado = 200m,
                Concepto = "Energía eléctrica",
                DocumentoSustento = "REC-01"
            }, UserAnalistaEgresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exCc.Tipo);

        var sol = await fx.IngresosEgresos.CrearSolicitudEgresoAsync(new CrearSolicitudEgresoDto
        {
            SucursalId = fx.Sucursal1Id,
            CentroCostoId = fx.CentroCostoId,
            CategoriaEgresoId = catConCc.CategoriaEgresoId,
            BeneficiarioTipo = "PROVEEDOR",
            BeneficiarioNombre = "Luz del Sur S.A.A.",
            MonedaCodigo = "PEN",
            ImporteSolicitado = 200m,
            Concepto = "Energía tienda",
            DocumentoSustento = "REC-LUZ-100"
        }, UserAnalistaEgresos, CancellationToken.None);

        // Registrar egreso sobre solicitud en Borrador -> 409
        var exNoApr = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.RegistrarEgresoAsync(new RegistrarEgresoTesoreriaDto
            {
                SolicitudEgresoId = sol.SolicitudEgresoId,
                MedioPagoCodigo = "TRANSFERENCIA",
                CuentaBancariaId = fx.CuentaPen1Id,
                Referencia = "EGR-NOAPR"
            }, UserEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exNoApr.Tipo);

        var solEnv = await fx.IngresosEgresos.EnviarSolicitudEgresoAsync(sol.SolicitudEgresoId,
            new EnviarSolicitudEgresoDto { RowVersion = sol.RowVersion }, UserAnalistaEgresos, CancellationToken.None);
        Assert.Equal("EnAprobacion", solEnv.Estado);

        // SoD: solicitante intenta aprobar -> 403
        var exSelfApr = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.DecidirSolicitudEgresoAsync(solEnv.SolicitudEgresoId,
                new DecidirSolicitudEgresoDto { RowVersion = solEnv.RowVersion, Decision = "APROBAR" }, UserAnalistaEgresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoAutorizado, exSelfApr.Tipo);

        // Observar sin comentario -> 400; con comentario -> Observada; reenvío -> EnAprobacion -> Aprobada
        var solObs = await fx.IngresosEgresos.DecidirSolicitudEgresoAsync(solEnv.SolicitudEgresoId,
            new DecidirSolicitudEgresoDto { RowVersion = solEnv.RowVersion, Decision = "OBSERVAR", Comentario = "Adjuntar recibo" }, UserAprobador, CancellationToken.None);
        Assert.Equal("Observada", solObs.Estado);

        var solReenv = await fx.IngresosEgresos.EnviarSolicitudEgresoAsync(solObs.SolicitudEgresoId,
            new EnviarSolicitudEgresoDto { RowVersion = solObs.RowVersion }, UserAnalistaEgresos, CancellationToken.None);

        var solApr = await fx.IngresosEgresos.DecidirSolicitudEgresoAsync(solReenv.SolicitudEgresoId,
            new DecidirSolicitudEgresoDto { RowVersion = solReenv.RowVersion, Decision = "APROBAR", Comentario = "Conforme" }, UserAprobador, CancellationToken.None);
        Assert.Equal("Aprobada", solApr.Estado);
        Assert.Equal(2, solApr.Aprobaciones.Count);

        var egreso = await fx.IngresosEgresos.RegistrarEgresoAsync(new RegistrarEgresoTesoreriaDto
        {
            SolicitudEgresoId = solApr.SolicitudEgresoId,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaPen1Id,
            Referencia = "OP-EGR-200"
        }, UserEjecutor, CancellationToken.None);

        // SoD: aprobador ni solicitante pueden ejecutar el egreso
        var exAprExec = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.EjecutarEgresoAsync(egreso.EgresoTesoreriaId,
                new EjecutarEgresoTesoreriaDto { RowVersion = egreso.RowVersion }, UserAprobador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoAutorizado, exAprExec.Tipo);

        var exSolExec = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.EjecutarEgresoAsync(egreso.EgresoTesoreriaId,
                new EjecutarEgresoTesoreriaDto { RowVersion = egreso.RowVersion }, UserAnalistaEgresos, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoAutorizado, exSolExec.Tipo);

        var egrExec = await fx.IngresosEgresos.EjecutarEgresoAsync(egreso.EgresoTesoreriaId,
            new EjecutarEgresoTesoreriaDto { RowVersion = egreso.RowVersion }, UserEjecutor, CancellationToken.None);
        Assert.Equal("Ejecutado", egrExec.Estado);
        Assert.NotNull(egrExec.MovimientoBancarioId);

        var mov = await fx.Bancos.ObtenerMovimientoBancarioPorIdAsync(egrExec.MovimientoBancarioId!.Value, CancellationToken.None);
        Assert.Equal(200m, mov.Cargo);

        var asEgr = await fx.Contabilidad.GenerarAsientoEgresoAsync(egrExec.EgresoTesoreriaId, UserContador);
        Assert.Equal("CREADO", asEgr.TipoResultado);
        Assert.Equal("636", asEgr.Detalles.Single(d => d.Debe > 0).CodigoCuenta);
        Assert.Equal("1041", asEgr.Detalles.Single(d => d.Haber > 0).CodigoCuenta);

        await fx.DaAsiento.ContabilizarAsync(asEgr.AsientoContableId, UserContador,
            new Models.DTOs.Contabilidad.ContabilizarAsientoDto { RowVersion = asEgr.RowVersionAsiento });

        var egrFinal = await fx.IngresosEgresos.ObtenerEgresoPorIdAsync(egrExec.EgresoTesoreriaId, CancellationToken.None);
        Assert.Equal("Contabilizado", egrFinal.Estado);
    }

    [Fact]
    public async Task EgresoTesoreria_EfectivoCaja_ImpideSaldoInsuficiente_Y_RechazoBloqueaEjecucion()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        var cat = await fx.IngresosEgresos.CrearCategoriaEgresoAsync(new CrearCategoriaEgresoDto
        {
            Codigo = "EGR_CAJ",
            Nombre = "Gasto menor",
            CuentaContableId = fx.Id659
        }, UserContador, CancellationToken.None);

        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-EGR",
            Nombre = "Caja S1",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            CuentaContableId = fx.Id1011
        }, UserContador, CancellationToken.None);
        await fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 50m }, UserCajero, CancellationToken.None);

        var sol = await fx.IngresosEgresos.CrearSolicitudEgresoAsync(new CrearSolicitudEgresoDto
        {
            SucursalId = fx.Sucursal1Id,
            CategoriaEgresoId = cat.CategoriaEgresoId,
            BeneficiarioNombre = "Proveedor Local",
            MonedaCodigo = "PEN",
            ImporteSolicitado = 80m,
            Concepto = "Compra menor",
            DocumentoSustento = "BOL-1"
        }, UserAnalistaEgresos, CancellationToken.None);

        var env = await fx.IngresosEgresos.EnviarSolicitudEgresoAsync(sol.SolicitudEgresoId,
            new EnviarSolicitudEgresoDto { RowVersion = sol.RowVersion }, UserAnalistaEgresos, CancellationToken.None);
        var apr = await fx.IngresosEgresos.DecidirSolicitudEgresoAsync(env.SolicitudEgresoId,
            new DecidirSolicitudEgresoDto { RowVersion = env.RowVersion, Decision = "APROBAR" }, UserAprobador, CancellationToken.None);

        // Saldo caja = 50, egreso = 80 -> 422
        var exSaldo = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.RegistrarEgresoAsync(new RegistrarEgresoTesoreriaDto
            {
                SolicitudEgresoId = apr.SolicitudEgresoId,
                MedioPagoCodigo = "EFECTIVO",
                CajaId = caja.CajaId,
                Referencia = "EGR-EF-80"
            }, UserEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exSaldo.Tipo);

        // Solicitud rechazada tampoco permite registrar egreso
        var sol2 = await fx.IngresosEgresos.CrearSolicitudEgresoAsync(new CrearSolicitudEgresoDto
        {
            SucursalId = fx.Sucursal1Id,
            CategoriaEgresoId = cat.CategoriaEgresoId,
            BeneficiarioNombre = "Otro",
            MonedaCodigo = "PEN",
            ImporteSolicitado = 10m,
            Concepto = "Rechazable",
            DocumentoSustento = "BOL-2"
        }, UserAnalistaEgresos, CancellationToken.None);
        var env2 = await fx.IngresosEgresos.EnviarSolicitudEgresoAsync(sol2.SolicitudEgresoId,
            new EnviarSolicitudEgresoDto { RowVersion = sol2.RowVersion }, UserAnalistaEgresos, CancellationToken.None);
        var rej = await fx.IngresosEgresos.DecidirSolicitudEgresoAsync(env2.SolicitudEgresoId,
            new DecidirSolicitudEgresoDto { RowVersion = env2.RowVersion, Decision = "RECHAZAR", Comentario = "No procede" }, UserAprobador, CancellationToken.None);
        Assert.Equal("Rechazada", rej.Estado);

        var exRej = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.IngresosEgresos.RegistrarEgresoAsync(new RegistrarEgresoTesoreriaDto
            {
                SolicitudEgresoId = rej.SolicitudEgresoId,
                MedioPagoCodigo = "TRANSFERENCIA",
                CuentaBancariaId = fx.CuentaPen1Id,
                Referencia = "EGR-REJ"
            }, UserEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exRej.Tipo);
    }

    // =========================================================================
    // 15..20 CAJA, SESIONES, ARQUEO Y CIERRE CON/SIN DIFERENCIA
    // =========================================================================

    [Fact]
    public async Task Caja_AperturaUnica_Movimientos_ArqueoDenominaciones_Y_CierreConDiferenciaTolerada()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-PRIN",
            Nombre = "Caja General S1",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            CuentaContableId = fx.Id1011,
            ResponsableUsuarioId = UserCajero,
            ToleranciaDiferencia = 5.00m
        }, UserContador, CancellationToken.None);

        var sesion = await fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 500m }, UserCajero, CancellationToken.None);
        Assert.Equal(500m, sesion.SaldoTeorico);

        // No dos sesiones abiertas simultáneas -> 409
        var exDoble = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 100m }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exDoble.Tipo);

        // Movimientos válidos e intento de saldo negativo -> 422
        await fx.CajaFondo.RegistrarMovimientoCajaAsync(caja.CajaId, new RegistrarMovimientoCajaDto
        {
            TipoMovimiento = "INGRESO", Importe = 200m, EsIngreso = true, Referencia = "MC-01", Concepto = "Venta efectivo"
        }, UserCajero, CancellationToken.None);

        var exNeg = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.RegistrarMovimientoCajaAsync(caja.CajaId, new RegistrarMovimientoCajaDto
            {
                TipoMovimiento = "EGRESO", Importe = 900m, EsIngreso = false, Referencia = "MC-NEG", Concepto = "Excede"
            }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exNeg.Tipo);

        // Arqueo con denominaciones inconsistentes -> 400
        var exArqBad = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.RegistrarArqueoAsync(caja.CajaId, new RegistrarArqueoCajaDto
            {
                EfectivoContado = 500m,
                Detalles = [new ArqueoDenominacionDto { Denominacion = 100m, Cantidad = 6 }]
            }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exArqBad.Tipo);

        // Arqueo con faltante de 3.00 (697 vs 700)
        var arqueo = await fx.CajaFondo.RegistrarArqueoAsync(caja.CajaId, new RegistrarArqueoCajaDto
        {
            EfectivoContado = 697m,
            OtrosMedios = 0m,
            Detalles =
            [
                new ArqueoDenominacionDto { Denominacion = 100m, Cantidad = 6 },
                new ArqueoDenominacionDto { Denominacion = 50m, Cantidad = 1 },
                new ArqueoDenominacionDto { Denominacion = 20m, Cantidad = 2 },
                new ArqueoDenominacionDto { Denominacion = 7m, Cantidad = 1 }
            ]
        }, UserCajero, CancellationToken.None);
        Assert.Equal(-3.00m, arqueo.Diferencia);
        Assert.Equal("Registrado", arqueo.Estado);

        var sesionesLive = await fx.CajaFondo.ListarSesionesCajaAsync(caja.CajaId, CancellationToken.None);
        var rvSesion = sesionesLive.Single().RowVersion;

        // Cierre con diferencia != 0 sin motivo -> 400
        var exSinMotivo = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.CerrarCajaAsync(caja.CajaId, new CerrarCajaDto
            {
                RowVersion = rvSesion, SaldoContado = 697m, MotivoDiferencia = null
            }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exSinMotivo.Tipo);

        // Cierre con diferencia fuera de tolerancia (-20 vs tolerancia 5) -> 422
        var exFueraTol = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.CerrarCajaAsync(caja.CajaId, new CerrarCajaDto
            {
                RowVersion = rvSesion, SaldoContado = 680m, MotivoDiferencia = "Faltante grande"
            }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exFueraTol.Tipo);

        // Cierre válido dentro de tolerancia (-3.00)
        var cierre = await fx.CajaFondo.CerrarCajaAsync(caja.CajaId, new CerrarCajaDto
        {
            RowVersion = rvSesion, SaldoContado = 697m, MotivoDiferencia = "Faltante sencillo"
        }, UserCajero, CancellationToken.None);
        Assert.Equal("Cerrada", cierre.Estado);
        Assert.Equal(-3.00m, cierre.Diferencia);

        // Operación sobre caja cerrada -> 422
        var exMovCerr = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.RegistrarMovimientoCajaAsync(caja.CajaId, new RegistrarMovimientoCajaDto
            {
                TipoMovimiento = "INGRESO", Importe = 10m, EsIngreso = true, Referencia = "POST-CIE", Concepto = "Cerrada"
            }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exMovCerr.Tipo);

        // Asiento de diferencia faltante (6591 Debe / 1011 Haber) y contabilizar
        var asDif = await fx.Contabilidad.GenerarAsientoDiferenciaCajaAsync(cierre.CajaSesionId, UserContador);
        Assert.Equal("CREADO", asDif.TipoResultado);
        Assert.Equal("6591", asDif.Detalles.Single(d => d.Debe > 0).CodigoCuenta);
        Assert.Equal("1011", asDif.Detalles.Single(d => d.Haber > 0).CodigoCuenta);
        Assert.Equal(3.00m, asDif.TotalDebe);
    }

    // =========================================================================
    // 21..26 FONDO FIJO / CAJA CHICA
    // =========================================================================

    [Fact]
    public async Task FondoFijo_EntregaSinGasto_RendicionDuplicadosSaldo_Aprobacion_AsientoYReposicion()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        var cat1 = await fx.IngresosEgresos.CrearCategoriaEgresoAsync(new CrearCategoriaEgresoDto
        {
            Codigo = "FF_MOV", Nombre = "Movilidad", CuentaContableId = fx.Id636
        }, UserContador, CancellationToken.None);
        var cat2 = await fx.IngresosEgresos.CrearCategoriaEgresoAsync(new CrearCategoriaEgresoDto
        {
            Codigo = "FF_SUM", Nombre = "Suministros", CuentaContableId = fx.Id659
        }, UserContador, CancellationToken.None);

        var fondo = await fx.CajaFondo.CrearFondoFijoAsync(new CrearFondoFijoDto
        {
            Codigo = "FF-01",
            Nombre = "Caja Chica Sede 1",
            SucursalId = fx.Sucursal1Id,
            ResponsableUsuarioId = UserRespFondo,
            MonedaCodigo = "PEN",
            ImporteAutorizado = 500m,
            CuentaContableId = fx.Id1021
        }, UserContador, CancellationToken.None);
        Assert.Equal(0m, fondo.SaldoDisponible);

        // Escenario 22: Entrega hasta límite sin reconocer gasto contable todavía
        var exSup = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.EntregarFondoFijoAsync(fondo.FondoFijoId, new EntregarFondoFijoDto
            {
                ImporteEntregado = 600m, MedioPagoCodigo = "TRANSFERENCIA", CuentaBancariaId = fx.CuentaPen1Id, Referencia = "FF-EXC"
            }, UserEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exSup.Tipo);

        var asientosAntes = await fx.Db.AsientoContable.CountAsync();
        var entrega = await fx.CajaFondo.EntregarFondoFijoAsync(fondo.FondoFijoId, new EntregarFondoFijoDto
        {
            ImporteEntregado = 500m, MedioPagoCodigo = "TRANSFERENCIA", CuentaBancariaId = fx.CuentaPen1Id, Referencia = "FF-ENT-500"
        }, UserEjecutor, CancellationToken.None);
        Assert.Equal(asientosAntes, await fx.Db.AsientoContable.CountAsync()); // NO reconoce gasto al entregar

        var fondoAct = await fx.CajaFondo.ObtenerFondoFijoPorIdAsync(fondo.FondoFijoId, CancellationToken.None);
        Assert.Equal(500m, fondoAct.SaldoDisponible);

        // Rendición > SaldoDisponible -> 422
        var exExcedeSaldo = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.RegistrarRendicionAsync(new RegistrarRendicionFondoDto
            {
                FondoFijoId = fondo.FondoFijoId,
                EntregaFondoFijoId = entrega.EntregaFondoFijoId,
                Detalles =
                [
                    new RendicionFondoDetalleCrearDto
                    {
                        FechaGasto = HoraPeru.Hoy(), CategoriaEgresoId = cat1.CategoriaEgresoId,
                        TipoDocumento = "BOLETA", SerieDocumento = "B001", NumeroDocumento = "999",
                        RucProveedor = "20900000044", NombreProveedor = "Taxi", Concepto = "Pasajes", Importe = 600m
                    }
                ]
            }, UserRespFondo, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exExcedeSaldo.Tipo);

        // Rendición multicategoría por 300m
        var rendicion = await fx.CajaFondo.RegistrarRendicionAsync(new RegistrarRendicionFondoDto
        {
            FondoFijoId = fondo.FondoFijoId,
            EntregaFondoFijoId = entrega.EntregaFondoFijoId,
            ImporteDevuelto = 0m,
            Detalles =
            [
                new RendicionFondoDetalleCrearDto
                {
                    FechaGasto = HoraPeru.Hoy(), CategoriaEgresoId = cat1.CategoriaEgresoId, CentroCostoId = fx.CentroCostoId,
                    TipoDocumento = "BOLETA", SerieDocumento = "B001", NumeroDocumento = "0001",
                    RucProveedor = "20900000044", NombreProveedor = "Movil SA", Concepto = "Movilidad", Importe = 180m
                },
                new RendicionFondoDetalleCrearDto
                {
                    FechaGasto = HoraPeru.Hoy(), CategoriaEgresoId = cat2.CategoriaEgresoId, CentroCostoId = fx.CentroCostoId,
                    TipoDocumento = "BOLETA", SerieDocumento = "B002", NumeroDocumento = "0002",
                    RucProveedor = "20200047219", NombreProveedor = "Papelera", Concepto = "Utiles", Importe = 120m
                }
            ]
        }, UserRespFondo, CancellationToken.None);
        Assert.Equal(300m, rendicion.ImporteGastado);

        fondoAct = await fx.CajaFondo.ObtenerFondoFijoPorIdAsync(fondo.FondoFijoId, CancellationToken.None);
        Assert.Equal(200m, fondoAct.SaldoDisponible);

        // Escenario 23: Comprobante duplicado en nueva entrega -> 409
        var fondo2 = await fx.CajaFondo.CrearFondoFijoAsync(new CrearFondoFijoDto
        {
            Codigo = "FF-02", Nombre = "Segundo fondo", SucursalId = fx.Sucursal1Id, ResponsableUsuarioId = UserRespFondo,
            MonedaCodigo = "PEN", ImporteAutorizado = 300m, CuentaContableId = fx.Id1021
        }, UserContador, CancellationToken.None);
        var ent2 = await fx.CajaFondo.EntregarFondoFijoAsync(fondo2.FondoFijoId, new EntregarFondoFijoDto
        {
            ImporteEntregado = 300m, MedioPagoCodigo = "TRANSFERENCIA", CuentaBancariaId = fx.CuentaPen1Id, Referencia = "FF2-ENT"
        }, UserEjecutor, CancellationToken.None);

        var exDupDoc = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.RegistrarRendicionAsync(new RegistrarRendicionFondoDto
            {
                FondoFijoId = fondo2.FondoFijoId,
                EntregaFondoFijoId = ent2.EntregaFondoFijoId,
                Detalles =
                [
                    new RendicionFondoDetalleCrearDto
                    {
                        FechaGasto = HoraPeru.Hoy(), CategoriaEgresoId = cat1.CategoriaEgresoId,
                        TipoDocumento = "BOLETA", SerieDocumento = "B001", NumeroDocumento = "0001",
                        RucProveedor = "20900000044", NombreProveedor = "Movil SA", Concepto = "Duplicado", Importe = 50m
                    }
                ]
            }, UserRespFondo, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exDupDoc.Tipo);

        // SoD aprobación de rendición: responsable no puede aprobar -> 403
        var exSodRen = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.DecidirRendicionAsync(rendicion.RendicionFondoFijoId,
                new DecidirRendicionFondoDto { RowVersion = rendicion.RowVersion, Decision = "APROBAR" }, UserRespFondo, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoAutorizado, exSodRen.Tipo);

        var rendApr = await fx.CajaFondo.DecidirRendicionAsync(rendicion.RendicionFondoFijoId,
            new DecidirRendicionFondoDto { RowVersion = rendicion.RowVersion, Decision = "APROBAR" }, UserAprobador, CancellationToken.None);
        Assert.Equal("Aprobada", rendApr.Estado);

        // Escenario 24: Reconocimiento contable multicategoría abonando 1021 (sin tocar 1011 ni 1041)
        var asRen = await fx.Contabilidad.GenerarAsientoRendicionFondoAsync(rendApr.RendicionFondoFijoId, UserContador);
        Assert.Equal(3, asRen.Detalles.Count);
        Assert.Equal(180m, asRen.Detalles.Single(d => d.CodigoCuenta == "636").Debe);
        Assert.Equal(120m, asRen.Detalles.Single(d => d.CodigoCuenta == "659").Debe);
        Assert.Equal(300m, asRen.Detalles.Single(d => d.CodigoCuenta == "1021").Haber);
        Assert.DoesNotContain(asRen.Detalles, d => d.CodigoCuenta is "1011" or "1041");

        // Reposición superior al rendido (350 > 300) -> 422
        var exSupRen = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.CajaFondo.ReponerFondoFijoAsync(rendApr.RendicionFondoFijoId, new ReponerFondoFijoDto
            {
                RowVersionRendicion = rendApr.RowVersion,
                ImporteRepuesto = 350m,
                MedioPagoCodigo = "TRANSFERENCIA",
                CuentaBancariaId = fx.CuentaPen1Id,
                Referencia = "REP-EXC"
            }, UserEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exSupRen.Tipo);

        var rep = await fx.CajaFondo.ReponerFondoFijoAsync(rendApr.RendicionFondoFijoId, new ReponerFondoFijoDto
        {
            RowVersionRendicion = rendApr.RowVersion,
            ImporteRepuesto = 300m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaPen1Id,
            Referencia = "REP-FF-300"
        }, UserEjecutor, CancellationToken.None);
        Assert.Equal("Ejecutada", rep.Estado);

        fondoAct = await fx.CajaFondo.ObtenerFondoFijoPorIdAsync(fondo.FondoFijoId, CancellationToken.None);
        Assert.Equal(500m, fondoAct.SaldoDisponible);

        var asRep = await fx.Contabilidad.GenerarAsientoReposicionFondoAsync(rep.ReposicionFondoFijoId, UserContador);
        Assert.Equal("1021", asRep.Detalles.Single(d => d.Debe > 0).CodigoCuenta);
        Assert.Equal("1041", asRep.Detalles.Single(d => d.Haber > 0).CodigoCuenta);
    }

    // =========================================================================
    // 27..35 BANCOS, TRANSFERENCIAS, CAJA<->BANCO, COMISIONES Y SQLITE RELACIONAL
    // =========================================================================

    [Fact]
    public async Task Bancos_TransferenciaPenYUsd_DepositoRetiroCajaBanco_Comision_Y_SoD()
    {
        await using var fx = await Fase3Fixture.CrearInMemoryAsync();

        // 1) Transferencia misma moneda PEN -> PEN (1041 -> 1042)
        var exSame = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
            {
                CuentaOrigenId = fx.CuentaPen1Id, CuentaDestinoId = fx.CuentaPen1Id,
                SucursalOrigenId = fx.Sucursal1Id, SucursalDestinoId = fx.Sucursal2Id,
                ImporteOrigen = 100m, Referencia = "SAME", Concepto = "Misma cuenta"
            }, UserProgramador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exSame.Tipo);

        var trf = await fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
        {
            CuentaOrigenId = fx.CuentaPen1Id, CuentaDestinoId = fx.CuentaPen2Id,
            SucursalOrigenId = fx.Sucursal1Id, SucursalDestinoId = fx.Sucursal2Id,
            ImporteOrigen = 400m, Referencia = "TRF-PEN-400", Concepto = "Traslado entre sucursales"
        }, UserProgramador, CancellationToken.None);
        Assert.Equal(400m, trf.ImporteDestino);

        // Autorizar por mismo creador -> 403
        var exSelfAut = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Bancos.AutorizarTransferenciaAsync(trf.TransferenciaBancariaId,
                new AutorizarTransferenciaBancariaDto { RowVersion = trf.RowVersion }, UserProgramador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoAutorizado, exSelfAut.Tipo);

        var trfAut = await fx.Bancos.AutorizarTransferenciaAsync(trf.TransferenciaBancariaId,
            new AutorizarTransferenciaBancariaDto { RowVersion = trf.RowVersion }, UserAprobador, CancellationToken.None);

        // Ejecutar por autorizador -> 403
        var exAutEj = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Bancos.EjecutarTransferenciaAsync(trfAut.TransferenciaBancariaId,
                new EjecutarTransferenciaBancariaDto { RowVersion = trfAut.RowVersion }, UserAprobador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoAutorizado, exAutEj.Tipo);

        var trfEj = await fx.Bancos.EjecutarTransferenciaAsync(trfAut.TransferenciaBancariaId,
            new EjecutarTransferenciaBancariaDto { RowVersion = trfAut.RowVersion }, UserEjecutor, CancellationToken.None);
        Assert.Equal("Ejecutada", trfEj.Estado);
        Assert.NotNull(trfEj.MovimientoSalidaId);
        Assert.NotNull(trfEj.MovimientoEntradaId);

        var asTrf = await fx.Contabilidad.GenerarAsientoTransferenciaBancariaAsync(trfEj.TransferenciaBancariaId, UserContador);
        Assert.Equal("1042", asTrf.Detalles.Single(d => d.Debe > 0).CodigoCuenta);
        Assert.Equal("1041", asTrf.Detalles.Single(d => d.Haber > 0).CodigoCuenta);

        // 2) Transferencia PEN -> USD con TC = 3.75 (375 PEN => 100 USD)
        var trfFx = await fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
        {
            CuentaOrigenId = fx.CuentaPen1Id, CuentaDestinoId = fx.CuentaUsdId,
            SucursalOrigenId = fx.Sucursal1Id, SucursalDestinoId = fx.Sucursal1Id,
            TipoCambio = 3.75m, ImporteOrigen = 375.00m,
            Referencia = "TRF-FX-01", Concepto = "Compra dólares"
        }, UserProgramador, CancellationToken.None);
        Assert.Equal(100.00m, trfFx.ImporteDestino);

        var trfFxAut = await fx.Bancos.AutorizarTransferenciaAsync(trfFx.TransferenciaBancariaId,
            new AutorizarTransferenciaBancariaDto { RowVersion = trfFx.RowVersion }, UserAprobador, CancellationToken.None);
        var trfFxEj = await fx.Bancos.EjecutarTransferenciaAsync(trfFxAut.TransferenciaBancariaId,
            new EjecutarTransferenciaBancariaDto { RowVersion = trfFxAut.RowVersion }, UserEjecutor, CancellationToken.None);
        var asTrfFx = await fx.Contabilidad.GenerarAsientoTransferenciaBancariaAsync(trfFxEj.TransferenciaBancariaId, UserContador);
        Assert.Equal("PEN", asTrfFx.MonedaCodigo);
        Assert.Equal(375.00m, asTrfFx.TotalDebe);

        // 3) Depósito Caja -> Banco y Retiro Banco -> Caja
        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-BCO", Nombre = "Caja Depósito", SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN", CuentaContableId = fx.Id1011
        }, UserContador, CancellationToken.None);
        await fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 500m }, UserCajero, CancellationToken.None);

        var dep = await fx.Bancos.RegistrarDepositoCajaBancoAsync(new OperacionCajaBancoDto
        {
            CajaId = caja.CajaId, CuentaBancariaId = fx.CuentaPen1Id, Importe = 300m,
            Referencia = "DEP-CB-01", Concepto = "Remesa a banco"
        }, UserCajero, CancellationToken.None);
        Assert.Equal(200m, dep.SaldoCajaPosterior);
        Assert.Equal("Propuesto", dep.EstadoAsiento);

        var ret = await fx.Bancos.RegistrarRetiroBancoCajaAsync(new OperacionCajaBancoDto
        {
            CajaId = caja.CajaId, CuentaBancariaId = fx.CuentaPen1Id, Importe = 50m,
            Referencia = "RET-BC-01", Concepto = "Reposición sencillo"
        }, UserCajero, CancellationToken.None);
        Assert.Equal(250m, ret.SaldoCajaPosterior);

        // 4) Comisión bancaria + duplicado
        var com = await fx.Bancos.RegistrarComisionBancariaAsync(new RegistrarComisionBancariaDto
        {
            CuentaBancariaId = fx.CuentaPen1Id, SucursalId = fx.Sucursal1Id, Importe = 25m,
            Referencia = "COMI-01", Concepto = "Mantenimiento cuenta"
        }, UserEjecutor, CancellationToken.None);
        Assert.Equal("Confirmada", com.Estado);

        var exComDup = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Bancos.RegistrarComisionBancariaAsync(new RegistrarComisionBancariaDto
            {
                CuentaBancariaId = fx.CuentaPen1Id, SucursalId = fx.Sucursal1Id, Importe = 25m,
                Referencia = "COMI-01", Concepto = "Mantenimiento duplicado"
            }, UserEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exComDup.Tipo);

        var asCom = await fx.Contabilidad.GenerarAsientoComisionBancariaAsync(com.ComisionBancariaId, UserContador);
        Assert.Equal("6391", asCom.Detalles.Single(d => d.Debe > 0).CodigoCuenta);
        Assert.Equal("1041", asCom.Detalles.Single(d => d.Haber > 0).CodigoCuenta);
    }

    [Fact]
    public async Task SqliteRelacional_ValidaIndicesFiltrados_Checks_Y_PcgeVersionamiento()
    {
        await using var fx = await Fase3Fixture.CrearSqliteAsync();

        // Verificar PCGE versionado agrega cuentas Fase 3 idempotente y sin borrar existentes
        var pcge = new PlanContablePcgeService(fx.Db);
        var resPcge1 = await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", UserContador);
        var resPcge2 = await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", UserContador);
        Assert.Equal(0, resPcge2.CuentasInsertadas);
        Assert.True(await fx.Db.CuentaContable.AnyAsync(c => c.Codigo == "1021"));
        Assert.True(await fx.Db.CuentaContable.AnyAsync(c => c.Codigo == "1042"));
        Assert.True(await fx.Db.CuentaContable.AnyAsync(c => c.Codigo == "6391"));
        Assert.True(await fx.Db.CuentaContable.AnyAsync(c => c.Codigo == "6591"));
        Assert.True(await fx.Db.CuentaContable.AnyAsync(c => c.Codigo == "7591"));

        // Validar periodo cerrado bloquea operación Caja-Banco
        var periodo = await fx.Db.PeriodoContable.FirstAsync();
        periodo.Estado = EstadoPeriodoContable.Cerrado;
        await fx.Db.SaveChangesAsync();

        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-SQL", Nombre = "Caja SQLite", SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN", CuentaContableId = fx.Id1011
        }, UserContador, CancellationToken.None);
        await fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 200m }, UserCajero, CancellationToken.None);

        var exPer = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Bancos.RegistrarDepositoCajaBancoAsync(new OperacionCajaBancoDto
            {
                CajaId = caja.CajaId, CuentaBancariaId = fx.CuentaPen1Id, Importe = 50m,
                Referencia = "DEP-PER-CERR", Concepto = "Bloqueado"
            }, UserCajero, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exPer.Tipo);

        // Reabrir periodo y completar depósito caja->banco en SQLite relacional (FK + CHECK + filtered unique index)
        periodo.Estado = EstadoPeriodoContable.Abierto;
        await fx.Db.SaveChangesAsync();

        var dep = await fx.Bancos.RegistrarDepositoCajaBancoAsync(new OperacionCajaBancoDto
        {
            CajaId = caja.CajaId, CuentaBancariaId = fx.CuentaPen1Id, Importe = 50m,
            Referencia = "DEP-SQL-01", Concepto = "Deposito real SQLite"
        }, UserCajero, CancellationToken.None);
        Assert.Equal(150m, dep.SaldoCajaPosterior);

        // Verificar que se crearon todas las 21 tablas de Fase 3 en SQLite DDL
        var conn = fx.SqliteConnection!;
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('CategoriaIngreso','IngresoTesoreria','IngresoTesoreriaDetalle','CategoriaEgreso','SolicitudEgreso','SolicitudEgresoDetalle','AprobacionEgreso','EgresoTesoreria','Caja','CajaSesion','MovimientoCaja','ArqueoCaja','ArqueoCajaDetalle','FondoFijo','EntregaFondoFijo','RendicionFondoFijo','RendicionFondoFijoDetalle','ReposicionFondoFijo','MovimientoBancario','TransferenciaBancaria','ComisionBancaria');";
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        Assert.Equal(21, count);
    }

    [Fact]
    public async Task RetryingExecutionStrategy_TransaccionesFase3_NoLanzanInvalidOperationException()
    {
        var tracker = new RetryingStrategyTracker();
        await using var fx = await Fase3Fixture.CrearSqliteAsync(retryingTracker: tracker);

        var estrategia = fx.Db.Database.CreateExecutionStrategy();
        Assert.True(estrategia.RetriesOnFailure);

        // Regresión: sin CreateExecutionStrategy().ExecuteAsync(...), BeginTransactionAsync directa falla con RetriesOnFailure = true
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await using var _ = await fx.Db.Database.BeginTransactionAsync();
        });

        var cat = await fx.IngresosEgresos.CrearCategoriaIngresoAsync(new CrearCategoriaIngresoDto
        {
            Codigo = "INT_RETRY",
            Nombre = "Intereses Retrying Test",
            CuentaContableId = fx.Id772,
            EsAnticipo = false
        }, UserContador, CancellationToken.None);

        var ejecucionesAntes = tracker.ExecuteCalls;

        var ingreso = await fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
        {
            CategoriaIngresoId = cat.CategoriaIngresoId,
            TerceroTipo = "BANCO",
            TerceroNombre = "Banco Retrying Test",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            Importe = 250.00m,
            MedioPagoCodigo = "TRANSFERENCIA",
            CuentaBancariaId = fx.CuentaPen1Id,
            Referencia = "RETRY-ING-001",
            DocumentoTipo = "NOTA_ABONO",
            DocumentoNumero = "NA-RT-001",
            Concepto = "Validación con RetryingExecutionStrategy"
        }, UserAnalistaIngresos, CancellationToken.None);

        Assert.Equal("Registrado", ingreso.Estado);
        Assert.Equal(250.00m, ingreso.Importe);

        var confirmado = await fx.IngresosEgresos.ConfirmarIngresoAsync(
            ingreso.IngresoTesoreriaId,
            new ConfirmarIngresoTesoreriaDto { RowVersion = ingreso.RowVersion },
            UserAnalistaIngresos,
            CancellationToken.None);

        Assert.Equal("Confirmado", confirmado.Estado);
        Assert.NotNull(confirmado.MovimientoBancarioId);

        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-RT",
            Nombre = "Caja Retrying Test",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN",
            CuentaContableId = fx.Id1011,
            ResponsableUsuarioId = UserCajero
        }, UserContador, CancellationToken.None);

        var sesion = await fx.CajaFondo.AbrirCajaAsync(
            caja.CajaId,
            new AbrirCajaDto { SaldoInicial = 500.00m, Observacion = "Apertura Retrying" },
            UserCajero,
            CancellationToken.None);

        Assert.Equal("Abierta", sesion.Estado);
        Assert.Equal(500.00m, sesion.SaldoTeorico);

        var transferencia = await fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
        {
            CuentaOrigenId = fx.CuentaPen1Id,
            CuentaDestinoId = fx.CuentaPen2Id,
            SucursalOrigenId = fx.Sucursal1Id,
            SucursalDestinoId = fx.Sucursal2Id,
            ImporteOrigen = 100.00m,
            Referencia = "RETRY-TRF-001",
            Concepto = "Transferencia Retrying"
        }, UserProgramador, CancellationToken.None);

        Assert.Equal("Registrada", transferencia.Estado);
        Assert.Equal(100.00m, transferencia.ImporteOrigen);

        // Verificar que las 4 operaciones transaccionales ejecutaron CreateExecutionStrategy().ExecuteAsync(...)
        Assert.True(tracker.ExecuteCalls - ejecucionesAntes >= 4);
    }
}

file sealed class Fase3Fixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection? SqliteConnection { get; }
    public Fase3StubScope Scope { get; }
    public IngresosEgresosTesoreriaService IngresosEgresos { get; }
    public CajaFondoFijoService CajaFondo { get; }
    public ContabilidadFase3Service Contabilidad { get; }
    public BancosTesoreriaService Bancos { get; }
    public DAAsientoContable DaAsiento { get; }

    public int Sucursal1Id => 1;
    public int Sucursal2Id => 2;
    public int CentroCostoId => 1;
    public int CuentaPen1Id => 1;
    public int CuentaPen2Id => 2;
    public int CuentaUsdId => 3;

    public int Id1011 { get; private set; }
    public int Id1021 { get; private set; }
    public int Id1041 { get; private set; }
    public int Id1042 { get; private set; }
    public int Id636 { get; private set; }
    public int Id6391 { get; private set; }
    public int Id659 { get; private set; }
    public int Id6591 { get; private set; }
    public int Id759 { get; private set; }
    public int Id7591 { get; private set; }
    public int Id772 { get; private set; }

    private Fase3Fixture(ApplicationDbContext db, SqliteConnection? conn, Fase3StubScope scope)
    {
        Db = db;
        SqliteConnection = conn;
        Scope = scope;
        IngresosEgresos = new IngresosEgresosTesoreriaService(db, scope);
        CajaFondo = new CajaFondoFijoService(db, scope);
        var motor = new MotorContableService(db, new GeneradorAsientoService(db), scope, NullLogger<MotorContableService>.Instance);
        Contabilidad = new ContabilidadFase3Service(db, motor, scope);
        Bancos = new BancosTesoreriaService(db, scope, Contabilidad);
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
    }

    public static async Task<Fase3Fixture> CrearInMemoryAsync(HashSet<int>? permitidas = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase3_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new Fase3Fixture(new ApplicationDbContext(opts), null, new Fase3StubScope(permitidas));
        await fx.SembrarAsync();
        return fx;
    }

    public static async Task<Fase3Fixture> CrearSqliteAsync(
        HashSet<int>? permitidas = null,
        RetryingStrategyTracker? retryingTracker = null)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var builder = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn);
        if (retryingTracker is not null)
        {
            builder.ReplaceService<IExecutionStrategyFactory, TestRetryingExecutionStrategyFactory>();
        }
        var opts = builder.Options;
        if (retryingTracker is not null)
            builder.AddInterceptors(new RetryingTransactionGuardInterceptor(retryingTracker));
        opts = builder.Options;
        var db = new SqliteFase3DbContext(opts, retryingTracker);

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

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = ddl + ";";
                await cmd.ExecuteNonQueryAsync();
            }
        }

        var fx = new Fase3Fixture(db, conn, new Fase3StubScope(permitidas));
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        var hoy = HoraPeru.Hoy();
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Moneda.AddRange(
            new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true },
            new Moneda { MonedaCodigo = "USD", Nombre = "Dólar", Simbolo = "$", EsMonedaBase = false, Habilitada = true });

        Db.TipoCambio.Add(new TipoCambio
        {
            MonedaOrigenCodigo = "USD", MonedaDestinoCodigo = "PEN", Fecha = hoy,
            TasaCompra = 3.74m, TasaVenta = 3.75m
        });

        Db.Sucursal.AddRange(
            new Sucursal { Id = 1, Codigo = "S01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new Sucursal { Id = 2, Codigo = "S02", Nombre = "Sucursal 2", TipoSucursal = "TIENDA", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.CentroCosto.Add(new CentroCosto { CentroCostoId = 1, Codigo = "CC-01", Nombre = "Operaciones Tienda" });

        Db.PeriodoContable.Add(new PeriodoContable
        {
            Anio = hoy.Year, Mes = hoy.Month, Estado = EstadoPeriodoContable.Abierto,
            FechaCreacion = ahora, CreadoPorUsuarioId = 1, Habilitado = true, RowVersion = rv
        });

        for (var uid = 201; uid <= 210; uid++)
        {
            Db.Usuario.Add(new Usuario
            {
                UsuarioId = uid, UsuarioName = $"u{uid}", Correo = $"u{uid}@test.pe", PasswordHash = "x",
                Nombre = "User", Apellidos = $"{uid}", FechaCreacion = ahora, Habilitado = true, RowVersion = rv
            });
        }

        var entidad = new EntidadBancaria { EntidadBancariaId = 1, CodigoSbs = "0002", Nombre = "Banco de Crédito", FechaCreacion = ahora, Habilitado = true, RowVersion = rv };
        Db.EntidadBancaria.Add(entidad);
        await Db.SaveChangesAsync();

        var pcge = new PlanContablePcgeService(Db);
        await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", 208);

        Id1011 = await ObtenerCtaIdAsync("1011");
        Id1021 = await ObtenerCtaIdAsync("1021");
        Id1041 = await ObtenerCtaIdAsync("1041");
        Id1042 = await ObtenerCtaIdAsync("1042");
        Id636 = await ObtenerCtaIdAsync("636");
        Id6391 = await ObtenerCtaIdAsync("6391");
        Id659 = await ObtenerCtaIdAsync("659");
        Id6591 = await ObtenerCtaIdAsync("6591");
        Id759 = await ObtenerCtaIdAsync("759");
        Id7591 = await ObtenerCtaIdAsync("7591");
        Id772 = await ObtenerCtaIdAsync("772");

        Db.CuentaBancaria.AddRange(
            new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, MonedaCodigo = "PEN", CuentaContableId = Id1041, NumeroCuenta = "191-0001", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaBancaria { CuentaBancariaId = 2, EntidadBancariaId = 1, MonedaCodigo = "PEN", CuentaContableId = Id1042, NumeroCuenta = "191-0002", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaBancaria { CuentaBancariaId = 3, EntidadBancariaId = 1, MonedaCodigo = "USD", CuentaContableId = Id1042, NumeroCuenta = "191-USD1", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        var ini = new DateOnly(hoy.Year, 1, 1);
        Db.ParametrizacionContable.AddRange(
            CrearParam(DAParametrizacionContable.IngresoTesoreria, null, Id1041, Id772, "CAJA", "INGRESO", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.EgresoTesoreria, null, Id636, Id1041, "EGRESO", "CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.CierreCajaDiferencia, "FALTANTE", Id6591, Id1011, "DIFERENCIA_CAJA", "CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.CierreCajaDiferencia, "SOBRANTE", Id1011, Id7591, "CAJA", "DIFERENCIA_CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.RendicionFondoFijo, null, Id636, Id1021, "EGRESO", "FONDO_FIJO", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.ReposicionFondoFijo, null, Id1021, Id1041, "FONDO_FIJO", "REPOSICION", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.TransferenciaBancaria, null, Id1042, Id1041, "BANCO_DESTINO", "BANCO_ORIGEN", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.DepositoCajaBanco, null, Id1041, Id1011, "BANCO_DESTINO", "CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.RetiroBancoCaja, null, Id1011, Id1041, "CAJA", "BANCO_ORIGEN", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.ComisionBancaria, null, Id6391, Id1041, "COMISION", "BANCO_ORIGEN", ini, ahora, rv));

        await Db.SaveChangesAsync();
    }

    private static ParametrizacionContable CrearParam(string op, string? tipoMov, int debe, int haber, string cDebe, string cHaber, DateOnly ini, DateTime ahora, byte[] rv) => new()
    {
        TipoOperacionCodigo = op,
        TipoMovimientoCodigo = tipoMov,
        CuentaDebeId = debe,
        CuentaHaberId = haber,
        FechaInicio = ini,
        FechaCreacion = ahora,
        Habilitado = true,
        RowVersion = rv,
        Detalles =
        [
            new() { Orden = 1, TipoLinea = "DEBE", Concepto = cDebe, CuentaContableId = debe, Habilitado = true },
            new() { Orden = 2, TipoLinea = "HABER", Concepto = cHaber, CuentaContableId = haber, Habilitado = true }
        ]
    };

    private async Task<int> ObtenerCtaIdAsync(string codigo) =>
        (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == codigo)).CuentaContableId;

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        if (SqliteConnection is not null)
            await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase3StubScope : ISucursalScopeService
{
    public HashSet<int>? Permitidas { get; set; }
    public Fase3StubScope(HashSet<int>? permitidas = null) => Permitidas = permitidas;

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

file sealed class RetryingStrategyTracker
{
    private int _depth;
    public int ExecuteCalls { get; set; }
    public bool InsideExecute => Volatile.Read(ref _depth) > 0;
    public void Enter() => Interlocked.Increment(ref _depth);
    public void Exit() => Interlocked.Decrement(ref _depth);
}

file sealed class RetryingTransactionGuardInterceptor : DbTransactionInterceptor
{
    private readonly RetryingStrategyTracker _tracker;

    public RetryingTransactionGuardInterceptor(RetryingStrategyTracker tracker)
    {
        _tracker = tracker;
    }

    public override InterceptionResult<System.Data.Common.DbTransaction> TransactionStarting(
        System.Data.Common.DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<System.Data.Common.DbTransaction> result)
    {
        if (!_tracker.InsideExecute)
            throw new InvalidOperationException("The configured execution strategy does not support user-initiated transactions.");
        return base.TransactionStarting(connection, eventData, result);
    }

    public override ValueTask<InterceptionResult<System.Data.Common.DbTransaction>> TransactionStartingAsync(
        System.Data.Common.DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<System.Data.Common.DbTransaction> result,
        CancellationToken cancellationToken = default)
    {
        if (!_tracker.InsideExecute)
            throw new InvalidOperationException("The configured execution strategy does not support user-initiated transactions.");
        return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
    }
}

file sealed class TestRetryingExecutionStrategyFactory : IExecutionStrategyFactory
{
    private readonly ExecutionStrategyDependencies _dependencies;

    public TestRetryingExecutionStrategyFactory(ExecutionStrategyDependencies dependencies)
    {
        _dependencies = dependencies;
    }

    public IExecutionStrategy Create()
    {
        var tracker = (_dependencies.CurrentContext.Context as SqliteFase3DbContext)?.Tracker;
        return new TestRetryingExecutionStrategy(_dependencies, tracker);
    }
}

file sealed class TestRetryingExecutionStrategy : ExecutionStrategy
{
    private readonly RetryingStrategyTracker? _tracker;

    public TestRetryingExecutionStrategy(
        ExecutionStrategyDependencies dependencies,
        RetryingStrategyTracker? tracker)
        : base(dependencies, maxRetryCount: 3, maxRetryDelay: TimeSpan.FromMilliseconds(10))
    {
        _tracker = tracker;
    }

    protected override bool ShouldRetryOn(Exception exception) => false;

    public override TResult Execute<TState, TResult>(
        TState state,
        Func<DbContext, TState, TResult> operation,
        Func<DbContext, TState, ExecutionResult<TResult>>? verifySucceeded)
    {
        if (_tracker is not null)
        {
            _tracker.ExecuteCalls++;
            _tracker.Enter();
        }
        try
        {
            return base.Execute(state, operation, verifySucceeded);
        }
        finally
        {
            _tracker?.Exit();
        }
    }

    public override async Task<TResult> ExecuteAsync<TState, TResult>(
        TState state,
        Func<DbContext, TState, CancellationToken, Task<TResult>> operation,
        Func<DbContext, TState, CancellationToken, Task<ExecutionResult<TResult>>>? verifySucceeded,
        CancellationToken cancellationToken = default)
    {
        if (_tracker is not null)
        {
            _tracker.ExecuteCalls++;
            _tracker.Enter();
        }
        try
        {
            return await base.ExecuteAsync(state, operation, verifySucceeded, cancellationToken);
        }
        finally
        {
            _tracker?.Exit();
        }
    }
}

file sealed class SqliteFase3DbContext : ApplicationDbContext
{
    public RetryingStrategyTracker? Tracker { get; }

    public SqliteFase3DbContext(DbContextOptions<ApplicationDbContext> options, RetryingStrategyTracker? tracker = null)
        : base(options)
    {
        Tracker = tracker;
    }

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
