using System.Security.Claims;
using System.Text;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase1ContabilidadTests
{
    private const int ContadorUserId = 88;

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase1Contabilidad-{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ClaimsPrincipal CreatePrincipal(int userId, string role) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role),
            new Claim(ClaimTypes.Name, "contador@tiendasmass.pe")
        ], "test-auth"));

    private sealed class ScopeStub : ISucursalScopeService
    {
        public bool GlobalConsulta { get; set; } = true;
        public bool PuedeOperar { get; set; } = true;
        public bool PuedeConsultar { get; set; } = true;
        public HashSet<int> SucursalesConsulta { get; set; } = [2];

        public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new AlcanceTerritorialUsuario(
                ContadorUserId,
                GlobalConsulta,
                GlobalConsulta,
                GlobalConsulta,
                GlobalConsulta,
                2,
                [],
                SucursalesConsulta,
                SucursalesConsulta));

        public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);

        public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) =>
            Task.FromResult(PuedeConsultar);

        public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) =>
            Task.FromResult(PuedeOperar);

        public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        {
            if (!PuedeConsultar)
                throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, "Sin permiso de consulta en la sucursal.");
            return Task.CompletedTask;
        }

        public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        {
            if (!PuedeOperar)
                throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, "Sin permiso operativo en la sucursal.");
            return Task.CompletedTask;
        }

        public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
        public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
    }

    private static async Task<(ApplicationDbContext Db, ScopeStub Scope, PlanContablePcgeService Pcge, DAParametrizacionContable DaParam, MotorContableService Motor, ReconocimientoCompraService Reconocimiento, DAAsientoContable DaAsiento, DALibrosContables DaLibros)> CrearEntornoBaseAsync()
    {
        var db = CreateDbContext();
        var scope = new ScopeStub();

        db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        db.Moneda.Add(new Moneda { MonedaCodigo = "USD", Nombre = "Dólar", Simbolo = "$", EsMonedaBase = false, Habilitada = true });
        db.Sucursal.Add(new Sucursal { Id = 2, Codigo = "CEDI-02", Nombre = "Sucursal 2", TipoSucursal = "TIENDA", Direccion = "Av. 1", Ubigeo = "150101", Activo = true, Habilitado = true });
        db.PeriodoContable.Add(new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 10, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.PeriodoContable.Add(new PeriodoContable { PeriodoContableId = 2, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.PeriodoContable.Add(new PeriodoContable { PeriodoContableId = 3, Anio = 2026, Mes = 12, Estado = EstadoPeriodoContable.Cerrado, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        await db.SaveChangesAsync();

        var pcge = new PlanContablePcgeService(db);
        var daParam = new DAParametrizacionContable(db);
        var generador = new GeneradorAsientoService(db);
        var motor = new MotorContableService(db, generador, scope, NullLogger<MotorContableService>.Instance);
        var reconocimiento = new ReconocimientoCompraService(db, motor, scope);
        var daAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        var daLibros = new DALibrosContables(db, scope);

        return (db, scope, pcge, daParam, motor, reconocimiento, daAsiento, daLibros);
    }

    private static async Task<ParametrizacionContableDto> SemillarParametrizacionCompraAsync(
        ApplicationDbContext db, DAParametrizacionContable daParam)
    {
        var ctaCompra = await db.CuentaContable.SingleAsync(c => c.Codigo == "6011");
        var ctaIgv = await db.CuentaContable.SingleAsync(c => c.Codigo == "40111");
        var ctaCxp = await db.CuentaContable.SingleAsync(c => c.Codigo == "4212");

        return await daParam.CrearAsync(new ParametrizacionContableCrearDto
        {
            TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
            MonedaCodigo = "PEN",
            FechaInicio = new DateOnly(2026, 1, 1),
            Detalles =
            [
                new ParametrizacionContableDetalleCrearDto { Orden = 1, TipoLinea = "DEBE", Concepto = "BASE", CuentaContableId = ctaCompra.CuentaContableId },
                new ParametrizacionContableDetalleCrearDto { Orden = 2, TipoLinea = "DEBE", Concepto = "IMPUESTO", CuentaContableId = ctaIgv.CuentaContableId },
                new ParametrizacionContableDetalleCrearDto { Orden = 3, TipoLinea = "HABER", Concepto = "TOTAL", CuentaContableId = ctaCxp.CuentaContableId, RequiereTercero = true }
            ]
        }, ContadorUserId);
    }

    private static async Task<(ComprobanteProveedor Comprobante, CuentaPorPagar CxP)> SemillarFacturaConCxPAsync(
        ApplicationDbContext db,
        long comprobanteId = 100,
        string serie = "E004",
        string numero = "00000001",
        decimal subtotal = 45.50m,
        decimal impuesto = 8.19m,
        decimal total = 53.69m,
        DateOnly? fechaRegistro = null)
    {
        var fecha = fechaRegistro ?? new DateOnly(2026, 11, 19);
        if (!await db.Proveedor.AnyAsync(p => p.ProveedorId == 4))
            db.Proveedor.Add(new Proveedor { ProveedorId = 4, Ruc = "20999999994", RazonSocial = "Proveedor Demo S.A.", MonedaCodigo = "PEN", Habilitado = true });
        if (!await db.TipoComprobante.AnyAsync(t => t.TipoComprobanteCodigo == "FACTURA"))
            db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
        if (!await db.CondicionPago.AnyAsync(c => c.CondicionPagoId == 1))
            db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CONTADO", Nombre = "Contado", EsContado = true, Habilitado = true });

        var oc = new OrdenCompra
        {
            Id = comprobanteId,
            Numero = $"OC-2026-{comprobanteId:D4}",
            TipoCompra = "MATERIAL",
            ProveedorId = 4,
            SucursalId = 2,
            CondicionPagoId = 1,
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            FechaEmision = fecha,
            Subtotal = subtotal,
            ImpuestoTotal = impuesto,
            ImporteTotal = total,
            Estado = "RECIBIDA",
            Habilitado = true
        };
        var rec = new Recepcion
        {
            Id = comprobanteId,
            Numero = $"REC-2026-{comprobanteId:D6}",
            OrdenCompraId = oc.Id,
            OrdenCompra = oc,
            ProveedorId = 4,
            SucursalId = 2,
            FechaLlegada = DateTime.UtcNow,
            Placa = "ABC-123",
            Transportista = "Transp",
            RucTransportista = "20100000001",
            ConductorNombre = "Juan",
            ConductorDocumento = "12345678",
            SerieGuia = "T001",
            NumeroGuia = numero,
            FechaEmisionGuia = fecha,
            EstadoGuia = EstadoGuia.Valida,
            Estado = EstadoRecepcion.Conforme,
            Habilitado = true
        };
        var comp = new ComprobanteProveedor
        {
            ComprobanteProveedorId = comprobanteId,
            ProveedorId = 4,
            TipoComprobanteCodigo = "FACTURA",
            Serie = serie,
            Numero = numero,
            FechaEmision = fecha,
            FechaRecepcionDocumento = DateTime.UtcNow,
            MonedaCodigo = "PEN",
            Subtotal = subtotal,
            Impuesto = impuesto,
            ImporteTotal = total,
            OrdenCompraId = oc.Id,
            OrdenCompra = oc,
            RecepcionId = rec.Id,
            Recepcion = rec,
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
        var cxp = new CuentaPorPagar
        {
            CuentaPorPagarId = comprobanteId,
            Codigo = $"CXP-2026-{comprobanteId:D6}",
            ProveedorId = 4,
            ComprobanteProveedorId = comp.ComprobanteProveedorId,
            ComprobanteProveedor = comp,
            FechaRegistro = fecha,
            FechaVencimiento = fecha.AddDays(30),
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            ImporteOriginal = total,
            ImporteMonedaBase = total,
            SaldoPendiente = total,
            Estado = EstadoCuentaPorPagar.Pendiente,
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
        db.AddRange(oc, rec, comp, cxp);
        await db.SaveChangesAsync();
        return (comp, cxp);
    }

    // =========================================================
    // 1. POLÍTICA PCGE
    // =========================================================

    [Fact]
    public async Task Pcge2026_CargaCatalogoMinimoSinDestruirExistentesYEsIdempotente()
    {
        var (db, _, pcge, _, _, _, _, _) = await CrearEntornoBaseAsync();
        await using var _ = db;

        // Pre-cargar cuenta existente 4212 personalizada
        db.CuentaContable.Add(new CuentaContable
        {
            Codigo = "4212",
            Nombre = "Facturas por pagar existente",
            NaturalezaCodigo = "ACREEDORA",
            PermiteMovimiento = true,
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        });
        await db.SaveChangesAsync();

        var primera = await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", ContadorUserId);
        Assert.Equal("PCGE_2026", primera.VersionPlanContable);
        Assert.True(primera.CuentasInsertadas > 50);
        Assert.Equal(1, primera.CuentasExistentesConservadas);

        // Confirmar que 4212 conservó su nombre original y ganó jerarquía padre 421
        var cta4212 = await db.CuentaContable.SingleAsync(c => c.Codigo == "4212");
        Assert.Equal("Facturas por pagar existente", cta4212.Nombre);
        Assert.NotNull(cta4212.CuentaPadreId);

        // Confirmar presencia de todos los elementos (1..9 y 0)
        var codigos = await db.CuentaContable.Select(c => c.Codigo).ToListAsync();
        foreach (var prefijo in new[] { "10", "20", "33", "40", "50", "60", "70", "80", "94", "01" })
            Assert.Contains(prefijo, codigos);

        // Segunda pasada idempotente: 0 insertadas
        var segunda = await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", ContadorUserId);
        Assert.Equal(0, segunda.CuentasInsertadas);
    }

    // =========================================================
    // 2. PARAMETRIZACIÓN MULTILÍNEA
    // =========================================================

    [Fact]
    public async Task ParametrizacionMultilinea_CreaReconocimientoCompraYRechazaSolapamiento()
    {
        var (db, _, pcge, daParam, _, _, _, _) = await CrearEntornoBaseAsync();
        await using var _ = db;

        await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", ContadorUserId);
        var creada = await SemillarParametrizacionCompraAsync(db, daParam);

        Assert.Equal(DAParametrizacionContable.ReconocimientoFacturaProveedor, creada.TipoOperacionCodigo);
        Assert.NotNull(creada.Detalles);
        Assert.Equal(3, creada.Detalles!.Count);

        // Intento con vigencia solapada debe fallar con Conflicto
        var ex = await Assert.ThrowsAsync<ContabilidadMantenimientoException>(() =>
            SemillarParametrizacionCompraAsync(db, daParam));
        Assert.Equal(TipoErrorContabilidadMantenimiento.Conflicto, ex.Tipo);
    }

    // =========================================================
    // 3. MOTOR CONTABLE + RECONOCIMIENTO DE COMPRA (45.50 / 8.19 / 53.69)
    // =========================================================

    [Fact]
    public async Task ReconocimientoCompra_GeneraAsientoCuadrado_Idempotente_YContabilizable()
    {
        var (db, _, pcge, daParam, _, reconocimiento, daAsiento, _) = await CrearEntornoBaseAsync();
        await using var _ = db;

        await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", ContadorUserId);
        await SemillarParametrizacionCompraAsync(db, daParam);
        var (comp, cxp) = await SemillarFacturaConCxPAsync(db);

        // 1. Generar asiento de reconocimiento de compra
        var resp = await reconocimiento.ReconocerFacturaProveedorAsync(comp.ComprobanteProveedorId, ContadorUserId);
        Assert.Equal("CREADO", resp.TipoResultado);
        Assert.Equal("Propuesto", resp.Estado);
        Assert.Equal(53.69m, resp.TotalDebe);
        Assert.Equal(53.69m, resp.TotalHaber);
        Assert.Equal(3, resp.Detalles.Count);

        Assert.Contains(resp.Detalles, d => d.CodigoCuenta == "6011" && d.Debe == 45.50m && d.Haber == 0m);
        Assert.Contains(resp.Detalles, d => d.CodigoCuenta == "40111" && d.Debe == 8.19m && d.Haber == 0m);
        Assert.Contains(resp.Detalles, d => d.CodigoCuenta == "4212" && d.Debe == 0m && d.Haber == 53.69m);

        // Vinculación con CuentaPorPagar y auditoría JWT
        var cxpActualizada = await db.CuentaPorPagar.SingleAsync(x => x.CuentaPorPagarId == cxp.CuentaPorPagarId);
        Assert.Equal(resp.AsientoContableId, cxpActualizada.AsientoReconocimientoId);

        var asientoDb = await db.AsientoContable.SingleAsync(a => a.AsientoContableId == resp.AsientoContableId);
        Assert.Equal(ContadorUserId, asientoDb.CreadoPorUsuarioId);
        Assert.Equal("COMPROBANTE_PROVEEDOR", asientoDb.TipoDocumentoOrigen);
        Assert.Equal(comp.ComprobanteProveedorId, asientoDb.DocumentoOrigenId);

        // 2. Idempotencia: reintento devuelve EXISTENTE sin duplicar
        var reintento = await reconocimiento.ReconocerFacturaProveedorAsync(comp.ComprobanteProveedorId, ContadorUserId);
        Assert.Equal("EXISTENTE", reintento.TipoResultado);
        Assert.Equal(resp.AsientoContableId, reintento.AsientoContableId);
        Assert.Equal(1, await db.AsientoContable.CountAsync());

        // 3. Contabilización Propuesto -> Contabilizado vía DAAsientoContable
        var contabilizado = await daAsiento.ContabilizarAsync(
            resp.AsientoContableId,
            ContadorUserId,
            new ContabilizarAsientoDto { RowVersion = resp.RowVersionAsiento });
        Assert.Equal("Contabilizado", contabilizado.Estado);
        Assert.Equal("CONTABILIZADO", contabilizado.TipoResultado);
    }

    [Fact]
    public async Task MotorContable_RechazaPeriodoCerrado_YExigeTerceroCuandoCuentaLoRequiere()
    {
        var (db, _, pcge, daParam, motor, _, _, _) = await CrearEntornoBaseAsync();
        await using var _ = db;

        await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", ContadorUserId);
        await SemillarParametrizacionCompraAsync(db, daParam);

        // Periodo 2026-12 está Cerrado -> 422 NoProcesable
        var exPeriodo = await Assert.ThrowsAsync<AsientoContableException>(() => motor.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
            FechaContable = new DateOnly(2026, 12, 10),
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            SucursalId = 2,
            TerceroTipo = "PROVEEDOR",
            TerceroId = 4,
            DocumentoTipo = "COMPROBANTE_PROVEEDOR",
            DocumentoId = 501,
            Referencia = "FACTURA E004-00000099",
            Glosa = "Compra en periodo cerrado",
            ImporteBase = 100m,
            Impuesto = 18m,
            ImporteTotal = 118m,
            ActorUsuarioId = ContadorUserId
        }));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exPeriodo.Tipo);

        // Sin tercero cuando 4212 exige RequiereTercero -> 422 NoProcesable
        var exTercero = await Assert.ThrowsAsync<AsientoContableException>(() => motor.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
            FechaContable = new DateOnly(2026, 11, 15),
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            SucursalId = 2,
            TerceroTipo = null,
            TerceroId = null,
            DocumentoTipo = "COMPROBANTE_PROVEEDOR",
            DocumentoId = 502,
            Referencia = "FACTURA E004-00000100",
            Glosa = "Compra sin tercero",
            ImporteBase = 100m,
            Impuesto = 18m,
            ImporteTotal = 118m,
            ActorUsuarioId = ContadorUserId
        }));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exTercero.Tipo);
    }

    // =========================================================
    // 4. LIBRO DIARIO, LIBRO MAYOR Y BALANCE DE COMPROBACIÓN
    // =========================================================

    [Fact]
    public async Task LibrosContables_DiarioMayorYBalance_CalculanSaldosInicialesMovimientosYCuadratura()
    {
        var (db, _, pcge, daParam, motor, reconocimiento, daAsiento, daLibros) = await CrearEntornoBaseAsync();
        await using var _ = db;

        await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", ContadorUserId);
        await SemillarParametrizacionCompraAsync(db, daParam);

        // Parametrización PAGO_PROVEEDOR: Debe 4212 / Haber 1041
        var cta4212 = await db.CuentaContable.SingleAsync(c => c.Codigo == "4212");
        var cta1041 = await db.CuentaContable.SingleAsync(c => c.Codigo == "1041");
        await daParam.CrearAsync(new ParametrizacionContableCrearDto
        {
            TipoOperacionCodigo = DAParametrizacionContable.PagoProveedor,
            CuentaDebeId = cta4212.CuentaContableId,
            CuentaHaberId = cta1041.CuentaContableId,
            MonedaCodigo = "PEN",
            FechaInicio = new DateOnly(2026, 1, 1)
        }, ContadorUserId);

        // Asiento 1 (Octubre 2026 - genera saldo inicial para Noviembre): Compra 100 + 18 = 118
        var (compOct, _) = await SemillarFacturaConCxPAsync(db, 101, "E004", "00000001", 100m, 18m, 118m, new DateOnly(2026, 10, 15));
        var recOct = await reconocimiento.ReconocerFacturaProveedorAsync(compOct.ComprobanteProveedorId, ContadorUserId);
        await daAsiento.ContabilizarAsync(recOct.AsientoContableId, ContadorUserId, new ContabilizarAsientoDto { RowVersion = recOct.RowVersionAsiento });

        // Asiento 2 (Noviembre 2026): Compra 45.50 + 8.19 = 53.69
        var (compNov, _) = await SemillarFacturaConCxPAsync(db, 102, "E004", "00000002", 45.50m, 8.19m, 53.69m, new DateOnly(2026, 11, 19));
        var recNov = await reconocimiento.ReconocerFacturaProveedorAsync(compNov.ComprobanteProveedorId, ContadorUserId);
        await daAsiento.ContabilizarAsync(recNov.AsientoContableId, ContadorUserId, new ContabilizarAsientoDto { RowVersion = recNov.RowVersionAsiento });

        // Asiento 3 (Noviembre 2026): Pago de la factura de noviembre (53.69) -> Debe 4212, Haber 1041
        var pagoNov = await motor.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.PagoProveedor,
            FechaContable = new DateOnly(2026, 11, 20),
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            SucursalId = 2,
            TerceroTipo = "PROVEEDOR",
            TerceroId = 4,
            DocumentoTipo = "PAGO_PROVEEDOR",
            DocumentoId = 2001,
            Referencia = "OP-2026-0001",
            Glosa = "Pago factura E004-00000002",
            ImporteBase = 53.69m,
            Impuesto = 0m,
            ImporteTotal = 53.69m,
            ActorUsuarioId = ContadorUserId,
            EstadoInicial = EstadoAsientoContable.Contabilizado
        });
        Assert.Equal("CREADO", pagoNov.TipoResultado);

        // Asiento 4 (Noviembre 2026 - Propuesto sin contabilizar: NO debe aparecer en Diario por defecto ni en Mayor ni en Balance)
        var (compProp, _) = await SemillarFacturaConCxPAsync(db, 103, "E004", "00000003", 200m, 36m, 236m, new DateOnly(2026, 11, 21));
        await reconocimiento.ReconocerFacturaProveedorAsync(compProp.ComprobanteProveedorId, ContadorUserId);

        // --- A) LIBRO DIARIO (Noviembre 2026, paginado) ---
        var diario = await daLibros.ConsultarLibroDiarioAsync(new LibroDiarioFiltroDto
        {
            Ejercicio = 2026,
            Periodo = 11,
            Pagina = 1,
            TamanoPagina = 3
        });
        Assert.Equal(5, diario.TotalRegistros); // 3 líneas compra + 2 líneas pago (excluye propuesto!)
        Assert.Equal(2, diario.TotalPaginas);
        Assert.Equal(3, diario.Items.Count);
        Assert.Equal(107.38m, diario.TotalDebeConsulta);  // 53.69 + 53.69
        Assert.Equal(107.38m, diario.TotalHaberConsulta);

        // Exportación CSV del Libro Diario
        var csvDiario = Encoding.UTF8.GetString(await daLibros.ExportarLibroDiarioCsvAsync(
            new LibroDiarioFiltroDto { Ejercicio = 2026, Periodo = 11 }, "contador@tiendasmass.pe"));
        Assert.Contains("Libro Diario", csvDiario);
        Assert.Contains("TOTALES,,,,,,107.38,107.38", csvDiario);

        // --- B) LIBRO MAYOR (Noviembre 2026 para cuenta 4212) ---
        var mayor = await daLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto
        {
            Ejercicio = 2026,
            Periodo = 11,
            CuentaCodigo = "4212"
        });
        var ctaMayor4212 = Assert.Single(mayor.Cuentas);
        Assert.Equal("ACREEDORA", ctaMayor4212.Naturaleza);
        Assert.Equal(118.00m, ctaMayor4212.SaldoInicial);     // Compra de octubre
        Assert.Equal(53.69m, ctaMayor4212.MovimientoDebe);    // Pago noviembre
        Assert.Equal(53.69m, ctaMayor4212.MovimientoHaber);   // Compra noviembre
        Assert.Equal(118.00m, ctaMayor4212.SaldoFinal);       // 118 + 53.69 - 53.69 = 118.00
        Assert.Equal(2, ctaMayor4212.Movimientos.Count);

        // --- C) BALANCE DE COMPROBACIÓN (Noviembre 2026) ---
        var balance = await daLibros.ConsultarBalanceComprobacionAsync(new BalanceComprobacionFiltroDto
        {
            Ejercicio = 2026,
            Periodo = 11
        });
        Assert.True(balance.CuadraMovimientos);
        Assert.True(balance.CuadraSaldos);
        Assert.Equal(118.00m, balance.TotalSaldoInicialDebe);
        Assert.Equal(118.00m, balance.TotalSaldoInicialHaber);
        Assert.Equal(107.38m, balance.TotalMovimientoDebe);
        Assert.Equal(107.38m, balance.TotalMovimientoHaber);
        Assert.Equal(balance.TotalSaldoFinalDebe, balance.TotalSaldoFinalHaber);
    }

    // =========================================================
    // 5. SEGURIDAD, ROLES Y USUARIOSUCURSAL
    // =========================================================

    [Fact]
    public async Task Seguridad_AdminErpBloqueadoEnLibros_YAlcanceSucursalRetorna403()
    {
        var admin = CreatePrincipal(1, RolesErp.Administrador);
        var contador = CreatePrincipal(ContadorUserId, "CONTADOR");
        var auditor = CreatePrincipal(99, RolesErp.Auditor);

        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libro-diario"), "GET", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libro-mayor"), "GET", admin));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/balance-comprobacion"), "GET", admin));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libro-diario"), "GET", contador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/balance-comprobacion"), "GET", auditor));

        var (db, scope, _, _, _, _, _, daLibros) = await CrearEntornoBaseAsync();
        await using var _ = db;

        scope.PuedeConsultar = false;
        var controller = new LibrosContablesController(daLibros, NullLogger<LibrosContablesController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = contador } }
        };

        var result = await controller.LibroDiario(new LibroDiarioFiltroDto { SucursalId = 2 }, CancellationToken.None);
        var forbidden = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
    }
}
