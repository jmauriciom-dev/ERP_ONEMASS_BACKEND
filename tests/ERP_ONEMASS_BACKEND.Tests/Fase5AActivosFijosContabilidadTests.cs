using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase5AActivosFijosContabilidadTests
{
    private const int UsuarioContador = 901;
    private const int UsuarioContadorGeneral = 902;

    [Fact]
    public async Task Parametrizacion_CrearActualizar_SolapamientoYValidacionCuentas()
    {
        await using var fx = await Fase5AFixture.CrearSqliteAsync();

        // Cuenta 33 con PermiteMovimiento == false debe fallar (422)
        var exSinMov = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearParametrizacionAsync(new GuardarParametrizacionActivoFijoDto
            {
                ClaseActivoId = fx.ClaseVehId,
                CuentaActivoId = fx.Id33NoMov,
                CuentaDepreciacionAcumuladaId = fx.Id395,
                CuentaGastoDepreciacionId = fx.Id681,
                CuentaOrigenCapitalizacionPorDefectoId = fx.Id469,
                CentroCostoId = fx.Cc1Id,
                VidaUtilMeses = 48,
                MetodoDepreciacion = "LINEA_RECTA",
                PoliticaInicioDepreciacion = "MES_CAPITALIZACION",
                FechaInicioVigencia = new DateOnly(2026, 1, 1),
                Activo = true
            }, UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exSinMov.Tipo);

        // Cuenta acreedora puesta como cuenta activo -> error naturaleza (422)
        var exTipo = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearParametrizacionAsync(new GuardarParametrizacionActivoFijoDto
            {
                ClaseActivoId = fx.ClaseVehId,
                CuentaActivoId = fx.Id395,
                CuentaDepreciacionAcumuladaId = fx.Id469,
                CuentaGastoDepreciacionId = fx.Id681,
                CentroCostoId = fx.Cc1Id,
                VidaUtilMeses = 48,
                MetodoDepreciacion = "LINEA_RECTA",
                PoliticaInicioDepreciacion = "MES_CAPITALIZACION",
                FechaInicioVigencia = new DateOnly(2026, 1, 1),
                Activo = true
            }, UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exTipo.Tipo);

        // Creación válida
        var creada = await fx.Service.CrearParametrizacionAsync(new GuardarParametrizacionActivoFijoDto
        {
            ClaseActivoId = fx.ClaseVehId,
            CuentaActivoId = fx.Id336,
            CuentaDepreciacionAcumuladaId = fx.Id395,
            CuentaGastoDepreciacionId = fx.Id681,
            CuentaOrigenCapitalizacionPorDefectoId = fx.Id469,
            CentroCostoId = fx.Cc1Id,
            VidaUtilMeses = 48,
            MetodoDepreciacion = "LINEA_RECTA",
            PoliticaInicioDepreciacion = "MES_CAPITALIZACION",
            PorcentajeValorResidual = 10m,
            FechaInicioVigencia = new DateOnly(2026, 1, 1),
            Activo = true
        }, UsuarioContadorGeneral, CancellationToken.None);

        Assert.True(creada.ParametrizacionContableActivoFijoId > 0);
        Assert.Equal("336", creada.CuentaActivoCodigo);
        Assert.Equal("395", creada.CuentaDepreciacionAcumuladaCodigo);
        Assert.Equal("681", creada.CuentaGastoDepreciacionCodigo);

        // Solapamiento de vigencia para misma clase -> Conflicto (409)
        var exSolape = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearParametrizacionAsync(new GuardarParametrizacionActivoFijoDto
            {
                ClaseActivoId = fx.ClaseVehId,
                CuentaActivoId = fx.Id336,
                CuentaDepreciacionAcumuladaId = fx.Id395,
                CuentaGastoDepreciacionId = fx.Id681,
                CentroCostoId = fx.Cc1Id,
                VidaUtilMeses = 36,
                MetodoDepreciacion = "LINEA_RECTA",
                PoliticaInicioDepreciacion = "MES_CAPITALIZACION",
                FechaInicioVigencia = new DateOnly(2026, 6, 1),
                Activo = true
            }, UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exSolape.Tipo);

        // Concurrencia RowVersion al actualizar -> Conflicto (409)
        var exRv = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.ActualizarParametrizacionAsync(creada.ParametrizacionContableActivoFijoId, new ActualizarParametrizacionActivoFijoDto
            {
                ClaseActivoId = fx.ClaseVehId,
                CuentaActivoId = fx.Id336,
                CuentaDepreciacionAcumuladaId = fx.Id395,
                CuentaGastoDepreciacionId = fx.Id681,
                CuentaOrigenCapitalizacionPorDefectoId = fx.Id469,
                CentroCostoId = fx.Cc1Id,
                VidaUtilMeses = 60,
                MetodoDepreciacion = "LINEA_RECTA",
                PoliticaInicioDepreciacion = "MES_SIGUIENTE",
                FechaInicioVigencia = new DateOnly(2026, 1, 1),
                Activo = true,
                RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
            }, UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exRv.Tipo);

        // Actualización válida con RowVersion correcto
        var actualizada = await fx.Service.ActualizarParametrizacionAsync(creada.ParametrizacionContableActivoFijoId, new ActualizarParametrizacionActivoFijoDto
        {
            ClaseActivoId = fx.ClaseVehId,
            CuentaActivoId = fx.Id336,
            CuentaDepreciacionAcumuladaId = fx.Id395,
            CuentaGastoDepreciacionId = fx.Id681,
            CuentaOrigenCapitalizacionPorDefectoId = fx.Id469,
            CentroCostoId = fx.Cc1Id,
            VidaUtilMeses = 60,
            MetodoDepreciacion = "LINEA_RECTA",
            PoliticaInicioDepreciacion = "MES_SIGUIENTE",
            FechaInicioVigencia = new DateOnly(2026, 1, 1),
            Activo = true,
            RowVersion = creada.RowVersion
        }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal(60, actualizada.VidaUtilMeses);
        Assert.Equal("MES_SIGUIENTE", actualizada.PoliticaInicioDepreciacion);
    }

    [Fact]
    public async Task Capitalizacion_CreaAsientoPropuestoCuadrado_EsIdempotente_Y_ValidaConcurrenciaYPeriodoCerrado()
    {
        await using var fx = await Fase5AFixture.CrearSqliteAsync();
        await fx.CrearParametrizacionBaseAsync(fx.ClaseVehId);
        var activo = await fx.AgregarActivoAsync("AF-5A-001", fx.ClaseVehId, fx.Almacen1Id, 2500.00m, 0m, 48, new DateTime(2026, 10, 5), "PENDIENTE_CAPITALIZAR");

        var rv = Convert.ToBase64String(activo.RowVersion);

        // Período cerrado (2026-09) -> NoProcesable (422)
        var exCerrado = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CapitalizarAsync(activo.Id, new CapitalizarActivoContableDto
            {
                RowVersion = rv,
                FechaCapitalizacion = new DateOnly(2026, 9, 20),
                CostosAdicionalesCapitalizables = 0m
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exCerrado.Tipo);

        // RowVersion obsoleto -> Conflicto (409)
        var exRv = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CapitalizarAsync(activo.Id, new CapitalizarActivoContableDto
            {
                RowVersion = Convert.ToBase64String([8, 8, 8, 8, 8, 8, 8, 8]),
                FechaCapitalizacion = new DateOnly(2026, 10, 5),
                CostosAdicionalesCapitalizables = 0m
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exRv.Tipo);

        // Capitalización válida (con costos adicionales capitalizables)
        var cap = await fx.Service.CapitalizarAsync(activo.Id, new CapitalizarActivoContableDto
        {
            RowVersion = rv,
            FechaCapitalizacion = new DateOnly(2026, 10, 5),
            FechaInicioDepreciacion = new DateOnly(2026, 10, 5),
            CostosAdicionalesCapitalizables = 500.00m,
            ValorResidual = 300.00m,
            Observacion = "Flete e instalación inicial"
        }, UsuarioContador, CancellationToken.None);

        Assert.Equal("CREADO", cap.TipoResultado);
        Assert.Equal("ACTIVO", cap.EstadoActivo);
        Assert.Equal(3000.00m, cap.ValorCapitalizado);
        Assert.Equal(300.00m, cap.ValorResidual);
        Assert.Equal(2700.00m, cap.BaseDepreciable);
        Assert.Equal("CAPITALIZACION_ACTIVO_FIJO", cap.Asiento.TipoOperacionCodigo);
        Assert.Equal("Propuesto", cap.Asiento.Estado);
        Assert.Equal(3000.00m, cap.Asiento.TotalDebe);
        Assert.Equal(3000.00m, cap.Asiento.TotalHaber);
        Assert.Contains(cap.Asiento.Detalles, l => l.CodigoCuenta == "336" && l.Debe == 3000.00m && l.Haber == 0m);
        Assert.Contains(cap.Asiento.Detalles, l => l.CodigoCuenta == "469" && l.Haber == 3000.00m && l.Debe == 0m);

        // Reintento idempotente -> EXISTENTE sin duplicar asiento ni movimiento
        var reintento = await fx.Service.CapitalizarAsync(activo.Id, new CapitalizarActivoContableDto
        {
            RowVersion = cap.RowVersionActivo,
            FechaCapitalizacion = new DateOnly(2026, 10, 5),
            CostosAdicionalesCapitalizables = 0m
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal("EXISTENTE", reintento.TipoResultado);
        Assert.Equal(cap.Asiento.AsientoContableId, reintento.Asiento.AsientoContableId);
        Assert.Equal(1, await fx.Db.AsientoContable.CountAsync(a => a.TipoOperacionCodigo == "CAPITALIZACION_ACTIVO_FIJO"));
    }

    [Fact]
    public async Task Depreciacion_LineaRecta_AjusteFinalRedondeo_NoSuperaBase_Y_MarcaDepreciadoTotal()
    {
        await using var fx = await Fase5AFixture.CrearSqliteAsync();
        await fx.CrearParametrizacionBaseAsync(fx.ClaseVehId, vidaUtilMeses: 3, politica: "MES_CAPITALIZACION");
        // Valor 1000.00 en 3 meses -> cuotas esperadas: 333.33, 333.33, 333.34 (suma exacta 1000.00)
        var activo = await fx.AgregarActivoAsync("AF-RED-01", fx.ClaseVehId, fx.Almacen1Id, 1000.00m, 0m, 3, new DateTime(2026, 10, 1), "PENDIENTE_CAPITALIZAR");

        var cap = await fx.Service.CapitalizarAsync(activo.Id, new CapitalizarActivoContableDto
        {
            RowVersion = Convert.ToBase64String(activo.RowVersion),
            FechaCapitalizacion = new DateOnly(2026, 10, 1),
            FechaInicioDepreciacion = new DateOnly(2026, 10, 1),
            VidaUtilMeses = 3,
            ValorResidual = 0m
        }, UsuarioContador, CancellationToken.None);

        // Mes 1 (2026-10)
        var dep1 = await fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
        {
            Anio = 2026,
            Mes = 10,
            RowVersion = cap.RowVersionActivo
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(333.33m, dep1.CuotaDepreciacionMes);
        Assert.Equal(333.33m, dep1.DepreciacionAcumulada);
        Assert.Equal("ACTIVO", dep1.EstadoActivo);

        // Idempotencia en el mismo mes (2026-10) -> EXISTENTE sin duplicar
        var dep1Dup = await fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
        {
            Anio = 2026,
            Mes = 10,
            RowVersion = dep1.RowVersionActivo
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal("EXISTENTE", dep1Dup.TipoResultado);
        Assert.Equal(dep1.DepreciacionActivoId, dep1Dup.DepreciacionActivoId);

        // Mes 2 (2026-11)
        var dep2 = await fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
        {
            Anio = 2026,
            Mes = 11,
            RowVersion = dep1.RowVersionActivo
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(333.33m, dep2.CuotaDepreciacionMes);
        Assert.Equal(666.66m, dep2.DepreciacionAcumulada);
        Assert.Equal("ACTIVO", dep2.EstadoActivo);

        // Mes 3 (2026-12) -> última cuota ajusta centavo restante: 333.34
        var dep3 = await fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
        {
            Anio = 2026,
            Mes = 12,
            RowVersion = dep2.RowVersionActivo
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(333.34m, dep3.CuotaDepreciacionMes);
        Assert.Equal(1000.00m, dep3.DepreciacionAcumulada);
        Assert.Equal(0.00m, dep3.ValorNetoLibros);
        Assert.Equal("DEPRECIADO_TOTAL", dep3.EstadoActivo);

        // Mes 4 (2027-01) -> no permite depreciar activo ya DEPRECIADO_TOTAL
        var exTotal = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
            {
                Anio = 2027,
                Mes = 1,
                RowVersion = dep3.RowVersionActivo
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exTotal.Tipo);
    }

    [Fact]
    public async Task Depreciacion_PoliticaProrrataYMesSiguiente_CalculoExactoYSinEfectosEnSimulacion()
    {
        await using var fx = await Fase5AFixture.CrearSqliteAsync();
        await fx.CrearParametrizacionBaseAsync(fx.ClaseVehId, vidaUtilMeses: 10, politica: "PRORRATA_DIARIA");
        await fx.CrearParametrizacionBaseAsync(fx.ClaseEqpId, vidaUtilMeses: 10, politica: "MES_SIGUIENTE");

        // Vehículo iniciado el 16 de noviembre (30 días -> días restantes inclusive 16..30 = 15 días de 30 = 50% de cuota mensual)
        // Valor 1000 / 10 meses = 100.00/mes -> prorrata 15/30 = 50.00
        var actProrrata = await fx.AgregarActivoAsync("AF-PRO-01", fx.ClaseVehId, fx.Almacen1Id, 1000.00m, 0m, 10, new DateTime(2026, 11, 16), "PENDIENTE_CAPITALIZAR");
        var capPro = await fx.Service.CapitalizarAsync(actProrrata.Id, new CapitalizarActivoContableDto
        {
            RowVersion = Convert.ToBase64String(actProrrata.RowVersion),
            FechaCapitalizacion = new DateOnly(2026, 11, 16),
            FechaInicioDepreciacion = new DateOnly(2026, 11, 16)
        }, UsuarioContador, CancellationToken.None);

        // Equipo con MES_SIGUIENTE iniciado en noviembre -> en 2026-11 NO debe depreciarse
        var actSig = await fx.AgregarActivoAsync("AF-SIG-01", fx.ClaseEqpId, fx.Almacen1Id, 1200.00m, 0m, 12, new DateTime(2026, 11, 10), "PENDIENTE_CAPITALIZAR");
        var capSig = await fx.Service.CapitalizarAsync(actSig.Id, new CapitalizarActivoContableDto
        {
            RowVersion = Convert.ToBase64String(actSig.RowVersion),
            FechaCapitalizacion = new DateOnly(2026, 11, 10),
            FechaInicioDepreciacion = new DateOnly(2026, 11, 10)
        }, UsuarioContador, CancellationToken.None);

        // Activo dado de baja -> nunca se deprecia
        await fx.AgregarActivoAsync("AF-BAJA-01", fx.ClaseVehId, fx.Almacen1Id, 500.00m, 0m, 12, new DateTime(2026, 10, 1), "DADO_DE_BAJA");

        // Simulación 2026-11 sin persistir nada
        var sim = await fx.Service.SimularDepreciacionAsync(new SimularDepreciacionDto { Anio = 2026, Mes = 11 }, CancellationToken.None);
        Assert.Equal(1, sim.ActivosElegibles);
        Assert.Equal(50.00m, sim.TotalCuotaSimulada);
        Assert.Equal(15, sim.Items[0].DiasDepreciados);
        Assert.Contains(sim.Omitidos, o => o.CodigoPatrimonial == "AF-SIG-01" && o.CodigoMotivo == "ANTES_DE_INICIO_DEPRECIACION");
        Assert.Contains(sim.Omitidos, o => o.CodigoPatrimonial == "AF-BAJA-01" && o.CodigoMotivo == "DADO_DE_BAJA");
        Assert.Equal(0, await fx.Db.DepreciacionActivo.CountAsync());

        // Masiva 2026-11: procesa AF-PRO-01 (50.00), omite AF-SIG-01 y AF-BAJA-01
        var masivaNov = await fx.Service.DepreciarMasivaAsync(new GenerarDepreciacionMasivaDto { Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        Assert.Equal(1, masivaNov.Procesados);
        Assert.Equal(50.00m, masivaNov.TotalDepreciado);
        Assert.Equal(2, masivaNov.Omitidos);

        // Masiva 2026-12: AF-SIG-01 ya inicia depreciación en diciembre (1200 / 10 = 120.00) y AF-PRO-01 toma mes completo (100.00)
        var masivaDic = await fx.Service.DepreciarMasivaAsync(new GenerarDepreciacionMasivaDto { Anio = 2026, Mes = 12 }, UsuarioContador, CancellationToken.None);
        Assert.Equal(2, masivaDic.Procesados);
        Assert.Equal(220.00m, masivaDic.TotalDepreciado);

        // Cronograma proyectado de AF-PRO-01 suma exactamente BaseDepreciable (1000.00)
        var cronograma = await fx.Service.ConsultarCronogramaAsync(actProrrata.Id, CancellationToken.None);
        Assert.Equal(1000.00m, cronograma.BaseDepreciable);
        Assert.Equal(1000.00m, cronograma.Cuotas.Sum(c => c.Cuota));
        Assert.Equal(0.00m, cronograma.Cuotas[^1].ValorLibrosFinal);
    }

    [Fact]
    public async Task Mejora_TransferenciaCentroCosto_SuspensionReanudacion_ContabilizacionYReversionControlada()
    {
        await using var fx = await Fase5AFixture.CrearSqliteAsync();
        await fx.CrearParametrizacionBaseAsync(fx.ClaseVehId, vidaUtilMeses: 12, politica: "MES_CAPITALIZACION");

        var activo = await fx.AgregarActivoAsync("AF-GES-01", fx.ClaseVehId, fx.Almacen1Id, 1200.00m, 0m, 12, new DateTime(2026, 10, 1), "PENDIENTE_CAPITALIZAR");
        var cap = await fx.Service.CapitalizarAsync(activo.Id, new CapitalizarActivoContableDto
        {
            RowVersion = Convert.ToBase64String(activo.RowVersion),
            FechaCapitalizacion = new DateOnly(2026, 10, 1),
            FechaInicioDepreciacion = new DateOnly(2026, 10, 1),
            CentroCostoId = fx.Cc1Id
        }, UsuarioContador, CancellationToken.None);

        // Contabilizar capitalización con UsuarioContadorGeneral (SoD ok)
        await fx.DaAsiento.ContabilizarAsync(cap.Asiento.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = cap.Asiento.RowVersion }, CancellationToken.None);

        // Depreciación Oct 2026 (100.00 al CC1)
        var depOct = await fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
        {
            Anio = 2026,
            Mes = 10,
            RowVersion = cap.RowVersionActivo
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(100.00m, depOct.CuotaDepreciacionMes);
        Assert.Contains(depOct.Asiento.Detalles, l => l.CodigoCuenta == "681" && l.CentroCostoId == fx.Cc1Id && l.Debe == 100.00m);

        // Contabilizar asiento de depreciación Oct -> sincroniza DepreciacionActivo.Contabilizado = true
        var asOctCont = await fx.DaAsiento.ContabilizarAsync(depOct.Asiento.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = depOct.Asiento.RowVersion }, CancellationToken.None);
        var depOctEntidad = await fx.Db.DepreciacionActivo.AsNoTracking().FirstAsync(d => d.Id == depOct.DepreciacionActivoId);
        Assert.True(depOctEntidad.Contabilizado);
        Assert.Equal(ActivosFijosContabilidadConstantes.EstadoDepreciacionContabilizada, depOctEntidad.Estado);

        // Reversión de depreciación ya contabilizada -> genera asiento inverso y restaura depreciación acumulada a 0
        var revOct = await fx.Service.ReversarDepreciacionAsync(depOct.DepreciacionActivoId, new ReversarDepreciacionDto
        {
            RowVersion = Convert.ToBase64String(depOctEntidad.RowVersion),
            Motivo = "Corrección de fecha de inicio de depreciación",
            FechaReversion = new DateOnly(2026, 10, 28),
            PeriodoReversionId = fx.PeriodoOctId
        }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("REVERTIDO_ESPEJO", revOct.AccionAsiento);
        Assert.NotNull(revOct.AsientoReversionId);
        Assert.Equal(0.00m, revOct.DepreciacionAcumuladaRestaurada);
        Assert.Equal(1200.00m, revOct.ValorNetoLibrosRestaurado);

        // Mejora capitalizable (+600.00 -> nuevo valor 1800.00) + transferencia CC1 -> CC2
        var mejora = await fx.Service.RegistrarMejoraAsync(activo.Id, new RegistrarMejoraActivoFijoDto
        {
            RowVersion = revOct.RowVersionActivo,
            FechaMejora = new DateOnly(2026, 11, 2),
            ImporteMejora = 600.00m,
            Motivo = "Repotenciación integral",
            DocumentoSustento = "FAC-MEJ-001"
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(1800.00m, mejora.NuevoValorAdquisicion);
        Assert.Equal(600.00m, mejora.TotalMejorasCapitalizadas);

        var transf = await fx.Service.TransferirCentroCostoAsync(activo.Id, new TransferirCentroCostoActivoDto
        {
            RowVersion = mejora.RowVersionActivo,
            NuevoCentroCostoId = fx.Cc2Id,
            Motivo = "Traslado a unidad comercial"
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(fx.Cc2Id, transf.NuevoCentroCostoId);

        // Suspensión impide depreciar; Reanudación vuelve a habilitar
        var susp = await fx.Service.SuspenderDepreciacionAsync(activo.Id, new SuspenderDepreciacionActivoDto
        {
            RowVersion = transf.RowVersionActivo,
            FechaSuspension = new DateOnly(2026, 11, 5),
            Motivo = "En mantenimiento mayor"
        }, UsuarioContador, CancellationToken.None);
        Assert.True(susp.DepreciacionSuspendida);

        var exSusp = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
            {
                Anio = 2026,
                Mes = 11,
                RowVersion = susp.RowVersionActivo
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exSusp.Tipo);

        var rean = await fx.Service.ReanudarDepreciacionAsync(activo.Id, new ReanudarDepreciacionActivoDto
        {
            RowVersion = susp.RowVersionActivo,
            Observacion = "Mantenimiento concluido"
        }, UsuarioContador, CancellationToken.None);
        Assert.False(rean.DepreciacionSuspendida);

        // Depreciación Nov (Propuesto): usa nuevo valor 1800 / 12 = 150.00 y CC2
        var depNov = await fx.Service.DepreciarIndividualAsync(activo.Id, new GenerarDepreciacionIndividualDto
        {
            Anio = 2026,
            Mes = 11,
            RowVersion = rean.RowVersionActivo
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(150.00m, depNov.CuotaDepreciacionMes);
        Assert.Contains(depNov.Asiento.Detalles, l => l.CodigoCuenta == "681" && l.CentroCostoId == fx.Cc2Id && l.Debe == 150.00m);

        // Reversión cuando asiento aún está Propuesto -> anula asiento
        var revNov = await fx.Service.ReversarDepreciacionAsync(depNov.DepreciacionActivoId, new ReversarDepreciacionDto
        {
            RowVersion = depNov.RowVersionDepreciacion,
            Motivo = "Revisión previa a cierre"
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal("ANULADO", revNov.AccionAsiento);

        // Historial completo consolida movimientos, depreciaciones y asientos
        var hist = await fx.Service.ConsultarHistorialAsync(activo.Id, CancellationToken.None);
        Assert.True(hist.Movimientos.Count >= 3);
        Assert.Equal(2, hist.Depreciaciones.Count);
        Assert.True(hist.AsientosRelacionados.Count >= 4);
    }

    [Fact]
    public async Task PcgeDinamico_CargaCuentas68y681SinDestruirExistentes()
    {
        await using var fx = await Fase5AFixture.CrearSqliteAsync();
        var pcge = new PlanContablePcgeService(fx.Db);

        var res = await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", UsuarioContadorGeneral, CancellationToken.None);
        Assert.True(res.CuentasInsertadas > 0);
        Assert.True(await fx.Db.CuentaContable.AnyAsync(c => c.Codigo == "68"));
        var c681 = await fx.Db.CuentaContable.FirstOrDefaultAsync(c => c.Codigo == "681");
        Assert.NotNull(c681);
        Assert.True(c681!.PermiteMovimiento);
        Assert.True(c681.RequiereCentroCosto);
    }

    [Fact]
    public async Task SeguridadRbac_AlcanceSucursal_DtosSinUsuario_Y_MigracionNoDestructiva()
    {
        // 1. Matriz de roles en [Authorize] de ActivosFijosContabilidadController
        var ctrl = typeof(ActivosFijosContabilidadController);
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.ListarParametrizaciones), UsuarioConRol(RolesErp.Auditor)));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.ListarParametrizaciones), UsuarioConRol(RolesErp.Gerencia)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.ListarParametrizaciones), UsuarioConRol(RolesErp.Administrador)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.ListarParametrizaciones), UsuarioConRol("EJECUTOR_TESORERIA")));

        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.CrearParametrizacion), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.CrearParametrizacion), UsuarioConRol(RolesErp.ContadorGeneral)));

        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.Capitalizar), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.Capitalizar), UsuarioConRol(RolesErp.Auditor)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.Capitalizar), UsuarioConRol(RolesErp.Gerencia)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(ActivosFijosContabilidadController.Capitalizar), UsuarioConRol(RolesErp.Administrador)));

        // AccesoModulosApi: Production bloquea ACCESO_GENERAL_PRUEBAS y ADMIN_ERP en rutas contables
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/parametrizaciones"), "GET", UsuarioConRol(RolesErp.Administrador), entornoPruebas: true));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/parametrizaciones"), "GET", UsuarioConRol(RolesErp.AccesoGeneralPruebas), entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/parametrizaciones"), "GET", UsuarioConRol("CONTADOR"), entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/parametrizaciones"), "GET", UsuarioConRol(RolesErp.Auditor), entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/parametrizaciones"), "POST", UsuarioConRol("CONTADOR"), entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/parametrizaciones"), "POST", UsuarioConRol(RolesErp.ContadorGeneral), entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/depreciacion/simular"), "POST", UsuarioConRol(RolesErp.Auditor), entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/activos-fijos/depreciacion/simular"), "POST", UsuarioConRol(RolesErp.Administrador), entornoPruebas: false));

        // 2. Alcance por sucursal: usuario limitado a sucursal 1 no puede capitalizar ni consultar historial de sucursal 2
        await using var fxGlobal = await Fase5AFixture.CrearSqliteAsync();
        await fxGlobal.CrearParametrizacionBaseAsync(fxGlobal.ClaseVehId);
        var actSuc2 = await fxGlobal.AgregarActivoAsync("AF-SUC2-01", fxGlobal.ClaseVehId, fxGlobal.Almacen2Id, 1000m, 0m, 12, new DateTime(2026, 11, 1), "PENDIENTE_CAPITALIZAR");

        var scopeSuc1 = new Fase5AStubScope(new HashSet<int> { fxGlobal.Sucursal1Id });
        var daAsientoSuc1 = new DAAsientoContable(fxGlobal.Db, NullLogger<DAAsientoContable>.Instance, scopeSuc1);
        var manualSuc1 = new AsientoManualReversionService(fxGlobal.Db, scopeSuc1, daAsientoSuc1, NullLogger<AsientoManualReversionService>.Instance);
        var svcSuc1 = new ActivosFijosContabilidadService(fxGlobal.Db, scopeSuc1, daAsientoSuc1, manualSuc1, NullLogger<ActivosFijosContabilidadService>.Instance);

        await Assert.ThrowsAsync<AlcanceSucursalException>(() => svcSuc1.ConsultarHistorialAsync(actSuc2.Id, CancellationToken.None));
        var exCapAlcance = await Assert.ThrowsAsync<AsientoContableException>(() => svcSuc1.CapitalizarAsync(actSuc2.Id, new CapitalizarActivoContableDto
        {
            RowVersion = Convert.ToBase64String(actSuc2.RowVersion),
            FechaCapitalizacion = new DateOnly(2026, 11, 1)
        }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exCapAlcance.Tipo);

        // 3. Todos los DTOs de entrada Fase 5A (clases request) carecen de campos de actor/auditoría/sucursal manipulables por el cliente
        Type[] requestDtos =
        [
            typeof(GuardarParametrizacionActivoFijoDto),
            typeof(ActualizarParametrizacionActivoFijoDto),
            typeof(CapitalizarActivoContableDto),
            typeof(RegistrarMejoraActivoFijoDto),
            typeof(TransferirCentroCostoActivoDto),
            typeof(SuspenderDepreciacionActivoDto),
            typeof(ReanudarDepreciacionActivoDto),
            typeof(SimularDepreciacionDto),
            typeof(GenerarDepreciacionIndividualDto),
            typeof(GenerarDepreciacionMasivaDto),
            typeof(ReversarDepreciacionDto)
        ];
        foreach (var dto in requestDtos)
        {
            var nombres = dto.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("usuarioId", nombres);
            Assert.DoesNotContain("creadoPorUsuarioId", nombres);
            Assert.DoesNotContain("modificadoPorUsuarioId", nombres);
            Assert.DoesNotContain("sucursalId", nombres);
        }

        // 4. Migración Fase5AActivosFijosContabilidad: sin DropTable ni DropColumn ni SQL destructivo
        var mig = new Fase5AActivosFijosContabilidad();
        var builder = new MigrationBuilder("Microsoft.EntityFrameworkCore.SqlServer");
        var up = typeof(Fase5AActivosFijosContabilidad).GetMethod("Up", BindingFlags.Instance | BindingFlags.NonPublic)!;
        up.Invoke(mig, [builder]);
        Assert.DoesNotContain(builder.Operations, op => op is DropTableOperation or DropColumnOperation or SqlOperation);
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 990) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Name, rol),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));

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
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, Fase5ATestAuthHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class Fase5ATestAuthHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}

