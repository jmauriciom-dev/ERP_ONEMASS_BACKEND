using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase4BAsientosManualesReversionesTests
{
    private const int UsuarioContador = 601;
    private const int UsuarioContadorGral = 602;

    [Fact]
    public async Task CrearManualYAjuste_CuadradoEnPropuesto_Y_ListarPaginadoConFiltros()
    {
        await using var fx = await Fase4BFixture.CrearSqliteAsync();

        var manual = await fx.Service.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 10),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Provisión manual de servicios",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 120.50m, Haber = 0m, Referencia = "SERV-01" },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 120.50m, Referencia = "BCO-01" }
            ]
        }, UsuarioContador, CancellationToken.None);

        Assert.StartsWith("MAN-2026-", manual.NumeroAsiento);
        Assert.Equal("ASIENTO_MANUAL", manual.TipoOperacionCodigo);
        Assert.Equal("Propuesto", manual.Estado);
        Assert.Equal(120.50m, manual.TotalDebe);
        Assert.Equal(120.50m, manual.TotalHaber);
        Assert.Equal(2, manual.Detalles.Count);

        var ajuste = await fx.Service.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "AJUSTE_CONTABLE",
            FechaContable = new DateOnly(2026, 11, 20),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal2Id,
            Glosa = "Ajuste contable de reclasificación",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 80.00m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id759, Debe = 0m, Haber = 80.00m }
            ]
        }, UsuarioContadorGral, CancellationToken.None);

        Assert.StartsWith("AJU-2026-", ajuste.NumeroAsiento);
        Assert.Equal("AJUSTE_CONTABLE", ajuste.TipoOperacionCodigo);
        Assert.Equal("Propuesto", ajuste.Estado);

        // Filtros y paginación
        var pag1 = await fx.DaAsiento.ListarPaginadoAsync(new AsientoContableFiltroDto
        {
            Ejercicio = 2026,
            Periodo = "2026-11",
            FechaDesde = new DateOnly(2026, 11, 1),
            FechaHasta = new DateOnly(2026, 11, 30),
            Estado = "Propuesto",
            Pagina = 1,
            TamanoPagina = 1
        }, CancellationToken.None);

        Assert.Equal(2, pag1.TotalRegistros);
        Assert.Equal(2, pag1.TotalPaginas);
        Assert.Single(pag1.Items);
        Assert.Equal(200.50m, pag1.TotalDebeConsulta);
        Assert.Equal(200.50m, pag1.TotalHaberConsulta);

        var porTipoYSucursal = await fx.DaAsiento.ListarPaginadoAsync(new AsientoContableFiltroDto
        {
            TipoOperacion = "AJUSTE_CONTABLE",
            NumeroAsiento = "AJU-2026",
            SucursalId = fx.Sucursal2Id
        }, CancellationToken.None);

        var item = Assert.Single(porTipoYSucursal.Items);
        Assert.Equal(ajuste.AsientoContableId, item.AsientoContableId);
    }

    [Fact]
    public async Task Rechazar_AsientoDescuadrado_MenosDeDosLineas_Y_DebeHaberSimultaneos()
    {
        await using var fx = await Fase4BFixture.CrearInMemoryAsync();

        var exDescuadrado = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Asiento descuadrado",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 90m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exDescuadrado.Tipo);

        var exUnaLinea = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Una sola línea",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 50m, Haber = 0m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.DatosInvalidos, exUnaLinea.Tipo);

        var exAmbos = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Debe y Haber en misma línea",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 50m, Haber = 50m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 50m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.DatosInvalidos, exAmbos.Tipo);
    }

    [Fact]
    public async Task Rechazar_PeriodoCerrado_CuentaInhabilitadaOSinMovimiento_CentroCostoYMonedaExtranjeraSinTc()
    {
        await using var fx = await Fase4BFixture.CrearInMemoryAsync();

        // Período cerrado (2026-10 cerrado)
        var exPeriodo = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 10, 15),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Periodo cerrado",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exPeriodo.Tipo);

        // Cuenta que no permite movimiento (Id10Padre)
        var exSinMov = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Cuenta de título",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id10SinMovimiento, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exSinMov.Tipo);

        // Cuenta inhabilitada
        var exInhab = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Cuenta inhabilitada",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.IdInhabilitada, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exInhab.Tipo);

        // Centro de costo obligatorio en cuenta 636
        var exCc = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Falta centro de costo",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = null, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exCc.Tipo);

        // Moneda extranjera USD sin tipo de cambio válido
        var exTcNulo = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 10),
                MonedaCodigo = "USD",
                TipoCambio = null,
                SucursalId = fx.Sucursal1Id,
                Glosa = "USD sin tipo de cambio",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 100m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exTcNulo.Tipo);

        var usdValido = await fx.Service.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 10),
            MonedaCodigo = "USD",
            TipoCambio = 3.7450m,
            SucursalId = fx.Sucursal1Id,
            Glosa = "USD con tipo de cambio",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 100m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
            ]
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(3.7450m, usdValido.TipoCambio);
        Assert.Equal("USD", usdValido.MonedaCodigo);
    }

    [Fact]
    public async Task EditarManual_ConRowVersion_Y_BloqueoPostContabilizarYAutomaticos()
    {
        await using var fx = await Fase4BFixture.CrearInMemoryAsync();

        var creado = await fx.Service.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 10),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Glosa inicial",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 100m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 100m }
            ]
        }, UsuarioContador, CancellationToken.None);

        var rvInicial = creado.RowVersion;

        // Edición válida
        var editado = await fx.Service.EditarManualAsync(creado.AsientoContableId, new EditarAsientoManualDto
        {
            TipoOperacionCodigo = "AJUSTE_CONTABLE",
            FechaContable = new DateOnly(2026, 11, 12),
            MonedaCodigo = "PEN",
            SucursalId = fx.Sucursal1Id,
            Glosa = "Glosa corregida",
            RowVersion = rvInicial,
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 250m, Haber = 0m },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 250m }
            ]
        }, UsuarioContadorGral, CancellationToken.None);

        Assert.Equal("Glosa corregida", editado.Glosa);
        Assert.Equal(250m, editado.TotalDebe);
        Assert.Equal("AJUSTE_CONTABLE", editado.TipoOperacionCodigo);
        Assert.NotEqual(rvInicial, editado.RowVersion);

        // RowVersion obsoleto -> Conflicto
        var exRv = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.EditarManualAsync(creado.AsientoContableId, new EditarAsientoManualDto
            {
                TipoOperacionCodigo = "AJUSTE_CONTABLE",
                FechaContable = new DateOnly(2026, 11, 12),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Intento obsoleto",
                RowVersion = rvInicial,
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 10m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 10m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exRv.Tipo);

        // Contabilizar y luego bloquear edición
        var contabilizado = await fx.DaAsiento.ContabilizarAsync(
            creado.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = editado.RowVersion }, CancellationToken.None);
        Assert.Equal("Contabilizado", contabilizado.Estado);

        var exPostCont = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.EditarManualAsync(creado.AsientoContableId, new EditarAsientoManualDto
            {
                TipoOperacionCodigo = "AJUSTE_CONTABLE",
                FechaContable = new DateOnly(2026, 11, 12),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Intento tras contabilizar",
                RowVersion = contabilizado.RowVersion,
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 10m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 10m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exPostCont.Tipo);

        // Bloquear edición de asiento automático generado por otro módulo
        var auto = await fx.SembrarAsientoAutomaticoContabilizadoAsync("PAGO_PROVEEDOR");
        var exAuto = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.EditarManualAsync(auto.AsientoContableId, new EditarAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 12),
                MonedaCodigo = "PEN",
                SucursalId = fx.Sucursal1Id,
                Glosa = "Intento modificar automático",
                RowVersion = Convert.ToBase64String(auto.RowVersion),
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 10m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 10m }
                ]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exAuto.Tipo);
    }

    [Fact]
    public async Task Reversion_EspejoExacto_DobleReversionBloqueada_Idempotencia_Y_PeriodoCerrado()
    {
        await using var fx = await Fase4BFixture.CrearSqliteAsync();

        var creado = await fx.Service.CrearManualAsync(new CrearAsientoManualDto
        {
            TipoOperacionCodigo = "ASIENTO_MANUAL",
            FechaContable = new DateOnly(2026, 11, 15),
            MonedaCodigo = "USD",
            TipoCambio = 3.72m,
            SucursalId = fx.Sucursal1Id,
            Glosa = "Asiento USD para reversar",
            Lineas =
            [
                new LineaAsientoManualDto { CuentaContableId = fx.Id636, CentroCostoId = fx.CentroCostoId, Debe = 300.00m, Haber = 0m, Referencia = "FAC-100" },
                new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 300.00m, Referencia = "TRF-100" }
            ]
        }, UsuarioContador, CancellationToken.None);

        // Rechazar reversión sobre Propuesto
        var exProp = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.ReversarAsync(creado.AsientoContableId, new ReversarAsientoContableDto
            {
                FechaReversion = new DateOnly(2026, 11, 18),
                PeriodoReversionId = fx.PeriodoAbiertoNovId,
                Motivo = "No debe aplicar a propuesto",
                RowVersion = creado.RowVersion
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exProp.Tipo);

        // Contabilizar primero
        var cont = await fx.DaAsiento.ContabilizarAsync(
            creado.AsientoContableId, UsuarioContador, new ContabilizarAsientoDto { RowVersion = creado.RowVersion }, CancellationToken.None);

        // Rechazar reversión en período cerrado
        var exCerrado = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.ReversarAsync(creado.AsientoContableId, new ReversarAsientoContableDto
            {
                FechaReversion = new DateOnly(2026, 10, 20),
                PeriodoReversionId = fx.PeriodoCerradoOctId,
                Motivo = "Intento en período cerrado",
                RowVersion = cont.RowVersion
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exCerrado.Tipo);

        // Reversar correctamente en período abierto 2026-11
        var solicitudRev = new ReversarAsientoContableDto
        {
            FechaReversion = new DateOnly(2026, 11, 22),
            PeriodoReversionId = fx.PeriodoAbiertoNovId,
            Motivo = "Error de registro en período noviembre",
            RowVersion = cont.RowVersion
        };
        var rev = await fx.Service.ReversarAsync(creado.AsientoContableId, solicitudRev, UsuarioContadorGral, CancellationToken.None);

        Assert.Equal("CREADO", rev.TipoResultado);
        Assert.Equal(creado.AsientoContableId, rev.AsientoOriginalId);
        Assert.StartsWith("REV-2026-", rev.AsientoReversion.NumeroAsiento);
        Assert.Equal("REVERSION_ASIENTO", rev.AsientoReversion.TipoOperacionCodigo);
        Assert.Equal("Contabilizado", rev.AsientoReversion.Estado);
        Assert.Equal("USD", rev.AsientoReversion.MonedaCodigo);
        Assert.Equal(3.72m, rev.AsientoReversion.TipoCambio);
        Assert.Equal(creado.AsientoContableId, rev.AsientoReversion.AsientoReversadoId);
        Assert.Equal(creado.NumeroAsiento, rev.AsientoReversion.NumeroAsientoReversado);
        Assert.Equal(300.00m, rev.AsientoReversion.TotalDebe);
        Assert.Equal(300.00m, rev.AsientoReversion.TotalHaber);

        // Verificar espejo invertido Debe <-> Haber manteniendo cuenta y centro de costo
        var linCta1041 = rev.AsientoReversion.Detalles.Single(d => d.CuentaContableId == fx.Id1041);
        var linCta636 = rev.AsientoReversion.Detalles.Single(d => d.CuentaContableId == fx.Id636);
        Assert.Equal(300.00m, linCta1041.Debe);
        Assert.Equal(0m, linCta1041.Haber);
        Assert.Equal(0m, linCta636.Debe);
        Assert.Equal(300.00m, linCta636.Haber);
        Assert.Equal(fx.CentroCostoId, linCta636.CentroCostoId);

        // Asiento original permanece inalterado (Contabilizado, mismos totales, muestra AsientoReversionId)
        var originalConsulta = await fx.DaAsiento.ObtenerPorIdAsync(creado.AsientoContableId, CancellationToken.None);
        Assert.NotNull(originalConsulta);
        Assert.Equal("Contabilizado", originalConsulta!.Estado);
        Assert.Equal(rev.AsientoReversion.AsientoContableId, originalConsulta.AsientoReversionId);
        Assert.Equal(rev.AsientoReversion.NumeroAsiento, originalConsulta.NumeroAsientoReversion);

        // Idempotencia ante exactamente la misma solicitud
        var revRepetida = await fx.Service.ReversarAsync(creado.AsientoContableId, solicitudRev, UsuarioContadorGral, CancellationToken.None);
        Assert.Equal("EXISTENTE", revRepetida.TipoResultado);
        Assert.Equal(rev.AsientoReversion.AsientoContableId, revRepetida.AsientoReversion.AsientoContableId);

        // Prevención de doble reversión ante solicitud diferente
        var exDoble = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.ReversarAsync(creado.AsientoContableId, new ReversarAsientoContableDto
            {
                FechaReversion = new DateOnly(2026, 11, 25),
                PeriodoReversionId = fx.PeriodoAbiertoNovId,
                Motivo = "Segundo intento distinto",
                RowVersion = cont.RowVersion
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exDoble.Tipo);
    }

    [Fact]
    public void Seguridad_RbacAsientosContables_LecturaEscrituraYAdminErpBloqueado()
    {
        var contador = UsuarioConRol("CONTADOR");
        var contGral = UsuarioConRol(RolesErp.ContadorGeneral);
        var auditor = UsuarioConRol(RolesErp.Auditor);
        var gerencia = UsuarioConRol(RolesErp.Gerencia);
        var ejecutor = UsuarioConRol("EJECUTOR_TESORERIA");
        var admin = UsuarioConRol(RolesErp.Administrador);
        var pruebas = UsuarioConRol(RolesErp.AccesoGeneralPruebas);

        var rutasLectura = new[] { "/api/asientos-contables", "/api/asientos-contables/1" };
        var rutasEscritura = new (string Ruta, string Metodo)[]
        {
            ("/api/asientos-contables/manual", "POST"),
            ("/api/asientos-contables/1/manual", "PUT"),
            ("/api/asientos-contables/1/reversar", "POST")
        };

        foreach (var op in new[] { contador, contGral })
        {
            foreach (var r in rutasLectura) Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", op));
            foreach (var (r, m) in rutasEscritura) Assert.True(AccesoModulosApi.Permitido(new PathString(r), m, op));
        }

        foreach (var sup in new[] { auditor, gerencia })
        {
            foreach (var r in rutasLectura) Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", sup));
            foreach (var (r, m) in rutasEscritura) Assert.False(AccesoModulosApi.Permitido(new PathString(r), m, sup));
        }

        foreach (var bloq in new[] { admin, ejecutor })
        {
            foreach (var r in rutasLectura) Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", bloq));
            foreach (var (r, m) in rutasEscritura) Assert.False(AccesoModulosApi.Permitido(new PathString(r), m, bloq));
        }

        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/manual"), "POST", pruebas, entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/manual"), "POST", pruebas, entornoPruebas: true));

        // Verificar atributos [Authorize] en AsientoContableBackController
        var metodosLectura = new[] { nameof(AsientoContableBackController.Listar), nameof(AsientoContableBackController.ObtenerPorId) };
        foreach (var nombre in metodosLectura)
        {
            var auth = typeof(AsientoContableBackController).GetMethod(nombre)!.GetCustomAttribute<AuthorizeAttribute>()!;
            var roles = auth.Roles!.Split(',', StringSplitOptions.TrimEntries);
            Assert.Contains("CONTADOR", roles);
            Assert.Contains(RolesErp.ContadorGeneral, roles);
            Assert.Contains(RolesErp.Auditor, roles);
            Assert.Contains(RolesErp.Gerencia, roles);
            Assert.DoesNotContain(RolesErp.Administrador, roles);
        }

        var metodosEscritura = new[]
        {
            nameof(AsientoContableBackController.CrearManual),
            nameof(AsientoContableBackController.EditarManual),
            nameof(AsientoContableBackController.Reversar)
        };
        foreach (var nombre in metodosEscritura)
        {
            var auth = typeof(AsientoContableBackController).GetMethod(nombre)!.GetCustomAttribute<AuthorizeAttribute>()!;
            var roles = auth.Roles!.Split(',', StringSplitOptions.TrimEntries);
            Assert.Contains("CONTADOR", roles);
            Assert.Contains(RolesErp.ContadorGeneral, roles);
            Assert.DoesNotContain(RolesErp.Auditor, roles);
            Assert.DoesNotContain(RolesErp.Gerencia, roles);
            Assert.DoesNotContain(RolesErp.Administrador, roles);
        }
    }

    [Fact]
    public async Task AlcanceSucursal_Y_SqlServerRetryingStrategy_EnAsientoManual()
    {
        // Alcance por sucursal: usuario autorizado solo a Sucursal 1 rechazado en Sucursal 2
        await using (var fx = await Fase4BFixture.CrearInMemoryAsync(permitidas: [1]))
        {
            var exSuc = await Assert.ThrowsAsync<AsientoContableException>(() =>
                fx.Service.CrearManualAsync(new CrearAsientoManualDto
                {
                    TipoOperacionCodigo = "ASIENTO_MANUAL",
                    FechaContable = new DateOnly(2026, 11, 10),
                    MonedaCodigo = "PEN",
                    SucursalId = fx.Sucursal2Id,
                    Glosa = "Sucursal fuera de alcance",
                    Lineas =
                    [
                        new LineaAsientoManualDto { CuentaContableId = fx.Id4212, Debe = 50m, Haber = 0m },
                        new LineaAsientoManualDto { CuentaContableId = fx.Id1041, Debe = 0m, Haber = 50m }
                    ]
                }, UsuarioContador, CancellationToken.None));
            Assert.Equal(TipoErrorAsientoContable.NoAutorizado, exSuc.Tipo);
        }

        // Retrying strategy verification
        var tracker = new Fase4BStrategyTracker();
        await using (var fxSql = await Fase4BFixture.CrearSqliteAsync(tracker))
        {
            await fxSql.Service.CrearManualAsync(new CrearAsientoManualDto
            {
                TipoOperacionCodigo = "ASIENTO_MANUAL",
                FechaContable = new DateOnly(2026, 11, 11),
                MonedaCodigo = "PEN",
                SucursalId = fxSql.Sucursal1Id,
                Glosa = "Dentro de ExecutionStrategy",
                Lineas =
                [
                    new LineaAsientoManualDto { CuentaContableId = fxSql.Id4212, Debe = 25m, Haber = 0m },
                    new LineaAsientoManualDto { CuentaContableId = fxSql.Id1041, Debe = 0m, Haber = 25m }
                ]
            }, UsuarioContador, CancellationToken.None);

            Assert.True(tracker.ExecuteCalls > 0);
        }
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 760) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));
}

