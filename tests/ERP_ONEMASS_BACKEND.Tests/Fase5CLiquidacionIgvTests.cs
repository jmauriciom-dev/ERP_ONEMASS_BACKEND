using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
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

public sealed class Fase5CLiquidacionIgvTests
{
    private const int UsuarioContador = 921;
    private const int UsuarioContadorGeneral = 922;
    private const int UsuarioGerencia = 923;

    [Fact]
    public async Task LiquidacionIgv_SinDiferencias_ConNotasCreditoDebito_IgvPorPagar_Asiento_Y_Csv()
    {
        await using var fx = await Fase5CFixture.CrearSqliteAsync();
        await fx.CrearParametrizacionIgvAsync(tasa: 18m);

        // Venta Nov: Base 1000 + IGV 180 = 1180 (asiento Contabilizado)
        var ventaId = await fx.CrearVentaContabilizadaAsync("F001", "000100", 1000m, 180m, 1180m, new DateOnly(2026, 11, 5));
        // Compra Nov: Base 400 + IGV 72 = 472 (asiento Contabilizado)
        await fx.CrearCompraContabilizadaAsync("E001", "000010", 400m, 72m, 472m, new DateOnly(2026, 11, 6));

        // NC Venta Nov: Base 200 + IGV 36 = 236 (contabilizada en Nota y en Asiento)
        var nc = await fx.NotasService.CrearAsync(new CrearNotaCreditoDebitoDto
        {
            Ambito = "VENTA", TipoNota = "NOTA_CREDITO", CodigoMotivoSunat = "04", Serie = "FC01", Numero = "000001",
            FechaEmision = new DateOnly(2026, 11, 10), ComprobanteOrigenId = ventaId, MotivoSustento = "Descuento", MonedaCodigo = "PEN",
            Lineas = [new NotaCreditoDebitoLineaInputDto { Descripcion = "Desc", Cantidad = 1m, ValorUnitario = 200m, AfectoIgv = true }]
        }, UsuarioContador, CancellationToken.None);
        var ncEm = await fx.NotasService.ValidarYEmitirAsync(nc.NotaCreditoDebitoId, new EmitirNotaCreditoDebitoDto { RowVersion = nc.RowVersion }, UsuarioContador, CancellationToken.None);
        var ncAs = await fx.NotasService.ContabilizarAsync(ncEm.NotaCreditoDebitoId, new ContabilizarNotaCreditoDebitoDto { RowVersion = ncEm.RowVersion }, UsuarioContador, CancellationToken.None);
        await fx.DaAsiento.ContabilizarAsync(ncAs.Asiento.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = ncAs.Asiento.RowVersion }, CancellationToken.None);

        // Esperado: Débito neto = 180 - 36 = 144.00; Crédito neto = 72.00; IGV por pagar = 72.00; Dif contable = 0.00
        var prev = await fx.Service.PrevalidarAsync(2026, 11, fx.Sucursal1Id, CancellationToken.None);
        Assert.True(prev.PuedeGenerar);
        Assert.Equal(3, prev.TotalIncluidos);
        Assert.Equal(0, prev.TotalObservados);
        Assert.Equal(144.00m, prev.TotalDebitoFiscalSimulado);
        Assert.Equal(72.00m, prev.TotalCreditoFiscalSimulado);
        Assert.Equal(0.00m, prev.DiferenciaContabilidad);

