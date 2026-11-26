using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.Tesoreria;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase4ECierreTecnicoIntegralTests
{
    private const int UsuarioContador = 801;
    private const int UsuarioContadorGeneral = 802;
    private const int UsuarioGerencia = 803;

    [Fact]
    public async Task FlujoIntegralFase4_Conciliacion_Manual_Contabilizacion_Reversion_CierreReapertura_CierreAnual_Y_EstadosFinancieros()
    {
        await using var fx = await Fase4EFixture.CrearSqliteAsync();

        // 1. Movimiento bancario previo y conciliación bancaria (Fase 4A)
        var movBco1 = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 11, 2), cargo: 0m, abono: 300.00m, referencia: "DEP-INT-01", descripcion: "Abono inicial");

        var conc = await fx.ConciliacionService.CrearAsync(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = fx.Cuenta1Id,
            Anio = 2026,
            Mes = 11,
            SaldoInicialBanco = 0m,
            SaldoFinalExtracto = 300.00m
        }, UsuarioContador, CancellationToken.None);

        await fx.ConciliacionService.ImportarLineasCsvAsync(conc.ConciliacionBancariaId, new ImportarExtractoCsvDto
        {
            ContenidoCsv = "Fecha;Referencia;Descripcion;Cargo;Abono\n2026-11-02;DEP-INT-01;Abono en banco;;300.00",
            TieneEncabezado = true
        }, UsuarioContador, CancellationToken.None);

        var auto = await fx.ConciliacionService.EmparejarAutomaticoAsync(
            conc.ConciliacionBancariaId, new EmparejarAutomaticoDto { ToleranciaDias = 3 }, UsuarioContador, CancellationToken.None);
        Assert.Equal(1, auto.LineasEmparejadas);
        Assert.Equal(0, auto.LineasPendientesRestantes);

        var concCerrada = await fx.ConciliacionService.CerrarAsync(
            conc.ConciliacionBancariaId,
            new CerrarConciliacionBancariaDto { RowVersion = auto.Conciliacion.RowVersion, Observacion = "Cerrada OK" },
            UsuarioContador,
            CancellationToken.None);
        Assert.Equal("Cerrada", concCerrada.Estado);

        // Movimiento bancario posterior al cierre NO altera SaldoSegunLibros congelado de conciliación Cerrada
        await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 11, 10), cargo: 0m, abono: 50.00m, referencia: "DEP-POST", descripcion: "Movimiento posterior");
        var pendientesCongeladas = await fx.ConciliacionService.ObtenerPartidasPendientesAsync(conc.ConciliacionBancariaId, CancellationToken.None);
        Assert.Equal(300.00m, pendientesCongeladas.SaldoSegunLibros);

        // 2. Asiento manual: creación, edición con RowVersion, contabilización e idempotencia (Fase 4B)
        var man = await fx.ManualService.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 5),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Provisión servicios noviembre",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 120.00m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 120.00m }
            ]
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal("Propuesto", man.Estado);

        var manEditado = await fx.ManualService.EditarManualAsync(man.AsientoContableId, new EditarAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 6),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Provisión servicios ajustada",
            RowVersion = man.RowVersion,
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 150.00m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 150.00m }
            ]
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(150.00m, manEditado.TotalDebe);

        var contMan = await fx.DaAsiento.ContabilizarAsync(
            man.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = manEditado.RowVersion }, CancellationToken.None);
        Assert.Equal("CONTABILIZADO", contMan.TipoResultado);

        var contManRep = await fx.DaAsiento.ContabilizarAsync(
            man.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = contMan.RowVersion }, CancellationToken.None);
        Assert.Equal("EXISTENTE", contManRep.TipoResultado);

        // 3. Segundo asiento + reversión espejo e idempotencia (Fase 4B)
        var man2 = await fx.ManualService.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 8),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Gasto duplicado a reversar",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 80.00m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 80.00m }
            ]
        }, UsuarioContador, CancellationToken.None);
        var contMan2 = await fx.DaAsiento.ContabilizarAsync(
            man2.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = man2.RowVersion }, CancellationToken.None);

        var reqRev = new ReversarAsientoContableDto
        {
            FechaReversion = new DateOnly(2026, 11, 9),
            PeriodoReversionId = fx.PeriodoNovId,
            Motivo = "Error de duplicidad en gasto",
            RowVersion = contMan2.RowVersion
        };
        var rev = await fx.ManualService.ReversarAsync(man2.AsientoContableId, reqRev, UsuarioContador, CancellationToken.None);
        Assert.Equal("CREADO", rev.TipoResultado);

        var revRep = await fx.ManualService.ReversarAsync(man2.AsientoContableId, reqRev, UsuarioContador, CancellationToken.None);
        Assert.Equal("EXISTENTE", revRep.TipoResultado);
        Assert.Equal(rev.AsientoReversion.AsientoContableId, revRep.AsientoReversion.AsientoContableId);

        // 4. Aporte de capital (5000) e ingresos operativos (600)
        var cap = await fx.ManualService.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 1),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Aporte de capital social",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 5000.00m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id501, Debe = 0m, Haber = 5000.00m }
            ]
        }, UsuarioContador, CancellationToken.None);
        await fx.DaAsiento.ContabilizarAsync(cap.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = cap.RowVersion }, CancellationToken.None);

        var vta = await fx.ManualService.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 15),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Ingreso por ventas contado",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 600.00m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id7011, Debe = 0m, Haber = 600.00m }
            ]
        }, UsuarioContador, CancellationToken.None);
        await fx.DaAsiento.ContabilizarAsync(vta.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = vta.RowVersion }, CancellationToken.None);

        // Validar coherencia ESF vs ER antes del asiento de cierre anual
        var erPre = await fx.EstadosService.ConsultarEstadoResultadosAsync(new EstadoResultadosFiltroDto { Ejercicio = 2026, Periodo = "2026-11" });
        var esfPre = await fx.EstadosService.ConsultarEstadoSituacionFinancieraAsync(new EstadoSituacionFinancieraFiltroDto { FechaCorte = new DateOnly(2026, 11, 30) });
        Assert.Equal(600.00m, erPre.IngresosOperacionales);
        Assert.Equal(150.00m, erPre.GastosAdministrativos);
        Assert.Equal(450.00m, erPre.ResultadoNeto);
        Assert.True(esfPre.Cuadra);
        Assert.Equal(erPre.ResultadoNeto, esfPre.ResultadoEjercicio);

        // 5. Prevalidación, cierre, reapertura y nuevo cierre del período 2026-11 (Fase 4C)
        var preval = await fx.CierreService.PrevalidarCierreAsync(fx.PeriodoNovId, CancellationToken.None);
        Assert.True(preval.PuedeCerrar);
        Assert.Empty(preval.Bloqueos);

        var novActual = await fx.Db.PeriodoContable.AsNoTracking().SingleAsync(p => p.PeriodoContableId == fx.PeriodoNovId);
        var cierre1 = await fx.CierreService.CerrarPeriodoAsync(fx.PeriodoNovId, new CerrarPeriodoContableDto
        {
            RowVersion = Convert.ToBase64String(novActual.RowVersion),
            FechaCierre = new DateOnly(2026, 11, 30)
        }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("CERRADO", cierre1.TipoResultado);

        var reapertura = await fx.CierreService.ReabrirPeriodoAsync(fx.PeriodoNovId, new ReabrirPeriodoContableDto
        {
            Motivo = "Reapertura de verificación integral Fase 4E",
            RowVersion = cierre1.Periodo.RowVersion
        }, UsuarioGerencia, CancellationToken.None);
        Assert.Equal("REABIERTO", reapertura.TipoResultado);

        var cierre2 = await fx.CierreService.CerrarPeriodoAsync(fx.PeriodoNovId, new CerrarPeriodoContableDto
        {
            RowVersion = reapertura.Periodo.RowVersion,
            FechaCierre = new DateOnly(2026, 11, 30)
        }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("CERRADO", cierre2.TipoResultado);
        Assert.Equal(3, await fx.Db.PeriodoContableHistorial.CountAsync());

        // 6. Asiento de cierre anual (Fase 4C): idempotencia con resumen exacto y contabilización exclusiva CONTADOR_GENERAL
        var cierreAnual = await fx.CierreService.GenerarAsientoCierreEjercicioAsync(2026, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("CREADO", cierreAnual.TipoResultado);
        Assert.Equal(600.00m, cierreAnual.TotalIngresos);
        Assert.Equal(150.00m, cierreAnual.TotalGastos);
        Assert.Equal(450.00m, cierreAnual.ResultadoEjercicio);

        var cierreAnualRep = await fx.CierreService.GenerarAsientoCierreEjercicioAsync(2026, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("EXISTENTE", cierreAnualRep.TipoResultado);
        Assert.Equal(600.00m, cierreAnualRep.TotalIngresos);
        Assert.Equal(150.00m, cierreAnualRep.TotalGastos);
        Assert.Equal(450.00m, cierreAnualRep.ResultadoEjercicio);

        // Un usuario que no sea CONTADOR_GENERAL no puede contabilizar CIERRE_EJERCICIO
        var exNoContGral = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.DaAsiento.ContabilizarAsync(
                cierreAnual.Asiento.AsientoContableId,
                UsuarioContador,
                new ContabilizarAsientoDto { RowVersion = cierreAnual.Asiento.RowVersion },
                esContadorGeneral: false,
                CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exNoContGral.Tipo);

        // CONTADOR_GENERAL sí puede contabilizarlo aunque todos los períodos del ejercicio estén Cerrado
        var contCierre = await fx.DaAsiento.ContabilizarAsync(
            cierreAnual.Asiento.AsientoContableId,
            UsuarioContadorGeneral,
            new ContabilizarAsientoDto { RowVersion = cierreAnual.Asiento.RowVersion },
            esContadorGeneral: true,
            CancellationToken.None);
        Assert.Equal("CONTABILIZADO", contCierre.TipoResultado);

        // 7. Verificación matemática integral: Diario, Mayor, Balance, ESF, ER y Flujo de Efectivo (Fase 4D)
        var diario = await fx.DaLibros.ConsultarLibroDiarioAsync(new LibroDiarioFiltroDto { Ejercicio = 2026, TamanoPagina = 200 });
        Assert.Equal(diario.TotalDebeConsulta, diario.TotalHaberConsulta);

        var mayor = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto { Ejercicio = 2026 });
        Assert.Equal(mayor.Resumen.TotalMovimientoDebe, mayor.Resumen.TotalMovimientoHaber);

        var balance = await fx.DaLibros.ConsultarBalanceComprobacionAsync(new BalanceComprobacionFiltroDto { Ejercicio = 2026 });
        Assert.True(balance.CuadraMovimientos);
        Assert.True(balance.CuadraSaldos);
        Assert.Equal(balance.TotalSaldoFinalDebe, balance.TotalSaldoFinalHaber);

        var esfPost = await fx.EstadosService.ConsultarEstadoSituacionFinancieraAsync(new EstadoSituacionFinancieraFiltroDto { Ejercicio = 2026 });
        Assert.True(esfPost.Cuadra);
        Assert.Equal(0m, esfPost.Diferencia);
        Assert.Equal(0m, esfPost.ResultadoEjercicio);
        Assert.Equal(5450.00m, esfPost.Patrimonio.Subtotal); // 501 (5000) + 591 (450)
        Assert.Equal(5450.00m, esfPost.TotalActivo);

        var erPost = await fx.EstadosService.ConsultarEstadoResultadosAsync(new EstadoResultadosFiltroDto { Ejercicio = 2026 });
        Assert.Equal(450.00m, erPost.ResultadoNeto);

        var fe = await fx.EstadosService.ConsultarFlujoEfectivoAsync(new FlujoEfectivoFiltroDto { Ejercicio = 2026 });
        Assert.Equal(0m, fe.SaldoInicial);
        Assert.Equal(5680.00m, fe.TotalEntradas);
        Assert.Equal(230.00m, fe.TotalSalidas);
        Assert.Equal(5450.00m, fe.SaldoFinal);
        Assert.Equal(5450.00m, fe.SaldoFinalLibroMayor);
        Assert.Equal(0m, fe.DiferenciaConciliacion);
        Assert.True(fe.Conciliado);

        // Exportación CSV de Flujo de Efectivo tiene exactamente 9 columnas en encabezado, detalle y totales
        var csvBytes = await fx.EstadosService.ExportarFlujoEfectivoCsvAsync(new FlujoEfectivoFiltroDto { Ejercicio = 2026 }, "auditor");
        var csvLineas = Encoding.UTF8.GetString(csvBytes, 3, csvBytes.Length - 3)
            .Replace("\r\n", "\n")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var idxTabla = Array.FindIndex(csvLineas, l => l.StartsWith("Actividad;Fecha;NumeroAsiento;", StringComparison.Ordinal));
        Assert.True(idxTabla >= 0);
        for (int i = idxTabla; i < csvLineas.Length; i++)
        {
            Assert.Equal(9, csvLineas[i].Split(';').Length);
        }
    }

    [Fact]
    public async Task SeguridadFase4_MatrizRoles_401_403_AccesoPruebas_Y_BloqueoPatchPeriodo()
    {
        var anonimo = new ClaimsPrincipal(new ClaimsIdentity());
        var contador = UsuarioConRol("CONTADOR");
        var contGral = UsuarioConRol(RolesErp.ContadorGeneral);
        var ejecutor = UsuarioConRol("EJECUTOR_TESORERIA");
        var auditor = UsuarioConRol(RolesErp.Auditor);
        var gerencia = UsuarioConRol(RolesErp.Gerencia);
        var admin = UsuarioConRol(RolesErp.Administrador);
        var pruebas = UsuarioConRol(RolesErp.AccesoGeneralPruebas);

        // 401 para usuario anónimo en cada controlador Fase 4
        Assert.Equal(401, await AuthorizeActionAsync(typeof(ConciliacionesBancariasController), nameof(ConciliacionesBancariasController.Listar), anonimo));
        Assert.Equal(401, await AuthorizeActionAsync(typeof(AsientoContableBackController), nameof(AsientoContableBackController.CrearManual), anonimo));
        Assert.Equal(401, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Cerrar), anonimo));
        Assert.Equal(401, await AuthorizeActionAsync(typeof(EstadosFinancierosController), nameof(EstadosFinancierosController.EstadoSituacionFinanciera), anonimo));

        // ADMIN_ERP sin acceso funcional en ninguna ruta Fase 4 (403 en middleware + Authorize)
        Assert.Equal(403, await AuthorizeActionAsync(typeof(ConciliacionesBancariasController), nameof(ConciliacionesBancariasController.Listar), admin));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(AsientoContableBackController), nameof(AsientoContableBackController.Listar), admin));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Listar), admin));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(EstadosFinancierosController), nameof(EstadosFinancierosController.EstadoResultados), admin));

        // AUDITOR solo lectura y exportación (403 en escrituras)
        Assert.Equal(200, await AuthorizeActionAsync(typeof(ConciliacionesBancariasController), nameof(ConciliacionesBancariasController.Listar), auditor));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(ConciliacionesBancariasController), nameof(ConciliacionesBancariasController.Crear), auditor));
        Assert.Equal(200, await AuthorizeActionAsync(typeof(EstadosFinancierosController), nameof(EstadosFinancierosController.ExportarFlujoEfectivo), auditor));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Reabrir), auditor));

        // GERENCIA: lectura, exportación y reapertura autorizada; bloqueado en cierre, cierre anual y edición
        Assert.Equal(200, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Reabrir), gerencia));
        Assert.Equal(200, await AuthorizeActionAsync(typeof(EstadosFinancierosController), nameof(EstadosFinancierosController.ExportarEstadoSituacionFinanciera), gerencia));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Cerrar), gerencia));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.GenerarAsientoCierreEjercicio), gerencia));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(AsientoContableBackController), nameof(AsientoContableBackController.Reversar), gerencia));

        // EJECUTOR_TESORERIA: permitido en conciliación bancaria; bloqueado en asientos manuales, cierre y EEFF oficiales
        Assert.Equal(200, await AuthorizeActionAsync(typeof(ConciliacionesBancariasController), nameof(ConciliacionesBancariasController.Cerrar), ejecutor));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(AsientoContableBackController), nameof(AsientoContableBackController.CrearManual), ejecutor));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.PrevalidarCierre), ejecutor));
        Assert.Equal(403, await AuthorizeActionAsync(typeof(EstadosFinancierosController), nameof(EstadosFinancierosController.EstadoSituacionFinanciera), ejecutor));

        // Fix 1.3: CONTADOR bloqueado en PATCH /api/periodos-contables/{id}/estado; solo CONTADOR_GENERAL permitido
        Assert.Equal(403, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.CambiarEstado), contador));
        Assert.Equal(200, await AuthorizeActionAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.CambiarEstado), contGral));
        Assert.False(AccesoModulosApi.Permitido("/api/periodos-contables/1/estado", "PATCH", contador));
        Assert.True(AccesoModulosApi.Permitido("/api/periodos-contables/1/estado", "PATCH", contGral));

        // ACCESO_GENERAL_PRUEBAS únicamente en Development / Testing
        Assert.False(AccesoModulosApi.Permitido("/api/conciliaciones-bancarias/1/cerrar", "POST", pruebas, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido("/api/asientos-contables/manual", "POST", pruebas, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido("/api/periodos-contables/1/cerrar", "POST", pruebas, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido("/api/contabilidad/estado-situacion-financiera", "GET", pruebas, entornoPruebas: false));

        Assert.True(AccesoModulosApi.Permitido("/api/conciliaciones-bancarias/1/cerrar", "POST", pruebas, entornoPruebas: true));
        Assert.True(AccesoModulosApi.Permitido("/api/asientos-contables/manual", "POST", pruebas, entornoPruebas: true));
        Assert.True(AccesoModulosApi.Permitido("/api/periodos-contables/1/cerrar", "POST", pruebas, entornoPruebas: true));
        Assert.True(AccesoModulosApi.Permitido("/api/contabilidad/estado-situacion-financiera", "GET", pruebas, entornoPruebas: true));
    }

    [Fact]
    public async Task ControllersFase4_Respuestas400_404_409_422_Y_SinCamposAuditoriaEnRequests()
    {
        await using var fx = await Fase4EFixture.CrearSqliteAsync();

        var conciliacionesCtrl = new ConciliacionesBancariasController(fx.ConciliacionService, NullLogger<ConciliacionesBancariasController>.Instance)
        {
            ControllerContext = ContextoUsuario(UsuarioContador, "CONTADOR")
        };
        var asientosCtrl = new AsientoContableBackController(fx.DaAsiento, NullLogger<AsientoContableBackController>.Instance)
        {
            ControllerContext = ContextoUsuario(UsuarioContador, "CONTADOR")
        };
        var periodosCtrl = new PeriodoContableController(new DAPeriodoContable(fx.Db), NullLogger<PeriodoContableController>.Instance)
        {
            ControllerContext = ContextoUsuario(UsuarioContadorGeneral, RolesErp.ContadorGeneral)
        };
        var eeffCtrl = new EstadosFinancierosController(fx.EstadosService, NullLogger<EstadosFinancierosController>.Instance)
        {
            ControllerContext = ContextoUsuario(UsuarioContador, "CONTADOR")
        };

        // 404 NotFound
        Assert.IsType<NotFoundObjectResult>(await conciliacionesCtrl.ObtenerPorId(99999, CancellationToken.None));
        Assert.IsType<NotFoundObjectResult>(await asientosCtrl.ObtenerPorId(99999, CancellationToken.None));
        Assert.IsType<NotFoundObjectResult>(await periodosCtrl.PrevalidarCierre(99999, fx.CierreService, CancellationToken.None));

        // 400 BadRequest (ejercicio contradictorio con período en EEFF)
        var resErInvalido = await eeffCtrl.EstadoResultados(new EstadoResultadosFiltroDto
        {
            Ejercicio = 2025,
            Periodo = "2026-11"
        }, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(resErInvalido);

        // 422 UnprocessableEntity (cuenta bancaria inexistente al crear conciliación / asiento en período cerrado)
        var res422Conc = await conciliacionesCtrl.Crear(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = 9999,
            Anio = 2026,
            Mes = 11
        }, CancellationToken.None);
        Assert.IsType<UnprocessableEntityObjectResult>(res422Conc);

        var res422Asiento = await asientosCtrl.CrearManual(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 12, 10), // período diciembre está Cerrado
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Intento en cerrado",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 10m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 10m }
            ]
        }, fx.ManualService, CancellationToken.None);
        Assert.IsType<UnprocessableEntityObjectResult>(res422Asiento);

        // 409 Conflict (RowVersion obsoleto al cerrar período)
        var res409Periodo = await periodosCtrl.Cerrar(fx.PeriodoNovId, new CerrarPeriodoContableDto
        {
            RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        }, fx.CierreService, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(res409Periodo);

        // Verificar que ningún DTO de solicitud Fase 4 expone campos de auditoría, actor o estados internos
        var requestTypes = new[]
        {
            typeof(CrearConciliacionBancariaDto),
            typeof(RegistrarLineasExtractoDto),
            typeof(ImportarExtractoCsvDto),
            typeof(EmparejarAutomaticoDto),
            typeof(EmparejarManualLineaDto),
            typeof(CerrarConciliacionBancariaDto),
            typeof(CrearAsientoManualDto),
            typeof(EditarAsientoManualDto),
            typeof(ReversarAsientoContableDto),
            typeof(ContabilizarAsientoDto),
            typeof(CerrarPeriodoContableDto),
            typeof(ReabrirPeriodoContableDto),
            typeof(EstadoSituacionFinancieraFiltroDto),
            typeof(EstadoResultadosFiltroDto),
            typeof(FlujoEfectivoFiltroDto)
        };
        var camposProhibidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UsuarioId", "CreadoPorUsuarioId", "ModificadoPorUsuarioId", "CerradoPorUsuarioId",
            "ReabiertoPorUsuarioId", "FechaCreacion", "FechaModificacion", "Habilitado",
            "Estado", "AsientoContableId", "NumeroAsiento"
        };
        foreach (var rt in requestTypes)
        {
            var intersecciones = rt.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Select(p => p.Name)
                .Intersect(camposProhibidos, StringComparer.OrdinalIgnoreCase)
                .ToList();
            Assert.Empty(intersecciones);
        }
    }

    [Fact]
    public async Task AlcanceTerritorialFase4B_BloqueaEdicionYReversionDeAsientoCorporativoSinSucursal()
    {
        await using var fxGlobal = await Fase4EFixture.CrearInMemoryAsync(permitidas: null);

        // Se crea y contabiliza un asiento corporativo (SucursalId = null) por usuario con alcance global
        var corp = await fxGlobal.ManualService.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 10),
            MonedaCodigo = "PEN",
            SucursalId = null,
            Glosa = "Asiento corporativo sin sucursal",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fxGlobal.Id501, Debe = 100m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fxGlobal.Id1041, Debe = 0m, Haber = 100m }
            ]
        }, UsuarioContadorGeneral, CancellationToken.None);

        var scopeRestringido = new Fase4EStubScope(permitidas: [fxGlobal.Sucursal1Id]);
        var daRestringido = new DAAsientoContable(fxGlobal.Db, NullLogger<DAAsientoContable>.Instance, scopeRestringido);
        var servicioRestringido = new AsientoManualReversionService(fxGlobal.Db, scopeRestringido, daRestringido, NullLogger<AsientoManualReversionService>.Instance);

        var exEdit = await Assert.ThrowsAsync<AsientoContableException>(() =>
            servicioRestringido.EditarManualAsync(corp.AsientoContableId, new EditarAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fxGlobal.Sucursal1Id,
                Glosa = "Intento de apropiación",
                RowVersion = corp.RowVersion,
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fxGlobal.Id501, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fxGlobal.Id1041, Debe = 0m, Haber = 100m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exEdit.Tipo);

        var cont = await fxGlobal.DaAsiento.ContabilizarAsync(
            corp.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = corp.RowVersion }, CancellationToken.None);

        var exRev = await Assert.ThrowsAsync<AsientoContableException>(() =>
            servicioRestringido.ReversarAsync(corp.AsientoContableId, new ReversarAsientoContableDto
            {
                FechaReversion = new DateOnly(2026, 11, 12),
                PeriodoReversionId = fxGlobal.PeriodoNovId,
                Motivo = "Intento de reversión sin alcance global",
                RowVersion = cont.RowVersion
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exRev.Tipo);
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 890) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Name, rol),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));

    private static ControllerContext ContextoUsuario(int id, params string[] roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, id.ToString()),
            new(ClaimTypes.Name, $"user-{id}")
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
        };
    }

    private static async Task<int> AuthorizeActionAsync(Type controllerType, string action, ClaimsPrincipal user)
    {
        var method = controllerType.GetMethod(action, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException($"No se encontró {controllerType.Name}.{action}");
        var auth = method.GetCustomAttribute<AuthorizeAttribute>()
            ?? controllerType.GetCustomAttribute<AuthorizeAttribute>()
            ?? throw new InvalidOperationException($"{controllerType.Name}.{action} no declara [Authorize]");
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(auth), action);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, Fase4ETestAuthHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class Fase4ETestAuthHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}

