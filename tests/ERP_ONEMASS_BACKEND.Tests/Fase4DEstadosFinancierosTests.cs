using System.Reflection;
using System.Security.Claims;
using System.Text;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase4DEstadosFinancierosTests
{
    [Fact]
    public async Task EstadoSituacionFinanciera_Cuadrado_ClasificacionPcgeYResultadoEjercicio()
    {
        await using var fx = await Fase4DFixture.CrearInMemoryAsync();

        // Aporte capital: 1041 Debe 10000 / 501 Haber 10000
        await fx.AgregarAsientoAsync("ASI-1", new DateOnly(2026, 11, 1), "ASIENTO_MANUAL", "PEN", 1, "Aporte capital", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 10000m, 0m), (fx.Id501, null, 0m, 10000m)]);

        // Compra PPE 336 (2000) con préstamo LP 451 (2000)
        await fx.AgregarAsientoAsync("ASI-2", new DateOnly(2026, 11, 2), "ASIENTO_MANUAL", "PEN", 1, "Compra equipo", EstadoAsientoContable.Contabilizado,
            [(fx.Id336, null, 2000m, 0m), (fx.Id451, null, 0m, 2000m)]);

        // Depreciación acumulada 395 (contra-cuenta Activo No Corriente -200) -> Gasto 681 (200)
        await fx.AgregarAsientoAsync("ASI-3", new DateOnly(2026, 11, 3), "AJUSTE_CONTABLE", "PEN", 1, "Depreciación", EstadoAsientoContable.Contabilizado,
            [(fx.Id681, null, 200m, 0m), (fx.Id395, null, 0m, 200m)]);

        // Anticipo proveedor 422 (500) pagado desde 1041 (500) -> 422 va a Activo Corriente por excepción PCGE
        await fx.AgregarAsientoAsync("ASI-4", new DateOnly(2026, 11, 4), "EGRESO_TESORERIA", "PEN", 1, "Anticipo", EstadoAsientoContable.Contabilizado,
            [(fx.Id422, null, 500m, 0m), (fx.Id1041, null, 0m, 500m)]);

        // Venta 1212 (1500) / 7011 (1500) -> Resultado del ejercicio neto = 1500 - 200 = 1300
        await fx.AgregarAsientoAsync("ASI-5", new DateOnly(2026, 11, 5), "VENTA_MERCADERIA", "PEN", 1, "Venta", EstadoAsientoContable.Contabilizado,
            [(fx.Id1212, null, 1500m, 0m), (fx.Id7011, null, 0m, 1500m)]);

        // Cuenta de orden 011 no debe afectar el ESF
        await fx.AgregarAsientoAsync("ASI-ORD", new DateOnly(2026, 11, 6), "ASIENTO_MANUAL", "PEN", 1, "Orden", EstadoAsientoContable.Contabilizado,
            [(fx.Id011, null, 999m, 0m), (fx.Id011, null, 0m, 999m)]);

        var esf = await fx.Service.ConsultarEstadoSituacionFinancieraAsync(new EstadoSituacionFinancieraFiltroDto
        {
            FechaCorte = new DateOnly(2026, 11, 30),
            Ejercicio = 2026,
            MonedaCodigo = "PEN"
        });

        Assert.True(esf.Cuadra);
        Assert.Equal(0m, esf.Diferencia);
        Assert.Contains(esf.ActivoCorriente.Lineas, l => l.Codigo == "422" && l.Importe == 500m);
        Assert.Equal(11500m, esf.ActivoCorriente.Subtotal); // 1041(9500) + 422(500) + 1212(1500)
        Assert.Equal(1800m, esf.ActivoNoCorriente.Subtotal); // 336(2000) - 395(200)
        Assert.Equal(13300m, esf.TotalActivo);
        Assert.Equal(0m, esf.PasivoCorriente.Subtotal);
        Assert.Equal(2000m, esf.PasivoNoCorriente.Subtotal); // 451
        Assert.Equal(10000m, esf.Patrimonio.Subtotal); // 501
        Assert.Equal(1300m, esf.ResultadoEjercicio); // 1500 - 200
        Assert.Equal(11300m, esf.TotalPatrimonio);
        Assert.Equal(13300m, esf.TotalPasivoYPatrimonio);
    }

    [Fact]
    public async Task EstadoSituacionFinanciera_DetectaDiferenciaContable()
    {
        await using var fx = await Fase4DFixture.CrearInMemoryAsync();

        await fx.AgregarAsientoAsync("ASI-DESC", new DateOnly(2026, 11, 10), "ASIENTO_MANUAL", "PEN", 1, "Asiento descuadrado", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 500m, 0m), (fx.Id4212, null, 0m, 420m)]);

        var esf = await fx.Service.ConsultarEstadoSituacionFinancieraAsync(new EstadoSituacionFinancieraFiltroDto
        {
            FechaCorte = new DateOnly(2026, 11, 30)
        });

        Assert.False(esf.Cuadra);
        Assert.Equal(80m, esf.Diferencia);
        Assert.Equal(500m, esf.TotalActivo);
        Assert.Equal(420m, esf.TotalPasivoYPatrimonio);
    }

    [Fact]
    public async Task EstadoResultados_ExcluyeNoContabilizados_YAplicaFiltrosSucursalCentroCostoFechasMoneda()
    {
        await using var fx = await Fase4DFixture.CrearInMemoryAsync();

        // Contabilizado PEN Sucursal 1 CC=1
        await fx.AgregarAsientoAsync("VTA-1", new DateOnly(2026, 11, 5), "VENTA_MERCADERIA", "PEN", fx.Sucursal1Id, "Venta 1", EstadoAsientoContable.Contabilizado,
            [(fx.Id1212, null, 1000m, 0m), (fx.Id7011, null, 0m, 1000m)]);
        await fx.AgregarAsientoAsync("CVT-1", new DateOnly(2026, 11, 5), "COSTO_VENTA", "PEN", fx.Sucursal1Id, "Costo 1", EstadoAsientoContable.Contabilizado,
            [(fx.Id6911, null, 400m, 0m), (fx.Id2011, null, 0m, 400m)]);
        await fx.AgregarAsientoAsync("GAS-VTA", new DateOnly(2026, 11, 6), "ASIENTO_MANUAL", "PEN", fx.Sucursal1Id, "Flete venta", EstadoAsientoContable.Contabilizado,
            [(fx.Id631, fx.CentroCosto1Id, 100m, 0m), (fx.Id1041, null, 0m, 100m)]);
        await fx.AgregarAsientoAsync("GAS-ADM", new DateOnly(2026, 11, 7), "ASIENTO_MANUAL", "PEN", fx.Sucursal1Id, "Servicios", EstadoAsientoContable.Contabilizado,
            [(fx.Id636, fx.CentroCosto2Id, 150m, 0m), (fx.Id1041, null, 0m, 150m)]);
        await fx.AgregarAsientoAsync("FIN-INT", new DateOnly(2026, 11, 8), "INGRESO_TESORERIA", "PEN", fx.Sucursal1Id, "Interés", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 50m, 0m), (fx.Id772, null, 0m, 50m)]);
        await fx.AgregarAsientoAsync("FIN-COM", new DateOnly(2026, 11, 9), "COMISION_BANCARIA", "PEN", fx.Sucursal1Id, "Comisión", EstadoAsientoContable.Contabilizado,
            [(fx.Id6391, null, 20m, 0m), (fx.Id1041, null, 0m, 20m)]);

        // Otro mes (diciembre) y otra moneda (USD), más Propuesto/Anulado/Inhabilitado que deben excluirse
        await fx.AgregarAsientoAsync("VTA-DIC", new DateOnly(2026, 12, 1), "VENTA_MERCADERIA", "PEN", fx.Sucursal2Id, "Venta dic", EstadoAsientoContable.Contabilizado,
            [(fx.Id1212, null, 500m, 0m), (fx.Id7011, null, 0m, 500m)]);
        await fx.AgregarAsientoAsync("VTA-USD", new DateOnly(2026, 11, 10), "VENTA_MERCADERIA", "USD", fx.Sucursal1Id, "Venta USD", EstadoAsientoContable.Contabilizado,
            [(fx.Id1212, null, 200m, 0m), (fx.Id7011, null, 0m, 200m)]);
        await fx.AgregarAsientoAsync("PROP-99", new DateOnly(2026, 11, 12), "ASIENTO_MANUAL", "PEN", fx.Sucursal1Id, "No debe sumar", EstadoAsientoContable.Propuesto,
            [(fx.Id1212, null, 9999m, 0m), (fx.Id7011, null, 0m, 9999m)]);
        await fx.AgregarAsientoAsync("ANUL-99", new DateOnly(2026, 11, 13), "ASIENTO_MANUAL", "PEN", fx.Sucursal1Id, "Anulado", EstadoAsientoContable.Anulado,
            [(fx.Id636, fx.CentroCosto1Id, 8888m, 0m), (fx.Id1041, null, 0m, 8888m)]);
        await fx.AgregarAsientoAsync("DEL-99", new DateOnly(2026, 11, 14), "ASIENTO_MANUAL", "PEN", fx.Sucursal1Id, "Inhabilitado", EstadoAsientoContable.Contabilizado,
            [(fx.Id636, fx.CentroCosto1Id, 7777m, 0m), (fx.Id1041, null, 0m, 7777m)], habilitado: false);

        var erNovPen = await fx.Service.ConsultarEstadoResultadosAsync(new EstadoResultadosFiltroDto
        {
            Ejercicio = 2026,
            Periodo = "2026-11",
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN"
        });

        Assert.Equal(1000m, erNovPen.IngresosOperacionales);
        Assert.Equal(400m, erNovPen.CostoVentas);
        Assert.Equal(600m, erNovPen.UtilidadBruta);
        Assert.Equal(100m, erNovPen.GastosVentas);
        Assert.Equal(150m, erNovPen.GastosAdministrativos);
        Assert.Equal(350m, erNovPen.ResultadoOperativo);
        Assert.Equal(50m, erNovPen.IngresosFinancieros);
        Assert.Equal(20m, erNovPen.GastosFinancieros);
        Assert.Equal(380m, erNovPen.ResultadoAntesImpuestos);
        Assert.Equal(380m, erNovPen.ResultadoNeto);

        // Verificar que ESF y ER coinciden exactamente en ResultadoEjercicio == ResultadoNeto
        var esfNovPen = await fx.Service.ConsultarEstadoSituacionFinancieraAsync(new EstadoSituacionFinancieraFiltroDto
        {
            FechaCorte = new DateOnly(2026, 11, 30),
            SucursalId = fx.Sucursal1Id,
            MonedaCodigo = "PEN"
        });
        Assert.Equal(erNovPen.ResultadoNeto, esfNovPen.ResultadoEjercicio);

        // Filtro por CentroCostoId = 2 -> solo gastos administrativos 150
        var erCc2 = await fx.Service.ConsultarEstadoResultadosAsync(new EstadoResultadosFiltroDto
        {
            FechaDesde = new DateOnly(2026, 11, 1),
            FechaHasta = new DateOnly(2026, 11, 30),
            CentroCostoId = fx.CentroCosto2Id,
            MonedaCodigo = "PEN"
        });
        Assert.Equal(150m, erCc2.GastosAdministrativos);
        Assert.Equal(-150m, erCc2.ResultadoNeto);
    }

    [Fact]
    public async Task FlujoEfectivo_SaldoInicialEntradasSalidas_ConciliadoConLibroMayorYSinDuplicados()
    {
        await using var fx = await Fase4DFixture.CrearInMemoryAsync();

        // Movimiento previo al período (octubre): SaldoInicial = 500
        await fx.AgregarAsientoAsync("INI-OCT", new DateOnly(2026, 10, 28), "ASIENTO_MANUAL", "PEN", 1, "Saldo inicial", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 500m, 0m), (fx.Id501, null, 0m, 500m)]);

        // Noviembre Operación: Cobranza +300 (1041 vs 1212) y Gasto -120 (636 vs 1011)
        await fx.AgregarAsientoAsync("COB-1", new DateOnly(2026, 11, 5), "COBRANZA_CLIENTE", "PEN", 1, "Cobranza", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 300m, 0m), (fx.Id1212, null, 0m, 300m)]);
        await fx.AgregarAsientoAsync("EGR-1", new DateOnly(2026, 11, 6), "EGRESO_TESORERIA", "PEN", 1, "Pago gasto", EstadoAsientoContable.Contabilizado,
            [(fx.Id636, fx.CentroCosto1Id, 120m, 0m), (fx.Id1011, null, 0m, 120m)]);

        // Noviembre Inversión: Compra equipo -200 (336 vs 1041)
        await fx.AgregarAsientoAsync("INV-1", new DateOnly(2026, 11, 8), "COMPRA_ACTIVO_FIJO", "PEN", 1, "Compra PC", EstadoAsientoContable.Contabilizado,
            [(fx.Id336, null, 200m, 0m), (fx.Id1041, null, 0m, 200m)]);

        // Noviembre Financiamiento: Préstamo bancario +400 (1041 vs 451)
        await fx.AgregarAsientoAsync("FIN-1", new DateOnly(2026, 11, 10), "ASIENTO_MANUAL", "PEN", 1, "Préstamo", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 400m, 0m), (fx.Id451, null, 0m, 400m)]);

        // Movimientos INTERNOS entre cuentas 10* (NO deben duplicar ni inflar entradas/salidas)
        await fx.AgregarAsientoAsync("DEP-INT", new DateOnly(2026, 11, 11), "DEPOSITO_CAJA_BANCO", "PEN", 1, "Depósito caja a banco", EstadoAsientoContable.Contabilizado,
            [(fx.Id1041, null, 150m, 0m), (fx.Id1011, null, 0m, 150m)]);
        await fx.AgregarAsientoAsync("TRF-INT", new DateOnly(2026, 11, 12), "TRANSFERENCIA_BANCARIA", "PEN", 1, "Transferencia entre cuentas", EstadoAsientoContable.Contabilizado,
            [(fx.Id1042, null, 80m, 0m), (fx.Id1041, null, 0m, 80m)]);
        await fx.AgregarAsientoAsync("REP-INT", new DateOnly(2026, 11, 13), "REPOSICION_FONDO_FIJO", "PEN", 1, "Reposición fondo fijo", EstadoAsientoContable.Contabilizado,
            [(fx.Id1021, null, 60m, 0m), (fx.Id1041, null, 0m, 60m)]);

        // También existen filas en MovimientoBancario y MovimientoCaja en la misma fecha -> NO deben duplicar flujos
        fx.Db.MovimientoBancario.Add(new MovimientoBancario
        {
            Codigo = "MOVB-DUP",
            CuentaBancariaId = 1,
            SucursalId = 1,
            FechaOperacion = new DateOnly(2026, 11, 5),
            TipoMovimiento = TipoMovimientoBancario.Abono,
            MonedaCodigo = "PEN",
            Importe = 300m,
            Abono = 300m,
            Referencia = "REF-DUP",
            Descripcion = "No duplicar",
            DocumentoOrigenTipo = "COBRANZA_CLIENTE",
            DocumentoOrigenId = 1,
            Habilitado = true
        });
        await fx.Db.SaveChangesAsync();

        var fe = await fx.Service.ConsultarFlujoEfectivoAsync(new FlujoEfectivoFiltroDto
        {
            Ejercicio = 2026,
            Periodo = "2026-11",
            MonedaCodigo = "PEN"
        });

        Assert.Equal(["1011", "1021", "1041", "1042"], fe.CuentasEfectivoIncluidas);
        Assert.Equal(500m, fe.SaldoInicial);
        Assert.Equal(700m, fe.TotalEntradas); // 300 + 400 (sin los internos 150, 80, 60 ni MovimientoBancario)
        Assert.Equal(320m, fe.TotalSalidas);  // 120 + 200
        Assert.Equal(380m, fe.FlujoNeto);
        Assert.Equal(880m, fe.SaldoFinal);
        Assert.Equal(880m, fe.SaldoFinalLibroMayor);
        Assert.Equal(0m, fe.DiferenciaConciliacion);
        Assert.True(fe.Conciliado);
        Assert.Equal(3, fe.MovimientosInternosExcluidos);

        Assert.Equal(180m, fe.Operacion.FlujoNeto);      // +300 - 120
        Assert.Equal(-200m, fe.Inversion.FlujoNeto);     // -200
        Assert.Equal(400m, fe.Financiamiento.FlujoNeto); // +400
    }

    [Fact]
    public async Task ExportarCsvTresEstados_Utf8BomSeparadorPuntoYComaYProteccionCsvInjection()
    {
        await using var fx = await Fase4DFixture.CrearInMemoryAsync();

        // Glosa y nombre con payloads de CSV Injection (=, +, -, @)
        fx.Db.CuentaContable.Add(new CuentaContable
        {
            CuentaContableId = 999,
            Codigo = "6399",
            Nombre = "=HYPERLINK(\"http://malicioso\")",
            NaturalezaCodigo = "DEUDORA",
            TipoCuenta = "GASTO",
            Nivel = 4,
            PermiteMovimiento = true,
            Estado = "ACTIVA",
            Habilitado = true,
            FechaCreacion = DateTime.UtcNow,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        });
        await fx.Db.SaveChangesAsync();

        await fx.AgregarAsientoAsync("CSV-1", new DateOnly(2026, 11, 15), "ASIENTO_MANUAL", "PEN", 1, "+cmd|'/C calc'!A0", EstadoAsientoContable.Contabilizado,
            [(999, null, 75m, 0m), (fx.Id1041, null, 0m, 75m)]);

        var bytesEsf = await fx.Service.ExportarEstadoSituacionFinancieraCsvAsync(new EstadoSituacionFinancieraFiltroDto { FechaCorte = new DateOnly(2026, 11, 30) }, "@admin", CancellationToken.None);
        var bytesEr = await fx.Service.ExportarEstadoResultadosCsvAsync(new EstadoResultadosFiltroDto { Ejercicio = 2026 }, "-user", CancellationToken.None);
        var bytesFe = await fx.Service.ExportarFlujoEfectivoCsvAsync(new FlujoEfectivoFiltroDto { Ejercicio = 2026 }, "=evil()", CancellationToken.None);

        foreach (var (bytes, titulo) in new[]
        {
            (bytesEsf, "ESTADO DE SITUACIÓN FINANCIERA"),
            (bytesEr, "ESTADO DE RESULTADOS"),
            (bytesFe, "ESTADO DE FLUJO DE EFECTIVO - MÉTODO DIRECTO")
        })
        {
            // Verificar UTF-8 BOM (EF BB BF)
            Assert.True(bytes.Length > 3);
            Assert.Equal(0xEF, bytes[0]);
            Assert.Equal(0xBB, bytes[1]);
            Assert.Equal(0xBF, bytes[2]);

            var texto = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            Assert.Contains(titulo, texto);
            Assert.Contains(";", texto);
            Assert.Contains("GeneradoUTC;", texto);
            Assert.Contains("Moneda;", texto);
            Assert.Contains("Filtros;", texto);
            Assert.Contains("75.00", texto);
        }

        var textoEsf = Encoding.UTF8.GetString(bytesEsf, 3, bytesEsf.Length - 3);
        var textoEr = Encoding.UTF8.GetString(bytesEr, 3, bytesEr.Length - 3);
        var textoFe = Encoding.UTF8.GetString(bytesFe, 3, bytesFe.Length - 3);

        Assert.Contains("'@admin", textoEsf);
        Assert.Contains("'-user", textoEr);
        Assert.Contains("'=HYPERLINK", textoEr);
        Assert.Contains("'+cmd|", textoFe);
        Assert.Contains("'=evil()", textoFe);
    }

    [Fact]
    public async Task Seguridad_RbacEstadosFinancieros_Y_AlcancePorSucursal()
    {
        var contador = UsuarioConRol("CONTADOR");
        var contGral = UsuarioConRol(RolesErp.ContadorGeneral);
        var auditor = UsuarioConRol(RolesErp.Auditor);
        var gerencia = UsuarioConRol(RolesErp.Gerencia);
        var ejecutor = UsuarioConRol("EJECUTOR_TESORERIA");
        var analistaCxc = UsuarioConRol(RolesErp.AnalistaCxc);
        var admin = UsuarioConRol(RolesErp.Administrador);
        var pruebas = UsuarioConRol(RolesErp.AccesoGeneralPruebas);

        var rutas = new[]
        {
            "/api/contabilidad/estado-situacion-financiera",
            "/api/contabilidad/estado-situacion-financiera/exportar",
            "/api/contabilidad/estado-resultados",
            "/api/contabilidad/estado-resultados/exportar",
            "/api/contabilidad/flujo-efectivo",
            "/api/contabilidad/flujo-efectivo/exportar"
        };

        foreach (var r in rutas)
        {
            foreach (var ok in new[] { contador, contGral, auditor, gerencia })
                Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", ok));

            foreach (var denied in new[] { admin, ejecutor, analistaCxc })
                Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", denied));

            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "POST", contGral));
            Assert.False(AccesoModulosApi.Permitido(new PathString(r), "GET", pruebas, entornoPruebas: false));
            Assert.True(AccesoModulosApi.Permitido(new PathString(r), "GET", pruebas, entornoPruebas: true));
        }

        // Atributos [Authorize] en EstadosFinancierosController
        var metodos = typeof(EstadosFinancierosController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        Assert.Equal(6, metodos.Length);
        foreach (var m in metodos)
        {
            var roles = m.GetCustomAttribute<AuthorizeAttribute>()!.Roles!.Split(',', StringSplitOptions.TrimEntries);
            Assert.Contains("CONTADOR", roles);
            Assert.Contains(RolesErp.ContadorGeneral, roles);
            Assert.Contains(RolesErp.Auditor, roles);
            Assert.Contains(RolesErp.Gerencia, roles);
            Assert.DoesNotContain(RolesErp.Administrador, roles);
        }

        // Alcance territorial: usuario limitado a Sucursal 1 rechazado al consultar Sucursal 2
        await using var fx = await Fase4DFixture.CrearInMemoryAsync(permitidas: [1]);
        var exSuc = await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            fx.Service.ConsultarEstadoResultadosAsync(new EstadoResultadosFiltroDto { SucursalId = 2 }));
        Assert.Equal(TipoErrorAlcanceSucursal.AccesoDenegado, exSuc.Tipo);
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 790) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));
}

