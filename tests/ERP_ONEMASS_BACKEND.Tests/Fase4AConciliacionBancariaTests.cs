using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Tesoreria;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase4AConciliacionBancariaTests
{
    private const int UsuarioContador = 501;
    private const int UsuarioEjecutor = 502;
    private const string NumeroCuenta1Real = "191-99887766-0-44";
    private const string NumeroCuenta2Real = "0011-0455-0200334455";
    private const string CciCuenta1Real = "00219100998877664412";

    [Fact]
    public async Task CrearConciliacion_Y_PrevenirDuplicadoActivo_InMemoryYSqlite()
    {
        // InMemory
        await using (var fx = await Fase4AFixture.CrearInMemoryAsync())
        {
            var creada = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
            {
                CuentaBancariaId = fx.Cuenta1Id,
                Anio = 2026,
                Mes = 12,
                SaldoInicialBanco = 1000m,
                SaldoFinalExtracto = 1150m,
                Observacion = "Conciliación diciembre"
            }, UsuarioContador, CancellationToken.None);

            Assert.StartsWith("CONC-202612-", creada.Codigo);
            Assert.Equal("Borrador", creada.Estado);
            Assert.Equal("****0-44", creada.NumeroCuentaEnmascarado);

            var exDup = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
                fx.Service.CrearAsync(new CrearConciliacionBancariaDto
                {
                    CuentaBancariaId = fx.Cuenta1Id,
                    Anio = 2026,
                    Mes = 12,
                    SaldoInicialBanco = 1000m,
                    SaldoFinalExtracto = 1150m
                }, UsuarioContador, CancellationToken.None));

            Assert.Equal(TipoErrorTesoreria.Conflicto, exDup.Tipo);

            // Mes diferente para la misma cuenta sí permitido
            var otroMes = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
            {
                CuentaBancariaId = fx.Cuenta1Id,
                Anio = 2027,
                Mes = 1,
                SaldoInicialBanco = 1150m,
                SaldoFinalExtracto = 1150m
            }, UsuarioContador, CancellationToken.None);
            Assert.Equal(2027, otroMes.Anio);
            Assert.Equal(1, otroMes.Mes);
        }

        // SQLite relacional: también valida el índice único filtrado UX_ConciliacionBancaria_Cuenta_Anio_Mes
        var tracker = new Fase4AStrategyTracker();
        await using (var fxSql = await Fase4AFixture.CrearSqliteAsync(tracker))
        {
            var creada = await fxSql.Service.CrearAsync(new CrearConciliacionBancariaDto
            {
                CuentaBancariaId = fxSql.Cuenta1Id,
                Anio = 2026,
                Mes = 12,
                SaldoInicialBanco = 0m,
                SaldoFinalExtracto = 350m
            }, UsuarioContador, CancellationToken.None);

            Assert.True(tracker.ExecuteCalls > 0);
            Assert.Equal("Borrador", creada.Estado);

            var exSql = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
                fxSql.Service.CrearAsync(new CrearConciliacionBancariaDto
                {
                    CuentaBancariaId = fxSql.Cuenta1Id,
                    Anio = 2026,
                    Mes = 12,
                    SaldoInicialBanco = 0m,
                    SaldoFinalExtracto = 350m
                }, UsuarioContador, CancellationToken.None));
            Assert.Equal(TipoErrorTesoreria.Conflicto, exSql.Tipo);
        }
    }

    [Fact]
    public async Task ImportarCsvYRegistrarJson_ValidaCamposYRechazaLineasInvalidas()
    {
        await using var fx = await Fase4AFixture.CrearInMemoryAsync();
        var conc = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = fx.Cuenta1Id,
            Anio = 2026,
            Mes = 12,
            SaldoInicialBanco = 0m,
            SaldoFinalExtracto = 350m
        }, UsuarioContador, CancellationToken.None);

        // JSON válido
        var trasJson = await fx.Service.RegistrarLineasJsonAsync(conc.ConciliacionBancariaId,
            new RegistrarLineasExtractoDto
            {
                Lineas =
                [
                    new LineaExtractoEntradaDto
                    {
                        Fecha = new DateOnly(2026, 12, 2),
                        Referencia = " OP-00101 ",
                        Descripcion = "Transferencia cliente",
                        Cargo = 0m,
                        Abono = 500m
                    }
                ]
            }, UsuarioContador, CancellationToken.None);

        Assert.Equal("EnProceso", trasJson.Estado);
        Assert.Single(trasJson.Lineas);
        Assert.Equal("OP00101", trasJson.Lineas[0].ReferenciaNormalizada);

        // CSV válido (comillas, punto y coma, formato dd/MM/yyyy)
        var csvValido = """
            Fecha;Referencia;Descripcion;Cargo;Abono
            05/12/2026;COM-009;"Comisión mantenimiento; banco";150.00;
            """;
        var trasCsv = await fx.Service.ImportarLineasCsvAsync(conc.ConciliacionBancariaId,
            new ImportarExtractoCsvDto { ContenidoCsv = csvValido, TieneEncabezado = true },
            UsuarioEjecutor, CancellationToken.None);

        Assert.Equal(2, trasCsv.Lineas.Count);
        Assert.Equal(150.00m, trasCsv.Lineas[1].Cargo);
        Assert.Equal(0m, trasCsv.Lineas[1].Abono);
        Assert.Equal(500.00m, trasCsv.TotalAbonosExtracto);
        Assert.Equal(150.00m, trasCsv.TotalCargosExtracto);
        Assert.Equal(350.00m, trasCsv.SaldoExtractoCalculado);

        // CSV inválido: ambos Cargo y Abono > 0
        var csvAmbos = """
            Fecha,Referencia,Descripcion,Cargo,Abono
            2026-12-06,REF-1,Error doble monto,10.00,20.00
            """;
        var exAmbos = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.ImportarLineasCsvAsync(conc.ConciliacionBancariaId,
                new ImportarExtractoCsvDto { ContenidoCsv = csvAmbos }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exAmbos.Tipo);

        // CSV inválido: encabezado incorrecto
        var csvHeaderMalo = """
            Date,Ref,Desc,Debit,Credit
            2026-12-06,REF-1,Desc,10,0
            """;
        var exHeader = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.ImportarLineasCsvAsync(conc.ConciliacionBancariaId,
                new ImportarExtractoCsvDto { ContenidoCsv = csvHeaderMalo }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.DatosInvalidos, exHeader.Tipo);
    }

    [Fact]
    public async Task EmparejamientoAutomatico_PorMontoExactoReferenciaNormalizadaYToleranciaConfigurable()
    {
        await using var fx = await Fase4AFixture.CrearSqliteAsync();

        var movEnTolerancia = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 12, 3), cargo: 0m, abono: 420.50m, referencia: " op - 00123 ", descripcion: "Abono cliente A");
        var movFueraToleranciaInicial = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 12, 10), cargo: 75.20m, abono: 0m, referencia: "CH-8899", descripcion: "Pago servicio");
        var movMontoDistinto = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 12, 12), cargo: 99.00m, abono: 0m, referencia: "COM-77", descripcion: "Comisión distinta");

        var conc = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = fx.Cuenta1Id,
            Anio = 2026,
            Mes = 12,
            SaldoInicialBanco = 0m,
            SaldoFinalExtracto = 420.50m - 75.20m - 100.00m
        }, UsuarioContador, CancellationToken.None);

        await fx.Service.RegistrarLineasJsonAsync(conc.ConciliacionBancariaId, new RegistrarLineasExtractoDto
        {
            Lineas =
            [
                new LineaExtractoEntradaDto { Fecha = new DateOnly(2026, 12, 5), Referencia = "OP00123", Descripcion = "Depósito exacto +2 días", Cargo = 0m, Abono = 420.50m },
                new LineaExtractoEntradaDto { Fecha = new DateOnly(2026, 12, 16), Referencia = "ch 8899", Descripcion = "Cheque cobrado +6 días", Cargo = 75.20m, Abono = 0m },
                new LineaExtractoEntradaDto { Fecha = new DateOnly(2026, 12, 12), Referencia = "COM-77", Descripcion = "Monto distinto", Cargo = 100.00m, Abono = 0m }
            ]
        }, UsuarioContador, CancellationToken.None);

        // Con tolerancia = 3 días: solo empareja línea 1 (+2 días); línea 2 (+6 días) y línea 3 (monto distinto) siguen Pendiente
        var auto1 = await fx.Service.EmparejarAutomaticoAsync(
            conc.ConciliacionBancariaId, new EmparejarAutomaticoDto { ToleranciaDias = 3 }, UsuarioEjecutor, CancellationToken.None);

        Assert.Equal(3, auto1.LineasEvaluadas);
        Assert.Equal(1, auto1.LineasEmparejadas);
        Assert.Equal(2, auto1.LineasPendientesRestantes);

        var l1 = auto1.Conciliacion.Lineas[0];
        var l2 = auto1.Conciliacion.Lineas[1];
        var l3 = auto1.Conciliacion.Lineas[2];
        Assert.Equal("Conciliada", l1.Estado);
        Assert.Equal(movEnTolerancia.MovimientoBancarioId, l1.MovimientoBancarioId);
        Assert.False(l1.EsEmparejamientoManual);
        Assert.Equal("Pendiente", l2.Estado);
        Assert.Equal("Pendiente", l3.Estado);

        Assert.True((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == movEnTolerancia.MovimientoBancarioId)).Conciliado);
        Assert.False((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == movFueraToleranciaInicial.MovimientoBancarioId)).Conciliado);

        // Aumentando tolerancia a 6 días: ahora sí empareja línea 2; línea 3 sigue pendiente por monto distinto
        var auto2 = await fx.Service.EmparejarAutomaticoAsync(
            conc.ConciliacionBancariaId, new EmparejarAutomaticoDto { ToleranciaDias = 6 }, UsuarioEjecutor, CancellationToken.None);

        Assert.Equal(2, auto2.LineasEvaluadas);
        Assert.Equal(1, auto2.LineasEmparejadas);
        Assert.Equal(1, auto2.LineasPendientesRestantes);
        Assert.True((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == movFueraToleranciaInicial.MovimientoBancarioId)).Conciliado);
        Assert.False((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == movMontoDistinto.MovimientoBancarioId)).Conciliado);
    }

    [Fact]
    public async Task EmparejarManual_Desemparejar_YSincronizarMovimientoBancarioConciliado()
    {
        await using var fx = await Fase4AFixture.CrearSqliteAsync();

        var mov1 = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 12, 4), cargo: 0m, abono: 300.00m, referencia: "DEP-LIB-1", descripcion: "Depósito en libros");
        var movOtraCuenta = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta2Id, new DateOnly(2026, 12, 4), cargo: 0m, abono: 300.00m, referencia: "DEP-LIB-2", descripcion: "Otra cuenta");
        var movOtroMonto = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 12, 8), cargo: 0m, abono: 250.00m, referencia: "DEP-LIB-3", descripcion: "Monto distinto");

        var conc = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = fx.Cuenta1Id,
            Anio = 2026,
            Mes = 12,
            SaldoInicialBanco = 0m,
            SaldoFinalExtracto = 300.00m
        }, UsuarioContador, CancellationToken.None);

        var conLineas = await fx.Service.RegistrarLineasJsonAsync(conc.ConciliacionBancariaId, new RegistrarLineasExtractoDto
        {
            Lineas =
            [
                new LineaExtractoEntradaDto { Fecha = new DateOnly(2026, 12, 10), Referencia = "BANCO-998", Descripcion = "Abono glosa banco", Cargo = 0m, Abono = 300.00m }
            ]
        }, UsuarioContador, CancellationToken.None);
        var lineaId = conLineas.Lineas[0].ExtractoBancarioLineaId;

        // Rechaza otra cuenta bancaria
        var exCuenta = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.EmparejarManualAsync(conc.ConciliacionBancariaId, lineaId,
                new EmparejarManualLineaDto { MovimientoBancarioId = movOtraCuenta.MovimientoBancarioId }, UsuarioEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exCuenta.Tipo);

        // Rechaza monto distinto
        var exMonto = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.EmparejarManualAsync(conc.ConciliacionBancariaId, lineaId,
                new EmparejarManualLineaDto { MovimientoBancarioId = movOtroMonto.MovimientoBancarioId }, UsuarioEjecutor, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.NoProcesable, exMonto.Tipo);

        // Emparejar manual correcto -> sincroniza Conciliado = true
        var emparejado = await fx.Service.EmparejarManualAsync(conc.ConciliacionBancariaId, lineaId,
            new EmparejarManualLineaDto { MovimientoBancarioId = mov1.MovimientoBancarioId }, UsuarioEjecutor, CancellationToken.None);

        Assert.Equal("Conciliada", emparejado.Lineas[0].Estado);
        Assert.True(emparejado.Lineas[0].EsEmparejamientoManual);
        Assert.Equal(mov1.MovimientoBancarioId, emparejado.Lineas[0].MovimientoBancarioId);
        Assert.True((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == mov1.MovimientoBancarioId)).Conciliado);

        // Desemparejar manual -> sincroniza Conciliado = false y pasa línea a Pendiente
        var desemparejado = await fx.Service.DesemparejarAsync(
            conc.ConciliacionBancariaId, lineaId, UsuarioContador, CancellationToken.None);

        Assert.Equal("Pendiente", desemparejado.Lineas[0].Estado);
        Assert.Null(desemparejado.Lineas[0].MovimientoBancarioId);
        Assert.False(desemparejado.Lineas[0].EsEmparejamientoManual);
        Assert.False((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == mov1.MovimientoBancarioId)).Conciliado);

        // Consulta de partidas pendientes muestra ambos lados pendientes
        var pendientes = await fx.Service.ObtenerPartidasPendientesAsync(conc.ConciliacionBancariaId, CancellationToken.None);
        Assert.Single(pendientes.LineasExtractoPendientes);
        Assert.Equal(2, pendientes.MovimientosLibrosEnTransito.Count); // mov1 (300) y movOtroMonto (250)
        Assert.Equal(550.00m, pendientes.AbonosLibrosEnTransito);
        Assert.Equal(300.00m, pendientes.AbonosBancoNoRegistrados);
        Assert.Equal("****0-44", pendientes.NumeroCuentaEnmascarado);

        // Re-emparejar funciona y actualiza Conciliado = true nuevamente
        var reemparejado = await fx.Service.EmparejarManualAsync(conc.ConciliacionBancariaId, lineaId,
            new EmparejarManualLineaDto { MovimientoBancarioId = mov1.MovimientoBancarioId }, UsuarioContador, CancellationToken.None);
        Assert.Equal("Conciliada", reemparejado.Lineas[0].Estado);
        Assert.True((await fx.Db.MovimientoBancario.AsNoTracking().FirstAsync(m => m.MovimientoBancarioId == mov1.MovimientoBancarioId)).Conciliado);
    }

    [Fact]
    public async Task Cierre_ConcurrenciaOptimistaRowVersion_Y_BloqueoModificacionesPostCierre()
    {
        await using var fx = await Fase4AFixture.CrearInMemoryAsync();

        var mov = await fx.AgregarMovimientoBancarioAsync(
            fx.Cuenta1Id, new DateOnly(2026, 12, 2), cargo: 0m, abono: 1000m, referencia: "DEP-1000", descripcion: "Ingreso");

        var creada = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = fx.Cuenta1Id,
            Anio = 2026,
            Mes = 12,
            SaldoInicialBanco = 0m,
            SaldoFinalExtracto = 1000m
        }, UsuarioContador, CancellationToken.None);
        var rvObsoleto = creada.RowVersion;

        var conLineas = await fx.Service.RegistrarLineasJsonAsync(creada.ConciliacionBancariaId, new RegistrarLineasExtractoDto
        {
            Lineas = [new LineaExtractoEntradaDto { Fecha = new DateOnly(2026, 12, 2), Referencia = "DEP-1000", Descripcion = "Ingreso banco", Cargo = 0m, Abono = 1000m }]
        }, UsuarioContador, CancellationToken.None);
        Assert.NotEqual(rvObsoleto, conLineas.RowVersion);

        // RowVersion obsoleto al intentar cerrar -> Conflicto 409
        var exRv = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.CerrarAsync(creada.ConciliacionBancariaId,
                new CerrarConciliacionBancariaDto { RowVersion = rvObsoleto }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exRv.Tipo);

        // Emparejar antes de cerrar
        var auto = await fx.Service.EmparejarAutomaticoAsync(
            creada.ConciliacionBancariaId, new EmparejarAutomaticoDto { ToleranciaDias = 3 }, UsuarioContador, CancellationToken.None);
        var lineaId = auto.Conciliacion.Lineas[0].ExtractoBancarioLineaId;

        // Cierre válido con RowVersion vigente
        var cerrada = await fx.Service.CerrarAsync(
            creada.ConciliacionBancariaId,
            new CerrarConciliacionBancariaDto { RowVersion = auto.Conciliacion.RowVersion, Observacion = "Cierre aprobado" },
            UsuarioContador,
            CancellationToken.None);

        Assert.Equal("Cerrada", cerrada.Estado);
        Assert.Equal(UsuarioContador, cerrada.CerradoPorUsuarioId);
        Assert.NotNull(cerrada.FechaCierreUtc);
        Assert.Equal(0m, cerrada.Diferencia);
        Assert.Equal(0m, cerrada.DiferenciaConciliada);

        // Bloqueo total de modificaciones posteriores al cierre
        var exJson = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.RegistrarLineasJsonAsync(creada.ConciliacionBancariaId, new RegistrarLineasExtractoDto
            {
                Lineas = [new LineaExtractoEntradaDto { Fecha = new DateOnly(2026, 12, 10), Referencia = "X", Descripcion = "X", Cargo = 10m, Abono = 0m }]
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exJson.Tipo);

        var exCsv = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.ImportarLineasCsvAsync(creada.ConciliacionBancariaId,
                new ImportarExtractoCsvDto { ContenidoCsv = "Fecha,Referencia,Descripcion,Cargo,Abono\n2026-12-10,X,Desc,10,0" },
                UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exCsv.Tipo);

        var exAuto = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.EmparejarAutomaticoAsync(creada.ConciliacionBancariaId, new EmparejarAutomaticoDto(), UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exAuto.Tipo);

        var exManual = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.EmparejarManualAsync(creada.ConciliacionBancariaId, lineaId,
                new EmparejarManualLineaDto { MovimientoBancarioId = mov.MovimientoBancarioId }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exManual.Tipo);

        var exDesemp = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.DesemparejarAsync(creada.ConciliacionBancariaId, lineaId, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exDesemp.Tipo);

        var exReCierre = await Assert.ThrowsAsync<TesoreriaOperacionException>(() =>
            fx.Service.CerrarAsync(creada.ConciliacionBancariaId,
                new CerrarConciliacionBancariaDto { RowVersion = cerrada.RowVersion }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorTesoreria.Conflicto, exReCierre.Tipo);
    }

    [Fact]
    public async Task DtosRespuesta_EnmascaranCuentaComoCuatroAsteriscos_Y_NoExponenNumeroCompletoNiCci()
    {
        await using var fx = await Fase4AFixture.CrearInMemoryAsync();

        var creada = await fx.Service.CrearAsync(new CrearConciliacionBancariaDto
        {
            CuentaBancariaId = fx.Cuenta1Id,
            Anio = 2026,
            Mes = 12,
            SaldoInicialBanco = 0m,
            SaldoFinalExtracto = 100m
        }, UsuarioContador, CancellationToken.None);

        var lista = await fx.Service.ListarAsync(fx.Cuenta1Id, 2026, 12, null, CancellationToken.None);
        var pendientes = await fx.Service.ObtenerPartidasPendientesAsync(creada.ConciliacionBancariaId, CancellationToken.None);

        var jsonCombinado = JsonSerializer.Serialize(new { creada, lista, pendientes });
        Assert.Contains("****0-44", jsonCombinado);
        Assert.DoesNotContain(NumeroCuenta1Real, jsonCombinado);
        Assert.DoesNotContain(CciCuenta1Real, jsonCombinado);

        // Ningún request DTO debe aceptar actor/usuario/sucursal/auditoría
        var requestTypes = new[]
        {
            typeof(CrearConciliacionBancariaDto),
            typeof(RegistrarLineasExtractoDto),
            typeof(ImportarExtractoCsvDto),
            typeof(EmparejarAutomaticoDto),
            typeof(EmparejarManualLineaDto),
            typeof(CerrarConciliacionBancariaDto)
        };
        var prohibidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UsuarioId", "CreadoPorUsuarioId", "ModificadoPorUsuarioId", "CerradoPorUsuarioId", "SucursalId"
        };
        foreach (var rt in requestTypes)
        {
            Assert.Empty(rt.GetProperties().Select(p => p.Name).Intersect(prohibidos, StringComparer.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task SqlServerRetryingStrategy_EjecutaEscriturasDentroDeCreateExecutionStrategy()
    {
        await using var conn = new Fase4AStrategyConnection();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(conn, sql => sql.EnableRetryOnFailure())
            .Options;
        await using var db = new ApplicationDbContext(options);

        // Verifica que una transacción manual fuera de ExecutionStrategy falla en SQL Server con EnableRetryOnFailure
        await using var manualTx = await db.Database.BeginTransactionAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.ConciliacionBancaria.AnyAsync());
        await manualTx.DisposeAsync();

        // Verifica que ConciliacionBancariaService delega transacciones en ExecutionStrategy (inicia tx dentro de ExecuteAsync y llega a CreateDbCommand sin InvalidOperationException)
        var servicio = new ConciliacionBancariaService(db, new Fase4AStubScope());
        await Assert.ThrowsAsync<Fase4ACommandReachedException>(() =>
            servicio.CerrarAsync(1, new CerrarConciliacionBancariaDto
            {
                RowVersion = Convert.ToBase64String([1, 0, 0, 0, 0, 0, 0, 1])
            }, UsuarioContador, CancellationToken.None));
    }

    [Fact]
    public void Seguridad_RbacFase4A_AdminErpBloqueado_AuditoresSoloLectura_Y_ContabilidadTesoreriaPermitidos()
    {
        var admin = UsuarioConRol(RolesErp.Administrador);
        var auditor = UsuarioConRol(RolesErp.Auditor);
        var gerencia = UsuarioConRol(RolesErp.Gerencia);
        var contador = UsuarioConRol("CONTADOR");
        var contadorGral = UsuarioConRol(RolesErp.ContadorGeneral);
        var ejecutor = UsuarioConRol("EJECUTOR_TESORERIA");
        var analistaIng = UsuarioConRol(RolesErp.AnalistaIngresos);
        var cajero = UsuarioConRol(RolesErp.CajeroTesoreria);
        var pruebas = UsuarioConRol(RolesErp.AccesoGeneralPruebas);

        var rutasPost = new[]
        {
            "/api/conciliaciones-bancarias",
            "/api/conciliaciones-bancarias/1/lineas",
            "/api/conciliaciones-bancarias/1/importar-csv",
            "/api/conciliaciones-bancarias/1/importar-csv-archivo",
            "/api/conciliaciones-bancarias/1/emparejar-automatico",
            "/api/conciliaciones-bancarias/1/lineas/2/emparejar",
            "/api/conciliaciones-bancarias/1/lineas/2/desemparejar",
            "/api/conciliaciones-bancarias/1/cerrar"
        };
        var rutasGet = new[]
        {
            "/api/conciliaciones-bancarias",
            "/api/conciliaciones-bancarias/1",
            "/api/conciliaciones-bancarias/1/partidas-pendientes"
        };

        // ADMIN_ERP bloqueado completamente
        foreach (var r in rutasGet)
            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", admin));
        foreach (var r in rutasPost)
            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "POST", admin));

        // Otros roles operativos no autorizados en conciliación bloqueados
        foreach (var rolBloq in new[] { analistaIng, cajero })
        {
            foreach (var r in rutasGet)
                Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", rolBloq));
            foreach (var r in rutasPost)
                Assert.False(AccesoModulosApi.Permitido(new PathString(r), "POST", rolBloq));
        }

        // AUDITOR y GERENCIA: solo lectura
        foreach (var sup in new[] { auditor, gerencia })
        {
            foreach (var r in rutasGet)
                Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", sup));
            foreach (var r in rutasPost)
                Assert.False(AccesoModulosApi.Permitido(new PathString(r), "POST", sup));
        }

        // CONTADOR, CONTADOR_GENERAL, EJECUTOR_TESORERIA: lectura y escritura
        foreach (var op in new[] { contador, contadorGral, ejecutor })
        {
            foreach (var r in rutasGet)
                Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", op));
            foreach (var r in rutasPost)
                Assert.True(AccesoModulosApi.Permitido(new PathString(r), "POST", op));
        }

        // ACCESO_GENERAL_PRUEBAS solo permitido cuando entornoPruebas == true
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/conciliaciones-bancarias"), "POST", pruebas, entornoPruebas: false));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/conciliaciones-bancarias"), "POST", pruebas, entornoPruebas: true));

        // Atributos [Authorize] en ConciliacionesBancariasController coherentes y sin ADMIN_ERP
        var metodosHttp = typeof(ConciliacionesBancariasController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any())
            .ToList();

        Assert.NotEmpty(metodosHttp);
        foreach (var m in metodosHttp)
        {
            var auth = m.GetCustomAttribute<AuthorizeAttribute>(inherit: true);
            Assert.NotNull(auth);
            Assert.False(string.IsNullOrWhiteSpace(auth!.Roles));
            Assert.DoesNotContain(RolesErp.Administrador, auth.Roles!.Split(',', StringSplitOptions.TrimEntries));

            var esGet = m.GetCustomAttribute<HttpGetAttribute>(inherit: true) is not null;
            if (esGet)
            {
                Assert.Contains(RolesErp.Auditor, auth.Roles);
                Assert.Contains(RolesErp.Gerencia, auth.Roles);
            }
            else
            {
                Assert.DoesNotContain(RolesErp.Auditor, auth.Roles);
                Assert.DoesNotContain(RolesErp.Gerencia, auth.Roles);
            }
            Assert.Contains("CONTADOR", auth.Roles);
            Assert.Contains(RolesErp.ContadorGeneral, auth.Roles);
            Assert.Contains("EJECUTOR_TESORERIA", auth.Roles);
        }
    }

    [Fact]
    public void MigracionFase4A_SoloAgregaTablasEIndicesDeConciliacionSinCambiosDestructivos()
    {
        var migracion = new Fase4AConciliacionBancaria();
        var crearTablas = migracion.UpOperations.OfType<CreateTableOperation>().Select(t => t.Name).ToList();
        Assert.Equal(["ConciliacionBancaria", "ExtractoBancarioLinea"], crearTablas);
        Assert.Empty(migracion.UpOperations.OfType<DropTableOperation>());
        Assert.Empty(migracion.UpOperations.OfType<DropColumnOperation>());
        Assert.Empty(migracion.UpOperations.OfType<AlterColumnOperation>());

        foreach (var fk in migracion.UpOperations.OfType<CreateTableOperation>().SelectMany(t => t.ForeignKeys))
        {
            Assert.Equal(ReferentialAction.Restrict, fk.OnDelete);
        }
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 750) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));
}

