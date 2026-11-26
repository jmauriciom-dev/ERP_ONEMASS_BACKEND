using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.Common;
using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase4CCierrePeriodosYEjercicioTests
{
    private const int UsuarioContadorGral = 701;
    private const int UsuarioGerencia = 702;

    [Fact]
    public async Task Prevalidacion_SinBloqueos_Y_ConBloqueosPorAsientoCajaConciliacionYBalanceDescuadrado()
    {
        // 1. Prevalidación sin bloqueos
        await using (var fx = await Fase4CFixture.CrearSqliteAsync())
        {
            await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
            await fx.SembrarAsientoContabilizadoAsync(new DateOnly(2026, 11, 10), fx.Id636, fx.CentroCostoId, fx.Id1041, 100m);

            var preval = await fx.CierreService.PrevalidarCierreAsync(1, CancellationToken.None);
            Assert.True(preval.PuedeCerrar);
            Assert.Empty(preval.Bloqueos);
            Assert.True(preval.CuadraMovimientos);
            Assert.True(preval.CuadraSaldos);
            Assert.Equal(100m, preval.BalanceComprobacion.TotalMovimientoDebe);
            Assert.Equal(100m, preval.BalanceComprobacion.TotalMovimientoHaber);
        }

        // 2. Bloqueo por asiento Propuesto pendiente
        await using (var fx = await Fase4CFixture.CrearInMemoryAsync())
        {
            await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
            fx.Db.AsientoContable.Add(new AsientoContable
            {
                NumeroAsiento = "MAN-2026-PEND",
                FechaContable = new DateOnly(2026, 11, 12),
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                MonedaCodigo = "PEN",
                TipoCambio = 1m,
                PeriodoContableId = 1,
                Glosa = "Pendiente",
                TotalDebe = 50m,
                TotalHaber = 50m,
                Estado = EstadoAsientoContable.Propuesto,
                Habilitado = true,
                RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
            });
            await fx.Db.SaveChangesAsync();

            var preval = await fx.CierreService.PrevalidarCierreAsync(1, CancellationToken.None);
            Assert.False(preval.PuedeCerrar);
            Assert.Equal(1, preval.AsientosPropuestosPendientes);
            Assert.Contains(preval.Bloqueos, b => b.Codigo == "ASIENTOS_PROPUESTOS_PENDIENTES");
        }

        // 3. Bloqueo por sesión de caja abierta
        await using (var fx = await Fase4CFixture.CrearInMemoryAsync())
        {
            await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
            await fx.SembrarCajaSesionAbiertaAsync(new DateTime(2026, 11, 15, 9, 0, 0, DateTimeKind.Utc));

            var preval = await fx.CierreService.PrevalidarCierreAsync(1, CancellationToken.None);
            Assert.False(preval.PuedeCerrar);
            Assert.Equal(1, preval.SesionesCajaAbiertas);
            Assert.Contains(preval.Bloqueos, b => b.Codigo == "SESIONES_CAJA_ABIERTAS");
        }

        // 4. Bloqueo por conciliación bancaria no cerrada
        await using (var fx = await Fase4CFixture.CrearInMemoryAsync())
        {
            await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
            fx.Db.ConciliacionBancaria.Add(new ConciliacionBancaria
            {
                Codigo = "CONC-202611-000001",
                CuentaBancariaId = fx.CuentaBancariaId,
                Anio = 2026,
                Mes = 11,
                SaldoInicialBanco = 0m,
                SaldoFinalExtracto = 0m,
                Estado = EstadoConciliacionBancaria.EnProceso,
                Habilitado = true,
                RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
            });
            await fx.Db.SaveChangesAsync();

            var preval = await fx.CierreService.PrevalidarCierreAsync(1, CancellationToken.None);
            Assert.False(preval.PuedeCerrar);
            Assert.Equal(1, preval.ConciliacionesBancariasNoCerradas);
            Assert.Contains(preval.Bloqueos, b => b.Codigo == "CONCILIACIONES_BANCARIAS_PENDIENTES");
        }

        // 5. Bloqueo por balance descuadrado
        await using (var fx = await Fase4CFixture.CrearInMemoryAsync())
        {
            await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
            var descuadrado = new AsientoContable
            {
                NumeroAsiento = "ASI-DESC-1",
                FechaContable = new DateOnly(2026, 11, 18),
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                MonedaCodigo = "PEN",
                TipoCambio = 1m,
                PeriodoContableId = 1,
                Glosa = "Descuadrado simulado",
                TotalDebe = 100m,
                TotalHaber = 80m,
                Estado = EstadoAsientoContable.Contabilizado,
                Habilitado = true,
                RowVersion = [1, 0, 0, 0, 0, 0, 0, 1],
                Detalles =
                [
                    new AsientoContableDetalle { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 100m, Haber = 0m },
                    new AsientoContableDetalle { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 80m }
                ]
            };
            fx.Db.AsientoContable.Add(descuadrado);
            await fx.Db.SaveChangesAsync();

            var preval = await fx.CierreService.PrevalidarCierreAsync(1, CancellationToken.None);
            Assert.False(preval.PuedeCerrar);
            Assert.False(preval.CuadraMovimientos);
            Assert.False(preval.CuadraSaldos);
            Assert.Contains(preval.Bloqueos, b => b.Codigo == "BALANCE_DESCUADRADO");
        }
    }

    [Fact]
    public async Task CierreMensual_Correcto_RowVersionObsoleto_Idempotencia_Y_BloqueoOperacionesEnCerrado()
    {
        await using var fx = await Fase4CFixture.CrearInMemoryAsync();
        var periodo = await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
        await fx.SembrarAsientoContabilizadoAsync(new DateOnly(2026, 11, 10), fx.Id636, fx.CentroCostoId, fx.Id1041, 200m);
        var rvInicial = Convert.ToBase64String(periodo.RowVersion);

        // Fecha fuera de período rechazada
        var exFecha = await Assert.ThrowsAsync<ContabilidadMantenimientoException>(() =>
            fx.CierreService.CerrarPeriodoAsync(1, new CerrarPeriodoContableDto
            {
                RowVersion = rvInicial,
                FechaCierre = new DateOnly(2026, 12, 1)
            }, UsuarioContadorGral, CancellationToken.None));
        Assert.Equal(TipoErrorContabilidadMantenimiento.DatosInvalidos, exFecha.Tipo);

        // RowVersion obsoleto -> Conflicto 409
        var exRv = await Assert.ThrowsAsync<ContabilidadMantenimientoException>(() =>
            fx.CierreService.CerrarPeriodoAsync(1, new CerrarPeriodoContableDto
            {
                RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
            }, UsuarioContadorGral, CancellationToken.None));
        Assert.Equal(TipoErrorContabilidadMantenimiento.Conflicto, exRv.Tipo);

        // Cierre correcto
        var cerrado = await fx.CierreService.CerrarPeriodoAsync(1, new CerrarPeriodoContableDto
        {
            RowVersion = rvInicial,
            FechaCierre = new DateOnly(2026, 11, 30)
        }, UsuarioContadorGral, CancellationToken.None);

        Assert.Equal("CERRADO", cerrado.TipoResultado);
        Assert.Equal("Cerrado", cerrado.Periodo.Estado);
        Assert.NotNull(cerrado.Periodo.FechaCierre);
        Assert.NotNull(cerrado.UltimoEvento);
        Assert.Equal("CIERRE", cerrado.UltimoEvento!.Accion);
        Assert.Equal(UsuarioContadorGral, cerrado.UltimoEvento.UsuarioId);

        var entity = await fx.Db.PeriodoContable.AsNoTracking().SingleAsync(p => p.PeriodoContableId == 1);
        Assert.Equal(UsuarioContadorGral, entity.CerradoPorUsuarioId);
        Assert.NotEqual(rvInicial, cerrado.Periodo.RowVersion);

        // Idempotencia del cierre con RowVersion vigente del período cerrado
        var repetido = await fx.CierreService.CerrarPeriodoAsync(1, new CerrarPeriodoContableDto
        {
            RowVersion = cerrado.Periodo.RowVersion
        }, UsuarioContadorGral, CancellationToken.None);

        Assert.Equal("EXISTENTE", repetido.TipoResultado);
        Assert.Equal(1, await fx.Db.PeriodoContableHistorial.CountAsync());

        // Bloqueo de operaciones contables posteriores en período cerrado
        var exManual = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.AsientoManualService.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 25),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Intento en período cerrado",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 50m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 50m }
                ]
            }, UsuarioContadorGral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exManual.Tipo);
    }

    [Fact]
    public async Task Reapertura_ConMotivoValidoAuditaYRotacionRowVersion_Y_RechazaSinMotivo()
    {
        await using var fx = await Fase4CFixture.CrearInMemoryAsync();
        var periodo = await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);

        var cerrado = await fx.CierreService.CerrarPeriodoAsync(1, new CerrarPeriodoContableDto
        {
            RowVersion = Convert.ToBase64String(periodo.RowVersion)
        }, UsuarioContadorGral, CancellationToken.None);

        // Rechazo de motivo vacío o menor a 10 caracteres
        var exCorto = await Assert.ThrowsAsync<ContabilidadMantenimientoException>(() =>
            fx.CierreService.ReabrirPeriodoAsync(1, new ReabrirPeriodoContableDto
            {
                Motivo = "Corto",
                RowVersion = cerrado.Periodo.RowVersion
            }, UsuarioGerencia, CancellationToken.None));
        Assert.Equal(TipoErrorContabilidadMantenimiento.DatosInvalidos, exCorto.Tipo);

        var dtoSinMotivo = new ReabrirPeriodoContableDto { Motivo = "", RowVersion = cerrado.Periodo.RowVersion };
        Assert.False(Validator.TryValidateObject(dtoSinMotivo, new ValidationContext(dtoSinMotivo), [], true));

        // Reapertura válida -> rota RowVersion y persiste historial
        var reabierto = await fx.CierreService.ReabrirPeriodoAsync(1, new ReabrirPeriodoContableDto
        {
            Motivo = "Reapertura autorizada por ajuste de provisión pendiente",
            RowVersion = cerrado.Periodo.RowVersion
        }, UsuarioGerencia, CancellationToken.None);

        Assert.Equal("REABIERTO", reabierto.TipoResultado);
        Assert.Equal("Abierto", reabierto.Periodo.Estado);
        Assert.NotNull(reabierto.Periodo.FechaReapertura);
        Assert.NotEqual(cerrado.Periodo.RowVersion, reabierto.Periodo.RowVersion);
        Assert.NotNull(reabierto.UltimoEvento);
        Assert.Equal("REAPERTURA", reabierto.UltimoEvento!.Accion);
        Assert.Equal("Cerrado", reabierto.UltimoEvento.EstadoAnterior);
        Assert.Equal("Abierto", reabierto.UltimoEvento.EstadoNuevo);
        Assert.Equal(UsuarioGerencia, reabierto.UltimoEvento.UsuarioId);

        var historial = await fx.Db.PeriodoContableHistorial.OrderBy(h => h.PeriodoContableHistorialId).ToListAsync();
        Assert.Equal(2, historial.Count);
        Assert.Equal("REAPERTURA", historial[1].Accion);
        Assert.Equal("Reapertura autorizada por ajuste de provisión pendiente", historial[1].Motivo);
    }

    [Fact]
    public async Task AsientoCierreAnual_CuadradoEnPropuesto_Idempotente_Y_RechazaSiHayPeriodosAbiertosOAsientosPendientes()
    {
        await using var fx = await Fase4CFixture.CrearSqliteAsync();
        var nov = await fx.SembrarPeriodoAsync(1, 2026, 11, EstadoPeriodoContable.Abierto);
        var dic = await fx.SembrarPeriodoAsync(2, 2026, 12, EstadoPeriodoContable.Cerrado);

        // Movimiento contabilizado: Venta 7011 (1000 Haber), Gasto 636 CC=1 (350 Debe) -> Utilidad = 650
        await fx.SembrarAsientoContabilizadoAsync(new DateOnly(2026, 11, 15), fx.Id1041, null, fx.Id7011, 1000.00m);
        await fx.SembrarAsientoContabilizadoAsync(new DateOnly(2026, 11, 20), fx.Id636, fx.CentroCostoId, fx.Id1041, 350.00m);

        // Rechaza porque noviembre 2026 aún está Abierto
        var exAbierto = await Assert.ThrowsAsync<ContabilidadMantenimientoException>(() =>
            fx.CierreService.GenerarAsientoCierreEjercicioAsync(2026, UsuarioContadorGral, CancellationToken.None));
        Assert.Equal(TipoErrorContabilidadMantenimiento.Conflicto, exAbierto.Tipo);

        // Agregar asiento Propuesto y cerrar noviembre directamente para probar bloqueo por asiento Propuesto pendiente
        var propuesto = new AsientoContable
        {
            NumeroAsiento = "MAN-2026-PENDIENTE",
            FechaContable = new DateOnly(2026, 12, 10),
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            PeriodoContableId = dic.PeriodoContableId,
            Glosa = "Pendiente ejercicio",
            TotalDebe = 20m,
            TotalHaber = 20m,
            Estado = EstadoAsientoContable.Propuesto,
            Habilitado = true
        };
        fx.Db.AsientoContable.Add(propuesto);
        var novDb = await fx.Db.PeriodoContable.SingleAsync(p => p.PeriodoContableId == nov.PeriodoContableId);
        novDb.Estado = EstadoPeriodoContable.Cerrado;
        await fx.Db.SaveChangesAsync();

        var exPend = await Assert.ThrowsAsync<ContabilidadMantenimientoException>(() =>
            fx.CierreService.GenerarAsientoCierreEjercicioAsync(2026, UsuarioContadorGral, CancellationToken.None));
        Assert.Equal(TipoErrorContabilidadMantenimiento.Conflicto, exPend.Tipo);

        // Contabilizar/anular el propuesto para dejar el ejercicio limpio para cierre anual
        var propDb = await fx.Db.AsientoContable.SingleAsync(a => a.AsientoContableId == propuesto.AsientoContableId);
        propDb.Estado = EstadoAsientoContable.Anulado;
        await fx.Db.SaveChangesAsync();

        // Generar asiento de cierre anual (2026) -> Propuesto, partida doble, clases 6 y 7 -> 891 -> 591
        var cierre = await fx.CierreService.GenerarAsientoCierreEjercicioAsync(2026, UsuarioContadorGral, CancellationToken.None);

        Assert.Equal("CREADO", cierre.TipoResultado);
        Assert.Equal(1000.00m, cierre.TotalIngresos);
        Assert.Equal(350.00m, cierre.TotalGastos);
        Assert.Equal(650.00m, cierre.ResultadoEjercicio);
        Assert.Equal("891", cierre.CuentaResultadoCodigo);
        Assert.Equal("591", cierre.CuentaAcumuladaCodigo);
        Assert.Equal("Propuesto", cierre.Asiento.Estado);
        Assert.Equal("CIERRE_EJERCICIO", cierre.Asiento.TipoOperacionCodigo);
        Assert.Equal(new DateOnly(2026, 12, 31), cierre.Asiento.FechaContable);
        Assert.Equal(cierre.Asiento.TotalDebe, cierre.Asiento.TotalHaber);
        Assert.Equal(1650.00m, cierre.Asiento.TotalDebe); // 1000 (7011 Debe) + 650 (891 Debe) == 350 (636 Haber) + 650 (891 Haber) + 650 (591 Haber)

        var lin7011 = cierre.Asiento.Detalles.Single(d => d.CodigoCuenta == "7011");
        var lin636 = cierre.Asiento.Detalles.Single(d => d.CodigoCuenta == "636");
        var lin591 = cierre.Asiento.Detalles.Single(d => d.CodigoCuenta == "591");
        var lins891 = cierre.Asiento.Detalles.Where(d => d.CodigoCuenta == "891").ToList();

        Assert.Equal(1000.00m, lin7011.Debe);
        Assert.Equal(350.00m, lin636.Haber);
        Assert.Equal(fx.CentroCostoId, lin636.CentroCostoId);
        Assert.Equal(650.00m, lin591.Haber);
        Assert.Equal(2, lins891.Count);
        Assert.Equal(lins891.Sum(x => x.Debe), lins891.Sum(x => x.Haber));

        // Prevención de duplicado mediante idempotencia
        var cierreDup = await fx.CierreService.GenerarAsientoCierreEjercicioAsync(2026, UsuarioContadorGral, CancellationToken.None);
        Assert.Equal("EXISTENTE", cierreDup.TipoResultado);
        Assert.Equal(cierre.Asiento.AsientoContableId, cierreDup.Asiento.AsientoContableId);
    }

    [Fact]
    public void Seguridad_RbacCierreReaperturaYCuentasContables_CoherenteEnAccesoModulosYControllers()
    {
        var contador = UsuarioConRol("CONTADOR");
        var contGral = UsuarioConRol(RolesErp.ContadorGeneral);
        var auditor = UsuarioConRol(RolesErp.Auditor);
        var gerencia = UsuarioConRol(RolesErp.Gerencia);
        var ejecutor = UsuarioConRol("EJECUTOR_TESORERIA");
        var admin = UsuarioConRol(RolesErp.Administrador);
        var pruebas = UsuarioConRol(RolesErp.AccesoGeneralPruebas);

        // Consulta y prevalidación: CONTADOR, CONTADOR_GENERAL, AUDITOR y GERENCIA
        foreach (var rol in new[] { contador, contGral, auditor, gerencia })
        {
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables"), "GET", rol));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/prevalidacion-cierre"), "GET", rol));
        }

        // Cierre mensual y ejercicio: únicamente CONTADOR_GENERAL
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/cerrar"), "POST", contGral));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/ejercicio/2026/asiento-cierre"), "POST", contGral));
        foreach (var noCierre in new[] { contador, auditor, gerencia, ejecutor, admin })
        {
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/cerrar"), "POST", noCierre));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/ejercicio/2026/asiento-cierre"), "POST", noCierre));
        }

        // Reapertura: CONTADOR_GENERAL y GERENCIA; rechazado CONTADOR, AUDITOR, EJECUTOR_TESORERIA y ADMIN_ERP
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/reabrir"), "POST", contGral));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/reabrir"), "POST", gerencia));
        foreach (var noReabrir in new[] { contador, auditor, ejecutor, admin })
        {
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/reabrir"), "POST", noReabrir));
        }

        // ADMIN_ERP bloqueado en todo /api/periodos-contables y /api/cuentas-contables; CONTADOR_GENERAL permitido en /api/cuentas-contables
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables"), "GET", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cuentas-contables"), "GET", admin));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cuentas-contables"), "GET", contGral));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cuentas-contables"), "POST", contGral));

        // ACCESO_GENERAL_PRUEBAS solo en entornoPruebas == true
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/cerrar"), "POST", pruebas, entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables/1/cerrar"), "POST", pruebas, entornoPruebas: true));

        // Verificar [Authorize] en PeriodoContableController y CuentaContableBackController
        var authPreval = typeof(PeriodoContableController).GetMethod(nameof(PeriodoContableController.PrevalidarCierre))!.GetCustomAttribute<AuthorizeAttribute>()!.Roles!;
        Assert.Contains("CONTADOR", authPreval);
        Assert.Contains(RolesErp.ContadorGeneral, authPreval);
        Assert.Contains(RolesErp.Auditor, authPreval);
        Assert.Contains(RolesErp.Gerencia, authPreval);
        Assert.DoesNotContain(RolesErp.Administrador, authPreval);

        var authCerrar = typeof(PeriodoContableController).GetMethod(nameof(PeriodoContableController.Cerrar))!.GetCustomAttribute<AuthorizeAttribute>()!.Roles!.Split(',', StringSplitOptions.TrimEntries);
        Assert.Contains(RolesErp.ContadorGeneral, authCerrar);
        Assert.DoesNotContain("CONTADOR", authCerrar);
        Assert.DoesNotContain(RolesErp.Gerencia, authCerrar);
        Assert.DoesNotContain(RolesErp.Administrador, authCerrar);

        var authReabrir = typeof(PeriodoContableController).GetMethod(nameof(PeriodoContableController.Reabrir))!.GetCustomAttribute<AuthorizeAttribute>()!.Roles!.Split(',', StringSplitOptions.TrimEntries);
        Assert.Contains(RolesErp.ContadorGeneral, authReabrir);
        Assert.Contains(RolesErp.Gerencia, authReabrir);
        Assert.DoesNotContain("CONTADOR", authReabrir);
        Assert.DoesNotContain(RolesErp.Auditor, authReabrir);
        Assert.DoesNotContain(RolesErp.Administrador, authReabrir);

        var authCtaLectura = typeof(CuentaContableBackController).GetMethod(nameof(CuentaContableBackController.Listar))!.GetCustomAttribute<AuthorizeAttribute>()!.Roles!.Split(',', StringSplitOptions.TrimEntries);
        Assert.Contains(RolesErp.ContadorGeneral, authCtaLectura);
        Assert.DoesNotContain(RolesErp.Administrador, authCtaLectura);
    }

    [Fact]
    public void MigracionFase4C_SoloAgregaPeriodoContableHistorialConFksRestrictSinCambiosDestructivos()
    {
        var migracion = new Fase4CPeriodoContableHistorial();
        var crearTablas = migracion.UpOperations.OfType<CreateTableOperation>().Select(t => t.Name).ToList();
        Assert.Equal(["PeriodoContableHistorial"], crearTablas);
        Assert.Empty(migracion.UpOperations.OfType<DropTableOperation>());
        Assert.Empty(migracion.UpOperations.OfType<DropColumnOperation>());
        Assert.Empty(migracion.UpOperations.OfType<AlterColumnOperation>());

        foreach (var fk in migracion.UpOperations.OfType<CreateTableOperation>().SelectMany(t => t.ForeignKeys))
            Assert.Equal(ReferentialAction.Restrict, fk.OnDelete);
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 780) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));
}