file sealed class Fase5AFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection SqliteConnection { get; }
    public DAAsientoContable DaAsiento { get; }
    public AsientoManualReversionService ManualService { get; }
    public ActivosFijosContabilidadService Service { get; }

    public int Sucursal1Id => 1;
    public int Sucursal2Id => 2;
    public int Almacen1Id => 1;
    public int Almacen2Id => 2;
    public int Cc1Id => 1;
    public int Cc2Id => 2;
    public int ClaseVehId => 1;
    public int ClaseEqpId => 2;
    public int PeriodoSepCerradoId => 1;
    public int PeriodoOctId => 2;
    public int PeriodoNovId => 3;
    public int PeriodoDicId => 4;
    public int PeriodoEne27Id => 5;

    public int Id33NoMov => 1;
    public int Id336 => 2;
    public int Id395 => 3;
    public int Id469 => 4;
    public int Id681 => 5;
    public int Id1041 => 6;

    private Fase5AFixture(ApplicationDbContext db, SqliteConnection conn, HashSet<int>? permitidas)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase5AStubScope(permitidas);
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        ManualService = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
        Service = new ActivosFijosContabilidadService(db, scope, DaAsiento, ManualService, NullLogger<ActivosFijosContabilidadService>.Instance);
    }

    public static async Task<Fase5AFixture> CrearSqliteAsync(HashSet<int>? permitidas = null)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase5ADbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

        var fx = new Fase5AFixture(db, conn, permitidas);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 901, Nombre = "Contador", Apellidos = "Uno", Correo = "c1_5a@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 902, Nombre = "Contador", Apellidos = "General", Correo = "cg_5a@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.AddRange(
            new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal Principal", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Sucursal { Id = Sucursal2Id, Codigo = "SUC-02", Nombre = "Sucursal Secundaria", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.Almacen.AddRange(
            new Almacen { Id = Almacen1Id, Codigo = "ALM-01", Nombre = "Almacén 1", TipoAlmacen = "TIENDA", SucursalId = Sucursal1Id, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Almacen { Id = Almacen2Id, Codigo = "ALM-02", Nombre = "Almacén 2", TipoAlmacen = "TIENDA", SucursalId = Sucursal2Id, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CentroCosto.AddRange(
            new CentroCosto { CentroCostoId = Cc1Id, Codigo = "CC-01", Nombre = "Administración" },
            new CentroCosto { CentroCostoId = Cc2Id, Codigo = "CC-02", Nombre = "Operaciones Comerciales" });

        Db.ClaseActivo.AddRange(
            new ClaseActivo { Id = ClaseVehId, Codigo = "CLS-VEH", Nombre = "Unidades de transporte", VidaUtilMeses = 48, PorcentajeDepreciacionAnual = 25m, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new ClaseActivo { Id = ClaseEqpId, Codigo = "CLS-EQP", Nombre = "Equipos diversos", VidaUtilMeses = 120, PorcentajeDepreciacionAnual = 10m, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.PeriodoContable.AddRange(
            new PeriodoContable { PeriodoContableId = PeriodoSepCerradoId, Anio = 2026, Mes = 9, Estado = EstadoPeriodoContable.Cerrado, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoOctId, Anio = 2026, Mes = 10, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoNovId, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoDicId, Anio = 2026, Mes = 12, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoEne27Id, Anio = 2027, Mes = 1, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(Id33NoMov, "33", "Propiedad, planta y equipo", "DEUDORA", "ACTIVO", permiteMov: false),
            Cta(Id336, "336", "Equipos diversos", "DEUDORA", "ACTIVO"),
            Cta(Id395, "395", "Depreciación acumulada PPyE", "ACREEDORA", "ACTIVO"),
            Cta(Id469, "469", "Otras cuentas por pagar diversas", "ACREEDORA", "PASIVO"),
            Cta(Id681, "681", "Depreciación", "DEUDORA", "GASTO", reqCc: true),
            Cta(Id1041, "1041", "Cuenta Corriente PEN", "DEUDORA", "ACTIVO"));

        await Db.SaveChangesAsync();
    }

    public Task<ParametrizacionActivoFijoDto> CrearParametrizacionBaseAsync(
        int claseActivoId,
        int vidaUtilMeses = 48,
        string politica = "MES_CAPITALIZACION") =>
        Service.CrearParametrizacionAsync(new GuardarParametrizacionActivoFijoDto
        {
            ClaseActivoId = claseActivoId,
            CuentaActivoId = Id336,
            CuentaDepreciacionAcumuladaId = Id395,
            CuentaGastoDepreciacionId = Id681,
            CuentaOrigenCapitalizacionPorDefectoId = Id469,
            CentroCostoId = Cc1Id,
            VidaUtilMeses = vidaUtilMeses,
            MetodoDepreciacion = "LINEA_RECTA",
            PoliticaInicioDepreciacion = politica,
            FechaInicioVigencia = new DateOnly(2026, 1, 1),
            Activo = true
        }, 902, CancellationToken.None);

    public async Task<ActivoFijo> AgregarActivoAsync(
        string codigo,
        int claseActivoId,
        int almacenId,
        decimal valorAdquisicion,
        decimal valorResidual,
        int vidaUtilMeses,
        DateTime fechaAdquisicion,
        string estado)
    {
        var activo = new ActivoFijo
        {
            CodigoPatrimonial = codigo,
            Nombre = $"Activo {codigo}",
            Descripcion = $"Descripción {codigo}",
            ClaseActivoId = claseActivoId,
            AlmacenId = almacenId,
            CentroCostoId = Cc1Id,
            FechaAdquisicion = fechaAdquisicion,
            ValorAdquisicion = valorAdquisicion,
            ValorResidual = valorResidual,
            VidaUtilMesesPersonalizada = vidaUtilMeses,
            ValorNetoLibros = valorAdquisicion,
            Estado = estado,
            DocumentoOrigen = "FAC-TEST-001",
            Habilitado = true,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = 901,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };
        Db.ActivoFijo.Add(activo);
        await Db.SaveChangesAsync();
        return activo;
    }

    private static CuentaContable Cta(int id, string codigo, string nombre, string nat, string tipo, bool permiteMov = true, bool reqCc = false) => new()
    {
        CuentaContableId = id,
        Codigo = codigo,
        Nombre = nombre,
        NaturalezaCodigo = nat,
        TipoCuenta = tipo,
        Nivel = (byte)codigo.Length,
        PermiteMovimiento = permiteMov,
        RequiereCentroCosto = reqCc,
        Estado = "ACTIVA",
        Habilitado = true,
        FechaCreacion = DateTime.UtcNow,
        RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
    };

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase5AStubScope(HashSet<int>? permitidas) : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        var global = permitidas is null;
        IReadOnlySet<int> set = permitidas ?? new HashSet<int> { 1, 2 };
        return Task.FromResult(new AlcanceTerritorialUsuario(902, global, global, global, global, set.First(), [], set, set));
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

file sealed class SqliteFase5ADbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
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