file sealed class Fase4BFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection? SqliteConnection { get; }
    public DAAsientoContable DaAsiento { get; }
    public AsientoManualReversionService Service { get; }

    public int Sucursal1Id => 1;
    public int Sucursal2Id => 2;
    public int CentroCostoId => 1;
    public int PeriodoCerradoOctId => 1;
    public int PeriodoAbiertoNovId => 2;

    public int Id1041 => 1;
    public int Id4212 => 2;
    public int Id636 => 3;
    public int Id759 => 4;
    public int Id10SinMovimiento => 5;
    public int IdInhabilitada => 6;

    private Fase4BFixture(ApplicationDbContext db, SqliteConnection? conn, HashSet<int>? permitidas)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase4BStubScope(permitidas);
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        Service = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
    }

    public static async Task<Fase4BFixture> CrearInMemoryAsync(HashSet<int>? permitidas = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase4B_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new Fase4BFixture(new ApplicationDbContext(opts), null, permitidas);
        await fx.SembrarAsync();
        return fx;
    }

    public static async Task<Fase4BFixture> CrearSqliteAsync(Fase4BStrategyTracker? tracker = null, HashSet<int>? permitidas = null)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var builder = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn);
        if (tracker is not null)
        {
            builder.ReplaceService<IExecutionStrategyFactory, Fase4BTestStrategyFactory>();
            builder.AddInterceptors(new Fase4BTransactionGuardInterceptor(tracker));
        }

        var db = new SqliteFase4BDbContext(builder.Options, tracker);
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

        var fx = new Fase4BFixture(db, conn, permitidas);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Moneda.AddRange(
            new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true },
            new Moneda { MonedaCodigo = "USD", Nombre = "Dólar", Simbolo = "$", EsMonedaBase = false, Habilitada = true });

        Db.Sucursal.AddRange(
            new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Sucursal { Id = Sucursal2Id, Codigo = "SUC-02", Nombre = "Sucursal 2", TipoSucursal = "CEDI", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CentroCosto.Add(new CentroCosto { CentroCostoId = CentroCostoId, Codigo = "CC-01", Nombre = "Operaciones" });

        Db.PeriodoContable.AddRange(
            new PeriodoContable { PeriodoContableId = PeriodoCerradoOctId, Anio = 2026, Mes = 10, Estado = EstadoPeriodoContable.Cerrado, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoAbiertoNovId, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.CuentaContable.AddRange(
            new CuentaContable { CuentaContableId = Id1041, Codigo = "1041", Nombre = "Bancos PEN", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id4212, Codigo = "4212", Nombre = "Proveedores", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id636, Codigo = "636", Nombre = "Servicios básicos", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, RequiereCentroCosto = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id759, Codigo = "759", Nombre = "Otros ingresos", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = Id10SinMovimiento, Codigo = "10", Nombre = "Efectivo título", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = false, Estado = "ACTIVA", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new CuentaContable { CuentaContableId = IdInhabilitada, Codigo = "9999", Nombre = "Cuenta inactiva", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, Estado = "INACTIVA", Habilitado = false, FechaCreacion = ahora, RowVersion = rv });

        await Db.SaveChangesAsync();
    }

    public async Task<AsientoContable> SembrarAsientoAutomaticoContabilizadoAsync(string tipoOperacion)
    {
        var ahora = DateTime.UtcNow;
        var asiento = new AsientoContable
        {
            NumeroAsiento = $"AUT-2026-{Guid.NewGuid():N}"[..20],
            FechaContable = new DateOnly(2026, 11, 5),
            TipoOperacionCodigo = tipoOperacion,
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            PeriodoContableId = PeriodoAbiertoNovId,
            SucursalId = Sucursal1Id,
            Glosa = "Asiento automático",
            TotalDebe = 50m,
            TotalHaber = 50m,
            Estado = EstadoAsientoContable.Contabilizado,
            FechaCreacion = ahora,
            CreadoPorUsuarioId = 1,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1],
            Detalles =
            [
                new AsientoContableDetalle { CuentaContableId = Id4212, Debe = 50m, Haber = 0m },
                new AsientoContableDetalle { CuentaContableId = Id1041, Debe = 0m, Haber = 50m }
            ]
        };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        return asiento;
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        if (SqliteConnection is not null)
            await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase4BStubScope(HashSet<int>? permitidas) : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        var global = permitidas is null;
        IReadOnlySet<int> set = permitidas ?? new HashSet<int> { 1, 2 };
        return Task.FromResult(new AlcanceTerritorialUsuario(1, true, false, global, global, set.First(), [], set, set));
    }

    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);
    public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(permitidas is null || permitidas.Contains(sucursalId));
    public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(permitidas is null || permitidas.Contains(sucursalId));
    public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (permitidas is not null && !permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso de consulta en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }
    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (permitidas is not null && !permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso de operación en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }
    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}

file sealed class Fase4BStrategyTracker
{
    private int _depth;
    public int ExecuteCalls { get; set; }
    public bool InsideExecute => Volatile.Read(ref _depth) > 0;
    public void Enter() => Interlocked.Increment(ref _depth);
    public void Exit() => Interlocked.Decrement(ref _depth);
}

file sealed class Fase4BTransactionGuardInterceptor(Fase4BStrategyTracker tracker) : DbTransactionInterceptor
{
    public override InterceptionResult<DbTransaction> TransactionStarting(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
    {
        if (!tracker.InsideExecute)
            throw new InvalidOperationException("The configured execution strategy does not support user-initiated transactions.");
        return base.TransactionStarting(connection, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
    {
        if (!tracker.InsideExecute)
            throw new InvalidOperationException("The configured execution strategy does not support user-initiated transactions.");
        return base.TransactionStartingAsync(connection, eventData, result, cancellationToken);
    }
}

file sealed class Fase4BTestStrategyFactory(ExecutionStrategyDependencies dependencies) : IExecutionStrategyFactory
{
    public IExecutionStrategy Create()
    {
        var tracker = (dependencies.CurrentContext.Context as SqliteFase4BDbContext)?.Tracker;
        return new Fase4BTestExecutionStrategy(dependencies, tracker);
    }
}

file sealed class Fase4BTestExecutionStrategy(ExecutionStrategyDependencies dependencies, Fase4BStrategyTracker? tracker)
    : ExecutionStrategy(dependencies, maxRetryCount: 3, maxRetryDelay: TimeSpan.FromMilliseconds(10))
{
    protected override bool ShouldRetryOn(Exception exception) => false;

    public override TResult Execute<TState, TResult>(TState state, Func<DbContext, TState, TResult> operation, Func<DbContext, TState, ExecutionResult<TResult>>? verifySucceeded)
    {
        if (tracker is not null) { tracker.ExecuteCalls++; tracker.Enter(); }
        try { return base.Execute(state, operation, verifySucceeded); }
        finally { tracker?.Exit(); }
    }

    public override async Task<TResult> ExecuteAsync<TState, TResult>(TState state, Func<DbContext, TState, CancellationToken, Task<TResult>> operation, Func<DbContext, TState, CancellationToken, Task<ExecutionResult<TResult>>>? verifySucceeded, CancellationToken cancellationToken = default)
    {
        if (tracker is not null) { tracker.ExecuteCalls++; tracker.Enter(); }
        try { return await base.ExecuteAsync(state, operation, verifySucceeded, cancellationToken); }
        finally { tracker?.Exit(); }
    }
}

file sealed class SqliteFase4BDbContext(DbContextOptions<ApplicationDbContext> options, Fase4BStrategyTracker? tracker = null)
    : ApplicationDbContext(options)
{
    public Fase4BStrategyTracker? Tracker { get; } = tracker;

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