file sealed class Fase4CFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection? SqliteConnection { get; }
    public DAAsientoContable DaAsiento { get; }
    public AsientoManualReversionService AsientoManualService { get; }
    public CierrePeriodoContableService CierreService { get; }

    public int Sucursal1Id => 1;
    public int CentroCostoId => 1;
    public int CuentaBancariaId => 1;
    public int Id1041 => 1;
    public int Id636 => 2;
    public int Id7011 => 3;
    public int Id891 => 4;
    public int Id591 => 5;
    private int _asientoSeq;

    private Fase4CFixture(ApplicationDbContext db, SqliteConnection? conn)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase4CStubScope();
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        AsientoManualService = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
        CierreService = new CierrePeriodoContableService(db, DaAsiento, NullLogger<CierrePeriodoContableService>.Instance);
    }

    public static async Task<Fase4CFixture> CrearInMemoryAsync()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase4C_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new Fase4CFixture(new ApplicationDbContext(opts), null);
        await fx.SembrarBaseAsync();
        return fx;
    }

    public static async Task<Fase4CFixture> CrearSqliteAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase4CDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

        var fx = new Fase4CFixture(db, conn);
        await fx.SembrarBaseAsync();
        return fx;
    }

    private async Task SembrarBaseAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.Add(new Usuario
        {
            UsuarioId = 701,
            Nombre = "Contador",
            Apellidos = "General",
            Correo = "contadorgeneral@tiendasmass.pe",
            PasswordHash = "HASH",
            EstadoCodigo = "ACTIVO",
            Habilitado = true,
            FechaCreacion = ahora
        });
        Db.Usuario.Add(new Usuario
        {
            UsuarioId = 702,
            Nombre = "Gerencia",
            Apellidos = "ERP",
            Correo = "gerencia@tiendasmass.pe",
            PasswordHash = "HASH",
            EstadoCodigo = "ACTIVO",
            Habilitado = true,
            FechaCreacion = ahora
        });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.Add(new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CentroCosto.Add(new CentroCosto { CentroCostoId = CentroCostoId, Codigo = "CC-01", Nombre = "Operaciones" });
        Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 1, Codigo = "BCP", Nombre = "BCP", CodigoSbs = "0002", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        Db.CuentaContable.AddRange(
            new CuentaContable { CuentaContableId = Id1041, Codigo = "1041", Nombre = "Bancos", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id636, Codigo = "636", Nombre = "Servicios básicos", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, RequiereCentroCosto = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id7011, Codigo = "7011", Nombre = "Ventas locales", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id891, Codigo = "891", Nombre = "Utilidad", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id591, Codigo = "591", Nombre = "Utilidades no distribuidas", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CuentaBancaria.Add(new CuentaBancaria
        {
            CuentaBancariaId = CuentaBancariaId,
            EntidadBancariaId = 1,
            MonedaCodigo = "PEN",
            NumeroCuenta = "191-00000001-0-01",
            Titular = "MASS S.A.",
            TipoCuentaCodigo = "CORRIENTE",
            LimiteOperacion = 10000m,
            PermitePagos = true,
            CuentaContableId = Id1041,
            FechaCreacion = ahora,
            Habilitado = true,
            RowVersion = rv
        });

        await Db.SaveChangesAsync();
    }

    public async Task<PeriodoContable> SembrarPeriodoAsync(int id, int anio, int mes, EstadoPeriodoContable estado)
    {
        var p = new PeriodoContable
        {
            PeriodoContableId = id,
            Anio = anio,
            Mes = mes,
            Estado = estado,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = 701,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };
        Db.PeriodoContable.Add(p);
        await Db.SaveChangesAsync();
        return p;
    }

    public async Task SembrarAsientoContabilizadoAsync(DateOnly fecha, int cuentaDebe, int? ccDebe, int cuentaHaber, decimal monto)
    {
        var seq = ++_asientoSeq;
        Db.AsientoContable.Add(new AsientoContable
        {
            NumeroAsiento = $"ASI-F4C-{seq:D6}",
            FechaContable = fecha,
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            SucursalId = Sucursal1Id,
            Glosa = $"Asiento {seq}",
            TotalDebe = monto,
            TotalHaber = monto,
            Estado = EstadoAsientoContable.Contabilizado,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = 701,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1],
            Detalles =
            [
                new AsientoContableDetalle { CuentaContableId = cuentaDebe, CentroCostoId = ccDebe, Debe = monto, Haber = 0m },
                new AsientoContableDetalle { CuentaContableId = cuentaHaber, Debe = 0m, Haber = monto }
            ]
        });
        await Db.SaveChangesAsync();
    }

    public async Task SembrarCajaSesionAbiertaAsync(DateTime fechaApertura)
    {
        var rv = new byte[] { 1, 0, 0, 0, 0, 0, 0, 1 };
        var caja = new Caja
        {
            Codigo = $"CAJ-F4C-{Guid.NewGuid():N}"[..16],
            Nombre = "Caja Pruebas",
            SucursalId = Sucursal1Id,
            MonedaCodigo = "PEN",
            CuentaContableId = Id1041,
            Estado = EstadoCaja.Activa,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true,
            RowVersion = rv
        };
        Db.Caja.Add(caja);
        await Db.SaveChangesAsync();

        Db.CajaSesion.Add(new CajaSesion
        {
            CajaId = caja.CajaId,
            UsuarioAperturaId = 701,
            FechaHoraApertura = fechaApertura,
            SaldoInicial = 100m,
            SaldoTeorico = 100m,
            Estado = EstadoCajaSesion.Abierta,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true,
            RowVersion = rv
        });
        await Db.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        if (SqliteConnection is not null)
            await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase4CStubScope : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlySet<int> set = new HashSet<int> { 1 };
        return Task.FromResult(new AlcanceTerritorialUsuario(701, true, false, true, true, 1, [], set, set));
    }
    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);
    public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}

file sealed class SqliteFase4CDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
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
