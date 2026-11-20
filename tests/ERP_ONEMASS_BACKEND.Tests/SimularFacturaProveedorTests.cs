using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class SimularFacturaProveedorTests
{
    private const int UsuarioOperadorId = 77;

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"SimularFactura-{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ClaimsPrincipal CreatePrincipal(int userId, string role)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role),
            new(ClaimTypes.Name, "operador@tiendasmass.pe")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test-auth"));
    }

    private sealed class ScopeMock : ISucursalScopeService
    {
        public bool PuedeOperar { get; set; } = true;

        public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new AlcanceTerritorialUsuario(UsuarioOperadorId, true, true, true, true, null, [], new HashSet<int>(), new HashSet<int>()));

        public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);

        public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(PuedeOperar);
        public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        {
            if (!PuedeOperar)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    $"El usuario no tiene permiso operativo sobre la sucursal {sucursalId}.");
            }
            return Task.CompletedTask;
        }

        public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
        public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "ERP_ONEMASS_BACKEND";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class TestContext : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public ScopeMock Scope { get; }
        public TestHostEnvironment Environment { get; }
        public DASimulacionFacturaProveedor SimulacionService { get; }
        public RecepcionesController Controller { get; }

        public TestContext(ApplicationDbContext db)
        {
            Db = db;
            Scope = new ScopeMock();
            Environment = new TestHostEnvironment();
            SimulacionService = new DASimulacionFacturaProveedor(
                db,
                Scope,
                NullLogger<DASimulacionFacturaProveedor>.Instance);

            var daRecepcion = new DARecepcion(db, Scope);
            var documental = new DARecepcionDocumental(db, daRecepcion, new SunatSimulado(), Scope);
            var conteo = new DAConteoRecepcion(db, daRecepcion);
            var calidad = new DAInspeccionCalidad(db, daRecepcion);
            var comprobante = new DAComprobanteRecepcion(db, daRecepcion);
            var cierre = new DACierreRecepcion(db, daRecepcion, Scope);

            Controller = new RecepcionesController(
                daRecepcion,
                documental,
                conteo,
                calidad,
                comprobante,
                cierre,
                SimulacionService,
                Environment,
                NullLogger<RecepcionesController>.Instance);

            Controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = CreatePrincipal(UsuarioOperadorId, "OPERADOR_RECEPCION")
                }
            };
        }

        public async Task SemillarCasoAcademicoAsync(EstadoRecepcion estadoRecepcion = EstadoRecepcion.Conforme)
        {
            var proveedor = new Proveedor
            {
                ProveedorId = 4,
                Ruc = "20999999994",
                RazonSocial = "Distribuidora Mayorista S.A.",
                MonedaCodigo = "PEN",
                Habilitado = true
            };

            var moneda = new Moneda
            {
                MonedaCodigo = "PEN",
                Nombre = "Sol",
                Simbolo = "S/",
                EsMonedaBase = true
            };

            var condicionPago = new CondicionPago
            {
                CondicionPagoId = 1,
                Codigo = "CONTADO",
                Nombre = "Contado",
                EsContado = true,
                Habilitado = true
            };

            var sucursal = new Sucursal
            {
                Id = 2,
                Codigo = "TIENDA-002",
                Nombre = "Tienda Mass 002",
                TipoSucursal = "TIENDA",
                Direccion = "Av. Los Sauces 123",
                Ubigeo = "150101",
                Activo = true,
                Habilitado = true
            };

            var unidad = new UnidadMedida
            {
                Id = 1,
                CodigoSunat = "NIU",
                Abreviatura = "UND",
                Nombre = "Unidad",
                Activo = true,
                Habilitado = true
            };

            var producto = new Producto
            {
                Id = 17,
                SKU = "PROD-0017",
                Nombre = "Arroz Costeño Extra 1kg",
                TipoCatalogo = "MATERIAL",
                UnidadMedidaId = unidad.Id,
                UnidadMedida = unidad,
                Habilitado = true
            };

            var tipoComprobante = new TipoComprobante
            {
                TipoComprobanteCodigo = "FACTURA",
                Nombre = "Factura Electrónica",
                CodigoSunat = "01",
                IncrementaDeuda = true,
                Habilitado = true
            };

            var orden = new OrdenCompra
            {
                Id = 9,
                Numero = "OC-2026-0004",
                ProveedorId = proveedor.ProveedorId,
                Proveedor = proveedor,
                SucursalId = sucursal.Id,
                Sucursal = sucursal,
                CondicionPagoId = condicionPago.CondicionPagoId,
                CondicionPago = condicionPago,
                MonedaCodigo = "PEN",
                TipoCambio = 1.000000m,
                FechaEmision = HoraPeru.Hoy(),
                Subtotal = 45.50m,
                DescuentoTotal = 0.00m,
                ImpuestoTotal = 8.19m,
                ImporteTotal = 53.69m,
                Estado = "RECIBIDA",
                Habilitado = true
            };

            var lineaOrden = new OrdenCompraDetalle
            {
                Id = 9,
                OrdenCompraId = orden.Id,
                OrdenCompra = orden,
                ProductoId = producto.Id,
                Producto = producto,
                NumeroLinea = 1,
                CantidadOrdenada = 10.000m,
                CantidadRecibida = 10.000m,
                PrecioUnitario = 4.5500m,
                PorcentajeImpuesto = 18m,
                PorcentajeDescuento = 0m,
                Subtotal = 45.50m,
                ImporteImpuesto = 8.19m,
                ImporteTotal = 53.69m,
                Estado = "RECIBIDA"
            };

            var recepcion = new Recepcion
            {
                Id = 9,
                Numero = "REC-2026-000004",
                OrdenCompraId = orden.Id,
                OrdenCompra = orden,
                ProveedorId = proveedor.ProveedorId,
                Proveedor = proveedor,
                SucursalId = sucursal.Id,
                Sucursal = sucursal,
                FechaLlegada = DateTime.UtcNow,
                Placa = "ABC-123",
                Transportista = "Transportes Mass",
                RucTransportista = "20100000001",
                ConductorNombre = "Juan Perez",
                ConductorDocumento = "44556677",
                SerieGuia = "T001",
                NumeroGuia = "00000004",
                FechaEmisionGuia = HoraPeru.Hoy(),
                EstadoGuia = EstadoGuia.Valida,
                Estado = estadoRecepcion,
                Habilitado = true
            };

            var detalleRecepcion = new RecepcionDetalle
            {
                Id = 9,
                RecepcionId = recepcion.Id,
                Recepcion = recepcion,
                NumeroLinea = 1,
                OrdenCompraDetalleId = lineaOrden.Id,
                OrdenCompraDetalle = lineaOrden,
                ProductoId = producto.Id,
                Producto = producto,
                CantidadOC = 10.000m,
                CantidadGuia = 10.000m,
                CantidadContada = 10.000m,
                CantidadAceptada = 10.000m,
                CantidadRechazada = 0.000m,
                PrecioUnitarioOC = 4.5500m,
                EstadoConteo = EstadoConteo.Conforme,
                Habilitado = true
            };

            recepcion.Detalles.Add(detalleRecepcion);
            orden.Detalles.Add(lineaOrden);

            Db.AddRange(proveedor, moneda, condicionPago, sucursal, unidad, producto, tipoComprobante, orden, recepcion);
            await Db.SaveChangesAsync();
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private static SimularFacturaProveedorDto CrearDtoAcademico() => new()
    {
        TipoComprobanteCodigo = "FACTURA",
        Serie = "E004",
        Numero = "00000001",
        FechaEmision = HoraPeru.Hoy()
    };

    [Fact]
    public async Task Req01_Recepcion9Conforme_CreaFactura_Retorna201()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var result = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var created = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(created.Value);
        Assert.Equal("CREADO", resp.TipoResultado);
        Assert.Equal("Factura académica simulada registrada correctamente.", resp.Mensaje);
    }

    [Fact]
    public async Task Req02_Deriva_OrdenCompraId_9()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var result = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(result);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(created.Value);

        Assert.Equal(9, resp.OrdenCompraId);
        var comprobante = await tc.Db.ComprobanteProveedor.SingleAsync();
        Assert.Equal(9, comprobante.OrdenCompraId);
    }

    [Fact]
    public async Task Req03_Deriva_ProveedorId_4()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var comprobante = await tc.Db.ComprobanteProveedor.SingleAsync();
        Assert.Equal(4, comprobante.ProveedorId);
    }

    [Fact]
    public async Task Req04_Deriva_SucursalId_2()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var recepcion = await tc.Db.Recepcion.FindAsync(9L);
        Assert.NotNull(recepcion);
        Assert.Equal(2, recepcion.SucursalId);
    }

    [Fact]
    public async Task Req05_Crea_ProductoId_17()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var detalle = await tc.Db.ComprobanteProveedorDetalle.SingleAsync();
        Assert.Equal(17, detalle.ProductoId);
    }

    [Fact]
    public async Task Req06_Factura_CantidadAceptada_10()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var detalle = await tc.Db.ComprobanteProveedorDetalle.SingleAsync();
        Assert.Equal(10.000m, detalle.Cantidad);
    }

    [Fact]
    public async Task Req07_Precio_4_55()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var detalle = await tc.Db.ComprobanteProveedorDetalle.SingleAsync();
        Assert.Equal(4.5500m, detalle.PrecioUnitario);
    }

    [Fact]
    public async Task Req08_Subtotal_45_50()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var result = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(result);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(created.Value);

        Assert.Equal(45.50m, resp.Subtotal);
        var comprobante = await tc.Db.ComprobanteProveedor.SingleAsync();
        Assert.Equal(45.50m, comprobante.Subtotal);
    }

    [Fact]
    public async Task Req09_Impuesto_8_19()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var result = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(result);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(created.Value);

        Assert.Equal(8.19m, resp.Impuesto);
        var comprobante = await tc.Db.ComprobanteProveedor.SingleAsync();
        Assert.Equal(8.19m, comprobante.Impuesto);
    }

    [Fact]
    public async Task Req10_Total_53_69()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var result = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(result);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(created.Value);

        Assert.Equal(53.69m, resp.ImporteTotal);
        var comprobante = await tc.Db.ComprobanteProveedor.SingleAsync();
        Assert.Equal(53.69m, comprobante.ImporteTotal);
    }

    [Fact]
    public async Task Req11_Crea_Validacion_PENDIENTE()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var result = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(result);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(created.Value);

        Assert.Equal("PENDIENTE", resp.ResultadoValidacion);

        var validacion = await tc.Db.ValidacionDocumentaria.SingleAsync();
        Assert.Equal("PENDIENTE", validacion.ResultadoCodigo);
        Assert.True(validacion.ExpedienteCompleto);
        Assert.True(validacion.ProveedorValido);
        Assert.True(validacion.ComprobanteValido);
        Assert.False(validacion.ComprobanteDuplicado);
        Assert.False(validacion.DocumentosCoincidentes);
        Assert.Equal("Factura académica simulada. Pendiente de validación de tres vías.", validacion.ObservacionGeneral);
    }

    [Fact]
    public async Task Req12_No_Crea_CuentaPorPagar()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var cantidadCxP = await tc.Db.CuentaPorPagar.CountAsync();
        Assert.Equal(0, cantidadCxP);
    }

    [Fact]
    public async Task Req13_Reintento_NoDuplica_RetornaExistente_200()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        var primerResultado = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var created = Assert.IsType<ObjectResult>(primerResultado);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);

        var reintentoResultado = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);
        var ok = Assert.IsType<OkObjectResult>(reintentoResultado);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        var resp = Assert.IsType<FacturaProveedorSimuladaRespuestaDto>(ok.Value);
        Assert.Equal("EXISTENTE", resp.TipoResultado);

        var totalComprobantes = await tc.Db.ComprobanteProveedor.CountAsync();
        Assert.Equal(1, totalComprobantes);
    }

    [Fact]
    public async Task Req14_SerieYNumero_DuplicadosEnOtraRecepcion_Generan409()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        // 1. Simular exitosamente para recepción 9
        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        // 2. Semillar una segunda recepción con mismo proveedor
        var recepcion2 = new Recepcion
        {
            Id = 10,
            Numero = "REC-2026-000005",
            OrdenCompraId = 9,
            ProveedorId = 4,
            SucursalId = 2,
            FechaLlegada = DateTime.UtcNow,
            Placa = "ABC-124",
            Transportista = "Transportes Mass",
            RucTransportista = "20100000001",
            ConductorNombre = "Carlos Lopez",
            ConductorDocumento = "44556688",
            SerieGuia = "T001",
            NumeroGuia = "00000005",
            FechaEmisionGuia = HoraPeru.Hoy(),
            EstadoGuia = EstadoGuia.Valida,
            Estado = EstadoRecepcion.Conforme,
            Habilitado = true
        };
        var detalle2 = new RecepcionDetalle
        {
            Id = 10,
            RecepcionId = 10,
            NumeroLinea = 1,
            OrdenCompraDetalleId = 9,
            ProductoId = 17,
            CantidadOC = 10.000m,
            CantidadGuia = 10.000m,
            CantidadContada = 10.000m,
            CantidadAceptada = 10.000m,
            CantidadRechazada = 0.000m,
            PrecioUnitarioOC = 4.5500m,
            EstadoConteo = EstadoConteo.Conforme,
            Habilitado = true
        };
        recepcion2.Detalles.Add(detalle2);
        tc.Db.Recepcion.Add(recepcion2);
        await tc.Db.SaveChangesAsync();

        // 3. Intentar registrar la misma serie y número en la recepción 10
        var resultadoDuplicado = await tc.Controller.SimularFacturaProveedor(10, CrearDtoAcademico(), CancellationToken.None);

        var conflict = Assert.IsType<ObjectResult>(resultadoDuplicado);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task Req15_Recepcion_EnProceso_Genera422()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync(EstadoRecepcion.EnProceso);

        var resultado = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var unprocessable = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, unprocessable.StatusCode);
    }

    [Fact]
    public async Task Req16_Usuario_SinPuedeOperar_EnSucursal_Recibe403()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        // Denegar permiso operativo en la sucursal
        tc.Scope.PuedeOperar = false;

        var resultado = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task Req17_Production_BloqueaSimulador_Retorna404()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        // Configurar entorno en Production
        tc.Environment.EnvironmentName = Environments.Production;

        var resultado = await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task Req18_Auditoria_UsaUsuarioJwt_EnCreadoPorUsuarioId()
    {
        await using var tc = new TestContext(CreateDbContext());
        await tc.SemillarCasoAcademicoAsync();

        await tc.Controller.SimularFacturaProveedor(9, CrearDtoAcademico(), CancellationToken.None);

        var comprobante = await tc.Db.ComprobanteProveedor.SingleAsync();
        Assert.Equal(UsuarioOperadorId, comprobante.CreadoPorUsuarioId);

        var validacion = await tc.Db.ValidacionDocumentaria.SingleAsync();
        Assert.Equal(UsuarioOperadorId, validacion.CreadoPorUsuarioId);

        var control = await tc.Db.ControlComprobante.SingleAsync();
        Assert.Equal(UsuarioOperadorId, control.CreadoPorUsuarioId);

        var docRecibido = await tc.Db.DocumentoProveedorRecibido.SingleAsync();
        Assert.Equal(UsuarioOperadorId, docRecibido.RecibidoPorUsuarioId);
    }
}