file sealed class Fase4AFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection? SqliteConnection { get; }
    public ConciliacionBancariaService Service { get; }
    public int Cuenta1Id => 1;
    public int Cuenta2Id => 2;
    public int Sucursal1Id => 1;
    private int _movSeq;

    private Fase4AFixture(ApplicationDbContext db, SqliteConnection? conn)
    {
        Db = db;
        SqliteConnection = conn;
        Service = new ConciliacionBancariaService(db, new Fase4AStubScope());
    }

    public static async Task<Fase4AFixture> CrearInMemoryAsync()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase4A_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new Fase4AFixture(new ApplicationDbContext(opts), null);
        await fx.SembrarAsync();
        return fx;
    }

    public static async Task<Fase4AFixture> CrearSqliteAsync(Fase4AStrategyTracker? tracker = null)
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var builder = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn);
        if (tracker is not null)
        {
            builder.ReplaceService<IExecutionStrategyFactory, Fase4ATestStrategyFactory>();
            builder.AddInterceptors(new Fase4ATransactionGuardInterceptor(tracker));
        }

        var db = new SqliteFase4ADbContext(builder.Options, tracker);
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

        var fx = new Fase4AFixture(db, conn);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.Add(new Sucursal
        {
            Id = Sucursal1Id,
            Codigo = "SUC-01",
            Nombre = "Sucursal Principal",
            TipoSucursal = "TIENDA",
            Activo = true,
            Habilitado = true,
            FechaCreacion = ahora,
            RowVersion = rv
        });

        var cta1041 = new CuentaContable
        {
            CuentaContableId = 1,
            Codigo = "1041",
            Nombre = "Cuenta Corriente PEN",
            NaturalezaCodigo = "DEUDORA",
            PermiteMovimiento = true,
            Estado = "ACTIVA",
            Habilitado = true,
            FechaCreacion = ahora,
            RowVersion = rv
        };
        var cta1042 = new CuentaContable
        {
            CuentaContableId = 2,
            Codigo = "1042",
            Nombre = "Cuenta Corriente Aux",
            NaturalezaCodigo = "DEUDORA",
            PermiteMovimiento = true,
            Estado = "ACTIVA",
            Habilitado = true,
            FechaCreacion = ahora,
            RowVersion = rv
        };
        Db.CuentaContable.AddRange(cta1041, cta1042);

        Db.EntidadBancaria.Add(new EntidadBancaria
        {
            EntidadBancariaId = 1,
            Codigo = "BCP",
            Nombre = "Banco de Crédito del Perú",
            CodigoSbs = "0002",
            FechaCreacion = ahora,
            Habilitado = true,
            RowVersion = rv
        });

        Db.CuentaBancaria.AddRange(
            new CuentaBancaria
            {
                CuentaBancariaId = Cuenta1Id,
                EntidadBancariaId = 1,
                MonedaCodigo = "PEN",
                NumeroCuenta = "191-99887766-0-44",
                CodigoCuentaInterbancario = "00219100998877664412",
                Titular = "MASS S.A.",
                TipoCuentaCodigo = "CORRIENTE",
                LimiteOperacion = 50000m,
                PermitePagos = true,
                CuentaContableId = 1,
                FechaCreacion = ahora,
                Habilitado = true,
                RowVersion = rv
            },
            new CuentaBancaria
            {
                CuentaBancariaId = Cuenta2Id,
                EntidadBancariaId = 1,
                MonedaCodigo = "PEN",
                NumeroCuenta = "0011-0455-0200334455",
                CodigoCuentaInterbancario = "01145500020033445500",
                Titular = "MASS S.A.",
                TipoCuentaCodigo = "CORRIENTE",
                LimiteOperacion = 50000m,
                PermitePagos = true,
                CuentaContableId = 2,
                FechaCreacion = ahora,
                Habilitado = true,
                RowVersion = rv
            });

        await Db.SaveChangesAsync();
    }

    public async Task<MovimientoBancario> AgregarMovimientoBancarioAsync(
        int cuentaBancariaId,
        DateOnly fecha,
        decimal cargo,
        decimal abono,
        string referencia,
        string descripcion)
    {
        var seq = ++_movSeq;
        var mov = new MovimientoBancario
        {
            Codigo = $"MOVB-T4A-{seq:D6}",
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
            DocumentoOrigenTipo = "TEST_FASE4A",
            DocumentoOrigenId = seq,
            Estado = EstadoMovimientoBancario.Confirmado,
            Conciliado = false,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = 1,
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

file sealed class Fase4AStubScope : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlySet<int> set = new HashSet<int> { 1 };
        return Task.FromResult(new AlcanceTerritorialUsuario(1, true, false, true, true, 1, [], set, set));
    }

    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);

    public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}