file sealed class Fase4EFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection? SqliteConnection { get; }
    public ConciliacionBancariaService ConciliacionService { get; }
    public DAAsientoContable DaAsiento { get; }
    public AsientoManualReversionService ManualService { get; }
    public CierrePeriodoContableService CierreService { get; }
    public DALibrosContables DaLibros { get; }
    public EstadosFinancierosService EstadosService { get; }

    public int Sucursal1Id => 1;
    public int CentroCostoId => 1;
    public int Cuenta1Id => 1;
    public int PeriodoNovId => 1;
    public int PeriodoDicId => 2;

    public int Id1041 => 1;
    public int Id501 => 2;
    public int Id591 => 3;
    public int Id636 => 4;
    public int Id7011 => 5;
    public int Id891 => 6;
    private int _movSeq;

    private Fase4EFixture(ApplicationDbContext db, SqliteConnection? conn, HashSet<int>? permitidas)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase4EStubScope(permitidas);
        ConciliacionService = new ConciliacionBancariaService(db, scope);
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        ManualService = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
        CierreService = new CierrePeriodoContableService(db, DaAsiento, NullLogger<CierrePeriodoContableService>.Instance);
        DaLibros = new DALibrosContables(db, scope);
        EstadosService = new EstadosFinancierosService(db, scope, DaLibros);
    }

    public static async Task<Fase4EFixture> CrearInMemoryAsync(HashSet<int>? permitidas = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase4E_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new Fase4EFixture(new ApplicationDbContext(opts), null, permitidas);
        await fx.SembrarAsync();
        return fx;
    }

    public static async Task<Fase4EFixture> CrearSqliteAsync(HashSet<int>? permitidas = null)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase4EDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

        var fx = new Fase4EFixture(db, conn, permitidas);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 801, Nombre = "Contador", Apellidos = "Uno", Correo = "c1@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 802, Nombre = "Contador", Apellidos = "General", Correo = "cg@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 803, Nombre = "Gerencia", Apellidos = "ERP", Correo = "ger@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.Add(new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal Principal", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CentroCosto.Add(new CentroCosto { CentroCostoId = CentroCostoId, Codigo = "CC-01", Nombre = "Administración" });

        Db.PeriodoContable.AddRange(
            new PeriodoContable { PeriodoContableId = PeriodoNovId, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoDicId, Anio = 2026, Mes = 12, Estado = EstadoPeriodoContable.Cerrado, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(Id1041, "1041", "Cuenta Corriente PEN", "DEUDORA", "ACTIVO"),
            Cta(Id501, "501", "Capital social", "ACREEDORA", "PATRIMONIO"),
            Cta(Id591, "591", "Utilidades no distribuidas", "ACREEDORA", "PATRIMONIO"),
            Cta(Id636, "636", "Servicios básicos", "DEUDORA", "GASTO", reqCc: true),
            Cta(Id7011, "7011", "Ventas locales", "ACREEDORA", "INGRESO"),
            Cta(Id891, "891", "Utilidad", "ACREEDORA", "SALDO_INTERMEDIARIO"));

        Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 1, Codigo = "BCP", Nombre = "BCP", CodigoSbs = "0002", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        Db.CuentaBancaria.Add(new CuentaBancaria
        {
            CuentaBancariaId = Cuenta1Id,
            EntidadBancariaId = 1,
            MonedaCodigo = "PEN",
            NumeroCuenta = "191-99887766-0-44",
            Titular = "MASS S.A.",
            TipoCuentaCodigo = "CORRIENTE",
            LimiteOperacion = 50000m,
            PermitePagos = true,
            CuentaContableId = Id1041,
            FechaCreacion = ahora,
            Habilitado = true,
            RowVersion = rv
        });

        await Db.SaveChangesAsync();
    }

    private static CuentaContable Cta(int id, string codigo, string nombre, string nat, string tipo, bool reqCc = false) => new()
    {
        CuentaContableId = id,
        Codigo = codigo,
        Nombre = nombre,
        NaturalezaCodigo = nat,
        TipoCuenta = tipo,
        Nivel = (byte)codigo.Length,
        PermiteMovimiento = true,
        RequiereCentroCosto = reqCc,
        Estado = "ACTIVA",
        Habilitado = true,
        FechaCreacion = DateTime.UtcNow,
        RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
    };

    public async Task<MovimientoBancario> AgregarMovimientoBancarioAsync(
        int cuentaBancariaId, DateOnly fecha, decimal cargo, decimal abono, string referencia, string descripcion)
    {
        var seq = ++_movSeq;
        var mov = new MovimientoBancario
        {
            Codigo = $"MOVB-E4-{seq:D6}",
            CuentaBancariaId = cuentaBancariaId,
            SucursalId = Sucursal1Id,
            FechaOperacion = fecha,
            FechaValor = fecha,
            TipoMovimiento = abono > 0 ? TipoMovimientoBancario.Abono : TipoMovimientoBancario.Cargo,
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            Importe = cargo > 0 ? cargo : abono,
            Cargo = cargo,
            Abono = abono,
            Referencia = referencia,
            Descripcion = descripcion,
            DocumentoOrigenTipo = "OPERACION_INTEGRAL",
            DocumentoOrigenId = seq,
            Estado = EstadoMovimientoBancario.Confirmado,
            Conciliado = false,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = 801,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };
        Db.MovimientoBancario.Add(mov);
        await Db.SaveChangesAsync();
        return mov;
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        if (SqliteConnection is not null)
            await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase4EStubScope(HashSet<int>? permitidas) : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        var global = permitidas is null;
        IReadOnlySet<int> set = permitidas ?? new HashSet<int> { 1 };
        return Task.FromResult(new AlcanceTerritorialUsuario(802, global, global, global, global, set.First(), [], set, set));
    }

    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);
    public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(permitidas is null || permitidas.Contains(sucursalId));
    public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(permitidas is null || permitidas.Contains(sucursalId));
    public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (permitidas is not null && !permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }
    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (permitidas is not null && !permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }
    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}

file sealed class SqliteFase4EDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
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