file sealed class Fase4DFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public EstadosFinancierosService Service { get; }
    public int Sucursal1Id => 1;
    public int Sucursal2Id => 2;
    public int CentroCosto1Id => 1;
    public int CentroCosto2Id => 2;

    public int Id1011 => 1;
    public int Id1021 => 2;
    public int Id1041 => 3;
    public int Id1042 => 4;
    public int Id1212 => 5;
    public int Id2011 => 6;
    public int Id336 => 7;
    public int Id395 => 8;
    public int Id4212 => 9;
    public int Id422 => 10;
    public int Id451 => 11;
    public int Id501 => 12;
    public int Id631 => 13;
    public int Id636 => 14;
    public int Id6391 => 15;
    public int Id681 => 16;
    public int Id6911 => 17;
    public int Id7011 => 18;
    public int Id772 => 19;
    public int Id011 => 20;

    private Fase4DFixture(ApplicationDbContext db, HashSet<int>? permitidas)
    {
        Db = db;
        var scope = new Fase4DStubScope(permitidas);
        var daLibros = new DALibrosContables(db, scope);
        Service = new EstadosFinancierosService(db, scope, daLibros);
    }

    public static async Task<Fase4DFixture> CrearInMemoryAsync(HashSet<int>? permitidas = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase4D_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new Fase4DFixture(new ApplicationDbContext(opts), permitidas);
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

        Db.CentroCosto.AddRange(
            new CentroCosto { CentroCostoId = CentroCosto1Id, Codigo = "CC-01", Nombre = "Ventas" },
            new CentroCosto { CentroCostoId = CentroCosto2Id, Codigo = "CC-02", Nombre = "Administración" });

        Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 1, Codigo = "BCP", Nombre = "BCP", CodigoSbs = "0002", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        Db.CuentaBancaria.Add(new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, MonedaCodigo = "PEN", NumeroCuenta = "191-0001", Titular = "MASS", TipoCuentaCodigo = "CORRIENTE", CuentaContableId = Id1041, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(Id1011, "1011", "Caja operativa", "DEUDORA", "ACTIVO"),
            Cta(Id1021, "1021", "Fondo fijo", "DEUDORA", "ACTIVO"),
            Cta(Id1041, "1041", "Banco operativo", "DEUDORA", "ACTIVO"),
            Cta(Id1042, "1042", "Banco auxiliar", "DEUDORA", "ACTIVO"),
            Cta(Id1212, "1212", "Clientes por cobrar", "DEUDORA", "ACTIVO"),
            Cta(Id2011, "2011", "Mercaderías", "DEUDORA", "ACTIVO"),
            Cta(Id336, "336", "Equipos diversos", "DEUDORA", "ACTIVO"),
            Cta(Id395, "395", "Depreciación acumulada", "ACREEDORA", "ACTIVO"),
            Cta(Id4212, "4212", "Facturas por pagar", "ACREEDORA", "PASIVO"),
            Cta(Id422, "422", "Anticipos a proveedores", "DEUDORA", "ACTIVO"),
            Cta(Id451, "451", "Préstamos LP", "ACREEDORA", "PASIVO"),
            Cta(Id501, "501", "Capital social", "ACREEDORA", "PATRIMONIO"),
            Cta(Id631, "631", "Transporte y distribución", "DEUDORA", "GASTO"),
            Cta(Id636, "636", "Servicios básicos", "DEUDORA", "GASTO"),
            Cta(Id6391, "6391", "Gastos bancarios", "DEUDORA", "GASTO"),
            Cta(Id681, "681", "Depreciación", "DEUDORA", "GASTO"),
            Cta(Id6911, "6911", "Costo de ventas", "DEUDORA", "COSTO"),
            Cta(Id7011, "7011", "Ventas locales", "ACREEDORA", "INGRESO"),
            Cta(Id772, "772", "Rendimientos ganados", "ACREEDORA", "INGRESO"),
            Cta(Id011, "011", "Bienes en préstamo orden", "DEUDORA", "ORDEN"));

        await Db.SaveChangesAsync();
    }

    private static CuentaContable Cta(int id, string codigo, string nombre, string nat, string tipo) => new()
    {
        CuentaContableId = id,
        Codigo = codigo,
        Nombre = nombre,
        NaturalezaCodigo = nat,
        TipoCuenta = tipo,
        Nivel = (byte)codigo.Length,
        PermiteMovimiento = true,
        Estado = "ACTIVA",
        Habilitado = true,
        FechaCreacion = DateTime.UtcNow,
        RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
    };

    public async Task AgregarAsientoAsync(
        string numero,
        DateOnly fecha,
        string tipoOperacion,
        string moneda,
        int sucursalId,
        string glosa,
        EstadoAsientoContable estado,
        (int CuentaId, int? CcId, decimal Debe, decimal Haber)[] lineas,
        bool habilitado = true)
    {
        var totalDebe = lineas.Sum(l => l.Debe);
        var totalHaber = lineas.Sum(l => l.Haber);
        var asiento = new AsientoContable
        {
            NumeroAsiento = numero,
            FechaContable = fecha,
            TipoOperacionCodigo = tipoOperacion,
            MonedaCodigo = moneda,
            TipoCambio = 1m,
            SucursalId = sucursalId,
            Glosa = glosa,
            TotalDebe = totalDebe,
            TotalHaber = totalHaber,
            Estado = estado,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = 1,
            Habilitado = habilitado,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1],
            Detalles = lineas.Select(l => new AsientoContableDetalle
            {
                CuentaContableId = l.CuentaId,
                CentroCostoId = l.CcId,
                SucursalId = sucursalId,
                Debe = l.Debe,
                Haber = l.Haber
            }).ToList()
        };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync() => await Db.DisposeAsync();
}

file sealed class Fase4DStubScope(HashSet<int>? permitidas) : ISucursalScopeService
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
    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}