        var liq = await fx.Service.GenerarAsync(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = fx.Sucursal1Id }, UsuarioContador, CancellationToken.None);
        Assert.Equal(144.00m, liq.TotalIgvDebitoFiscalNeto);
        Assert.Equal(72.00m, liq.TotalIgvCreditoFiscalNeto);
        Assert.Equal(72.00m, liq.IgvPorPagarResultante);
        Assert.Equal(0.00m, liq.SaldoFavorResultante);
        Assert.Equal(0.00m, liq.DiferenciaContabilidad);

        // Duplicado en el mismo período y sucursal -> Conflicto (409)
        var exDup = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.GenerarAsync(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = fx.Sucursal1Id }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exDup.Tipo);

        // Cierre con RowVersion inválido (409) y válido, Reapertura por Gerencia
        var exRv = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CerrarAsync(liq.LiquidacionMensualIgvId, new AccionRowVersionLiquidacionIgvDto { RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9]) }, UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exRv.Tipo);

        var liqCerrada = await fx.Service.CerrarAsync(liq.LiquidacionMensualIgvId, new AccionRowVersionLiquidacionIgvDto { RowVersion = liq.RowVersion }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("CERRADA", liqCerrada.Estado);

        var liqReabierta = await fx.Service.ReabrirAsync(liqCerrada.LiquidacionMensualIgvId, new ReabrirLiquidacionIgvDto { RowVersion = liqCerrada.RowVersion, Motivo = "Revisión de documentos adicionales" }, UsuarioGerencia, CancellationToken.None);
        Assert.Equal("REABIERTA", liqReabierta.Estado);

        // Asiento liquidación en Propuesto + idempotencia + contabilización
        var asLiq = await fx.Service.GenerarAsientoAsync(liqReabierta.LiquidacionMensualIgvId, new AccionRowVersionLiquidacionIgvDto { RowVersion = liqReabierta.RowVersion }, UsuarioContador, CancellationToken.None);
        Assert.Equal("CREADO", asLiq.TipoResultado);
        Assert.Equal("Propuesto", asLiq.Asiento.Estado);
        Assert.Equal(asLiq.Asiento.TotalDebe, asLiq.Asiento.TotalHaber);
        Assert.True(asLiq.Asiento.TotalDebe > 0m);

        var asLiqDup = await fx.Service.GenerarAsientoAsync(liqReabierta.LiquidacionMensualIgvId, new AccionRowVersionLiquidacionIgvDto { RowVersion = asLiq.Liquidacion.RowVersion }, UsuarioContador, CancellationToken.None);
        Assert.Equal("EXISTENTE", asLiqDup.TipoResultado);

        // Contabilizar en DAAsientoContable -> sincroniza estado a CONTABILIZADA
        await fx.DaAsiento.ContabilizarAsync(asLiq.Asiento.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = asLiq.Asiento.RowVersion }, CancellationToken.None);
        var liqCont = await fx.Service.ObtenerPorIdAsync(liq.LiquidacionMensualIgvId, CancellationToken.None);
        Assert.Equal("CONTABILIZADA", liqCont!.Estado);

        // Exportación CSV
        var (csvBytes, csvName) = await fx.Service.ExportarCsvAsync(liq.LiquidacionMensualIgvId, CancellationToken.None);
        var csv = Encoding.UTF8.GetString(csvBytes);
        Assert.EndsWith(".csv", csvName);
        Assert.Contains("CodigoLiquidacion;Periodo", csv);
        Assert.Contains("F001-000100", csv);
    }

    [Fact]
    public async Task LiquidacionIgv_SaldoAFavor_DocumentosObservados_PeriodoCerrado_Y_Reversion()
    {
        await using var fx = await Fase5CFixture.CrearSqliteAsync();
        await fx.CrearParametrizacionIgvAsync(tasa: 18m);

        // Octubre: Compra grande (IGV 180), Venta chica (IGV 36) -> Saldo a favor = 144.00
        await fx.CrearCompraContabilizadaAsync("E002", "000020", 1000m, 180m, 1180m, new DateOnly(2026, 10, 5));
        await fx.CrearVentaContabilizadaAsync("F002", "000200", 200m, 36m, 236m, new DateOnly(2026, 10, 10));

        var liqOct = await fx.Service.GenerarAsync(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 10, SucursalId = fx.Sucursal1Id }, UsuarioContador, CancellationToken.None);
        Assert.Equal(0.00m, liqOct.IgvPorPagarResultante);
        Assert.Equal(144.00m, liqOct.SaldoFavorResultante);

        // Noviembre: Venta (IGV 200), Compra (IGV 18), arrastra saldo favor 144 -> Crédito disponible 162 -> IGV por pagar = 38
        await fx.CrearVentaContabilizadaAsync("F002", "000201", 1111.11m, 200m, 1311.11m, new DateOnly(2026, 11, 5));
        await fx.CrearCompraContabilizadaAsync("E002", "000021", 100m, 18m, 118m, new DateOnly(2026, 11, 6));
        // Compra en Propuesto sin contabilizar -> debe aparecer como documento observado
        await fx.CrearCompraSinContabilizarAsync("E002", "000022", 100m, 18m, 118m, new DateOnly(2026, 11, 7));

        var simNov = await fx.Service.SimularAsync(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = fx.Sucursal1Id }, CancellationToken.None);
        Assert.Equal(144.00m, simNov.SaldoFavorPeriodoAnterior);
        Assert.Equal(162.00m, simNov.CreditoFiscalUtilizado);
        Assert.Equal(38.00m, simNov.IgvPorPagarResultante);
        Assert.Equal(0.00m, simNov.SaldoFavorResultante);
        Assert.Equal(1, simNov.CantidadDocumentosObservados);
        Assert.Contains(simNov.DocumentosObservados, o => o.CodigoObservacion == LiquidacionIgvConstantes.ObsComprobanteSinContabilizar);

        var liqNov = await fx.Service.GenerarAsync(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 11, SucursalId = fx.Sucursal1Id }, UsuarioContador, CancellationToken.None);
        var obsList = await fx.Service.ListarDocumentosAsync(liqNov.LiquidacionMensualIgvId, incluidos: false, CancellationToken.None);
        Assert.Single(obsList);

        // Reversión de liquidación
        var rev = await fx.Service.RevertirAsync(liqNov.LiquidacionMensualIgvId, new RevertirLiquidacionIgvDto
        {
            RowVersion = liqNov.RowVersion,
            Motivo = "Recálculo por documento observado regularizado"
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal("REVERTIDA", rev.Liquidacion.Estado);

        // Período cerrado (2026-09) -> rechazo NoProcesable (422)
        var exCerrado = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.GenerarAsync(new GenerarLiquidacionIgvDto { Anio = 2026, Mes = 9, SucursalId = fx.Sucursal1Id }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exCerrado.Tipo);
    }

    [Fact]
    public async Task PermisosRbac_Y_MigracionNoDestructiva_Fase5C()
    {
        var ctrl = typeof(LiquidacionIgvController);
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LiquidacionIgvController.Prevalidar), UsuarioConRol(RolesErp.Auditor)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(LiquidacionIgvController.CrearParametrizacion), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LiquidacionIgvController.CrearParametrizacion), UsuarioConRol(RolesErp.ContadorGeneral)));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LiquidacionIgvController.Reabrir), UsuarioConRol(RolesErp.Gerencia)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(LiquidacionIgvController.Cerrar), UsuarioConRol(RolesErp.Gerencia)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(LiquidacionIgvController.Listar), UsuarioConRol(RolesErp.Administrador)));

        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/igv/liquidaciones"), "GET", UsuarioConRol(RolesErp.Administrador), entornoPruebas: true));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/igv/liquidaciones/1/reabrir"), "POST", UsuarioConRol(RolesErp.Gerencia), entornoPruebas: false));

        var mig = new Fase5CLiquidacionMensualIgv();
        var builder = new MigrationBuilder("Microsoft.EntityFrameworkCore.SqlServer");
        typeof(Fase5CLiquidacionMensualIgv).GetMethod("Up", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(mig, [builder]);
        Assert.DoesNotContain(builder.Operations, op => op is DropTableOperation or DropColumnOperation or SqlOperation);
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 992) => new(new ClaimsIdentity(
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
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, Fase5CTestAuthHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class Fase5CTestAuthHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}

file sealed class Fase5CFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection SqliteConnection { get; }
    public DAAsientoContable DaAsiento { get; }
    public NotasCreditoDebitoService NotasService { get; }
    public LiquidacionIgvService Service { get; }

    public int Sucursal1Id => 1;
    public int Cliente1Id => 1;
    public int Proveedor1Id => 1;
    public int Id1212 => 1;
    public int Id40111 => 2;
    public int Id40114 => 3;
    public int Id1673 => 4;
    public int Id4212 => 5;
    public int Id6011 => 6;
    public int Id7011 => 7;

    private int _seq = 1;

    private Fase5CFixture(ApplicationDbContext db, SqliteConnection conn)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase5CStubScope();
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        var manual = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
        NotasService = new NotasCreditoDebitoService(db, scope, DaAsiento, manual, NullLogger<NotasCreditoDebitoService>.Instance);
        Service = new LiquidacionIgvService(db, scope, DaAsiento, manual, NullLogger<LiquidacionIgvService>.Instance);
    }

    public static async Task<Fase5CFixture> CrearSqliteAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase5CDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

        var fx = new Fase5CFixture(db, conn);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 921, Nombre = "Contador", Apellidos = "Uno", Correo = "c5c@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 922, Nombre = "Contador", Apellidos = "General", Correo = "cg5c@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 923, Nombre = "Gerencia", Apellidos = "ERP", Correo = "ger5c@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.Add(new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Almacen.Add(new Almacen { Id = 1, Codigo = "ALM-01", Nombre = "Almacén 1", TipoAlmacen = "TIENDA", SucursalId = Sucursal1Id, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CRED30", Nombre = "Crédito", EsContado = false, DiasCredito = 30, Habilitado = true });
        Db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
        Db.Cliente.Add(new Cliente { ClienteId = Cliente1Id, TipoDocumento = "RUC", NumeroDocumento = "20111222332", RazonSocial = "Cliente 5C SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Proveedor.Add(new Proveedor { ProveedorId = Proveedor1Id, Ruc = "20444555662", RazonSocial = "Proveedor 5C SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.PeriodoContable.AddRange(
            new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 9, Estado = EstadoPeriodoContable.Cerrado, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = 2, Anio = 2026, Mes = 10, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = 3, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(Id1212, "1212", "Emitidas en cartera", "DEUDORA", "ACTIVO"),
            Cta(Id40111, "40111", "IGV - Cuenta propia", "DEUDORA", "PASIVO"),
            Cta(Id40114, "40114", "IGV por pagar liquidado", "ACREEDORA", "PASIVO"),
            Cta(Id1673, "1673", "IGV por acreditar", "DEUDORA", "ACTIVO"),
            Cta(Id4212, "4212", "Emitidas por pagar", "ACREEDORA", "PASIVO"),
            Cta(Id6011, "6011", "Compras", "DEUDORA", "GASTO"),
            Cta(Id7011, "7011", "Ventas", "ACREEDORA", "INGRESO"));

        await Db.SaveChangesAsync();
    }

    public Task<ParametrizacionTributariaIgvDto> CrearParametrizacionIgvAsync(decimal tasa) =>
        Service.CrearParametrizacionAsync(new GuardarParametrizacionIgvDto
        {
            TasaIgvPorcentaje = tasa,
            CuentaIgvDebitoFiscalId = Id40111,
            CuentaIgvCreditoFiscalId = Id40111,
            CuentaIgvPorPagarId = Id40114,
            CuentaSaldoFavorIgvId = Id1673,
            FechaInicioVigencia = new DateOnly(2026, 1, 1),
            Activo = true
        }, 922, CancellationToken.None);

    public async Task<long> CrearVentaContabilizadaAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var asiento = new AsientoContable { NumeroAsiento = $"VTA-{fecha.Year}-{n:D8}", FechaContable = fecha, TipoOperacionCodigo = DAParametrizacionContable.VentaMercaderia, TipoDocumentoOrigen = "COMPROBANTE_VENTA", DocumentoOrigenId = n, SucursalId = Sucursal1Id, MonedaCodigo = "PEN", TipoCambio = 1m, Glosa = $"V {serie}-{numero}", TotalDebe = tot, TotalHaber = tot, Estado = EstadoAsientoContable.Contabilizado, FechaCreacion = ahora, CreadoPorUsuarioId = 921, Habilitado = true, RowVersion = rv };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        Db.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id1212, Concepto = "TOTAL", Debe = tot, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id7011, Concepto = "BASE", Debe = 0m, Haber = sub },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id40111, Concepto = "IMPUESTO", Debe = 0m, Haber = igv });
        var v = new Venta { Codigo = $"VTA-{n:D6}", ClienteId = Cliente1Id, SucursalId = Sucursal1Id, AlmacenId = 1, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaVenta = fecha, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = EstadoVenta.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.Venta.Add(v);
        await Db.SaveChangesAsync();
        var cv = new ComprobanteVenta { VentaId = v.VentaId, ClienteId = Cliente1Id, SucursalId = Sucursal1Id, CondicionPagoId = 1, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, MonedaCodigo = "PEN", TipoCambio = 1m, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = EstadoComprobanteVenta.Emitido, AsientoReconocimientoId = asiento.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteVenta.Add(cv);
        await Db.SaveChangesAsync();
        return cv.ComprobanteVentaId;
    }

    public async Task CrearCompraContabilizadaAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var asiento = new AsientoContable { NumeroAsiento = $"COM-{fecha.Year}-{n:D8}", FechaContable = fecha, TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor, TipoDocumentoOrigen = "COMPROBANTE_PROVEEDOR", DocumentoOrigenId = n, SucursalId = Sucursal1Id, MonedaCodigo = "PEN", TipoCambio = 1m, Glosa = $"C {serie}-{numero}", TotalDebe = tot, TotalHaber = tot, Estado = EstadoAsientoContable.Contabilizado, FechaCreacion = ahora, CreadoPorUsuarioId = 921, Habilitado = true, RowVersion = rv };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        Db.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id6011, Concepto = "BASE", Debe = sub, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id40111, Concepto = "IMPUESTO", Debe = igv, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id4212, Concepto = "TOTAL", Debe = 0m, Haber = tot });
        var cp = new ComprobanteProveedor { ProveedorId = Proveedor1Id, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteProveedor.Add(cp);
        await Db.SaveChangesAsync();
        Db.CuentaPorPagar.Add(new CuentaPorPagar { Codigo = $"CXP-{n:D6}", ProveedorId = Proveedor1Id, ComprobanteProveedorId = cp.ComprobanteProveedorId, FechaRegistro = fecha, FechaVencimiento = fecha.AddDays(30), MonedaCodigo = "PEN", TipoCambio = 1m, ImporteOriginal = tot, ImporteMonedaBase = tot, SaldoPendiente = tot, Estado = EstadoCuentaPorPagar.Pendiente, AsientoReconocimientoId = asiento.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        await Db.SaveChangesAsync();
    }

    public async Task CrearCompraSinContabilizarAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var cp = new ComprobanteProveedor { ProveedorId = Proveedor1Id, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteProveedor.Add(cp);
        await Db.SaveChangesAsync();
        var asientoProp = new AsientoContable { NumeroAsiento = $"COM-PROP-{n:D6}", FechaContable = fecha, TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor, TipoDocumentoOrigen = "COMPROBANTE_PROVEEDOR", DocumentoOrigenId = cp.ComprobanteProveedorId, SucursalId = Sucursal1Id, MonedaCodigo = "PEN", TipoCambio = 1m, Glosa = $"Prop {serie}-{numero}", TotalDebe = tot, TotalHaber = tot, Estado = EstadoAsientoContable.Propuesto, FechaCreacion = ahora, CreadoPorUsuarioId = 921, Habilitado = true, RowVersion = rv };
        Db.AsientoContable.Add(asientoProp);
        await Db.SaveChangesAsync();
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

file sealed class Fase5CStubScope : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken ct = default)
        => Task.FromResult(new AlcanceTerritorialUsuario(922, true, true, true, true, 1, [], new HashSet<int> { 1 }, new HashSet<int> { 1 }));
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

file sealed class SqliteFase5CDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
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