file sealed class Fase4AStrategyTracker
{
    private int _depth;
    public int ExecuteCalls { get; set; }
    public bool InsideExecute => Volatile.Read(ref _depth) > 0;
    public void Enter() => Interlocked.Increment(ref _depth);
    public void Exit() => Interlocked.Decrement(ref _depth);
}

file sealed class Fase4ATransactionGuardInterceptor(Fase4AStrategyTracker tracker) : DbTransactionInterceptor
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

file sealed class Fase4ATestStrategyFactory(ExecutionStrategyDependencies dependencies) : IExecutionStrategyFactory
{
    public IExecutionStrategy Create()
    {
        var tracker = (dependencies.CurrentContext.Context as SqliteFase4ADbContext)?.Tracker;
        return new Fase4ATestExecutionStrategy(dependencies, tracker);
    }
}

file sealed class Fase4ATestExecutionStrategy(ExecutionStrategyDependencies dependencies, Fase4AStrategyTracker? tracker)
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

file sealed class SqliteFase4ADbContext(DbContextOptions<ApplicationDbContext> options, Fase4AStrategyTracker? tracker = null)
    : ApplicationDbContext(options)
{
    public Fase4AStrategyTracker? Tracker { get; } = tracker;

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

file sealed class Fase4AStrategyConnection : DbConnection
{
    private ConnectionState _state;
    [AllowNull] public override string ConnectionString { get; set; } = string.Empty;
    public override string Database => "Fase4AStrategyTest";
    public override string DataSource => "Fase4AStrategyTest";
    public override string ServerVersion => "16.0";
    public override ConnectionState State => _state;
    public override void ChangeDatabase(string databaseName) { }
    public override void Close() => _state = ConnectionState.Closed;
    public override void Open() => _state = ConnectionState.Open;
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new Fase4AStrategyTx(this, isolationLevel);
    protected override DbCommand CreateDbCommand() => throw new Fase4ACommandReachedException();
}

file sealed class Fase4AStrategyTx(DbConnection conn, IsolationLevel level) : DbTransaction
{
    public override IsolationLevel IsolationLevel => level;
    protected override DbConnection DbConnection => conn;
    public override void Commit() { }
    public override void Rollback() { }
}

file sealed class Fase4ACommandReachedException : Exception;
