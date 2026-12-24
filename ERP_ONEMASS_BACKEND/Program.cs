using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.ActivosFijos;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios.Comprobantes;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Cobranzas;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var conexionBaseDatos =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró ConnectionStrings:DefaultConnection.");

// 1. Conexión a SQL Server con reintento automático para evitar microcortes en Azure
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        conexionBaseDatos,
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 6,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null
            );
            sqlOptions.CommandTimeout(60);
        }
    ));

builder.Services.AddControllersWithViews()
    .AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler =
        System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);
builder.Services.AddAuthentication(SesionAuthenticationHandler.Esquema)
    .AddScheme<AuthenticationSchemeOptions, SesionAuthenticationHandler>(SesionAuthenticationHandler.Esquema, _ => { });
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<IAuditoriaSeguridadService, AuditoriaSeguridadService>();
builder.Services.AddScoped<SeguridadService>();
builder.Services.AddScoped<ISucursalScopeService, SucursalScopeService>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AccesoSeguridad", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});
builder.Services.AddOptions<PaymentsOptions>()
    .Bind(builder.Configuration.GetSection("Payments"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.Configure<IngresoFacturaProveedorOptions>(
    builder.Configuration.GetSection("IngresoFacturaProveedor"));

// Servicios de acceso a datos del equipo
builder.Services.AddScoped<DAProveedor>();
builder.Services.AddScoped<DAPrecioProveedorProducto>();
builder.Services.AddScoped<DAProducto>();
builder.Services.AddScoped<DAInventario>();
builder.Services.AddScoped<DAAlmacen>();
builder.Services.AddScoped<DAActivoFijo>();
builder.Services.AddScoped<DAMoneda>();
builder.Services.AddScoped<DATipoCambio>();
builder.Services.AddScoped<DATipoComprobante>();
builder.Services.AddScoped<DACondicionPago>();
builder.Services.AddScoped<DACentroCosto>();
builder.Services.AddScoped<DASucursal>();
builder.Services.AddScoped<DAEntidadBancaria>();
builder.Services.AddScoped<DACuentaBancaria>();
builder.Services.AddScoped<DACuentaContable>();
builder.Services.AddScoped<DAComprobanteProveedor>();
builder.Services.AddScoped<DACuentaPorPagar>();
builder.Services.AddScoped<DAProgramacionPago>();
builder.Services.AddScoped<DAOrdenPago>();
builder.Services.AddScoped<DAPeriodoContable>();
builder.Services.AddScoped<DAParametrizacionContable>();
builder.Services.AddScoped<DAEjecucionOrdenPago>();
builder.Services.AddScoped<DAAplicacionPago>();
builder.Services.AddScoped<DAAsientoContable>();
builder.Services.AddScoped<AsientoManualReversionService>();
builder.Services.AddScoped<CierrePeriodoContableService>();
builder.Services.AddScoped<EstadosFinancierosService>();
builder.Services.AddScoped<ActivosFijosContabilidadService>();
builder.Services.AddScoped<NotasCreditoDebitoService>();
builder.Services.AddScoped<LiquidacionIgvService>();
builder.Services.AddScoped<DetraccionesService>();
builder.Services.AddScoped<LibrosElectronicosPleSireService>();
builder.Services.AddScoped<DALibrosContables>();
builder.Services.AddScoped<PlanContablePcgeService>();
builder.Services.AddScoped<GeneradorAsientoService>();
builder.Services.AddScoped<IContabilizacionService, MotorContableService>();
builder.Services.AddScoped<ReconocimientoCompraService>();
builder.Services.AddScoped<DestinoCompraService>();
builder.Services.AddScoped<ReconocimientoVentaService>();
builder.Services.AddScoped<CostoVentaService>();
builder.Services.AddScoped<CobranzaContableService>();
builder.Services.AddScoped<VentasService>();
builder.Services.AddScoped<ICuentaPorCobrarService, CuentaPorCobrarService>();
builder.Services.AddScoped<ICobranzaService, CobranzaService>();
builder.Services.AddScoped<IngresosEgresosTesoreriaService>();
builder.Services.AddScoped<CajaFondoFijoService>();
builder.Services.AddScoped<ContabilidadFase3Service>();
builder.Services.AddScoped<BancosTesoreriaService>();
builder.Services.AddScoped<ConciliacionBancariaService>();
builder.Services.AddScoped<DASolicitudPedido>();
builder.Services.AddScoped<DASolicitudCotizacion>();
builder.Services.AddScoped<DAOrdenCompra>();
builder.Services.AddScoped<DARecepcion>();
builder.Services.AddScoped<ISunatService, SunatSimulado>();
builder.Services.AddScoped<DARecepcionDocumental>();
builder.Services.AddScoped<DAConteoRecepcion>();
builder.Services.AddScoped<DAInspeccionCalidad>();
builder.Services.AddScoped<DAComprobanteRecepcion>();
builder.Services.AddScoped<DASimulacionFacturaProveedor>();
builder.Services.AddScoped<DACierreRecepcion>();
builder.Services.AddScoped<DACicloPlaneamiento>();
builder.Services.AddScoped<DACatalogosCompartidos>();
builder.Services.AddScoped<LectorFacturaXmlService>();
builder.Services.AddScoped<IIngresoFacturaProveedorService, IngresoFacturaProveedorService>();
builder.Services.AddScoped<DAPedidoReposicion>();
builder.Services.AddScoped<DADespacho>();
builder.Services.AddScoped<DADatasetLogistico>();
builder.Services.AddScoped<DADatosConsolidados>();
builder.Services.AddScoped<DAFeatureDemanda>();
builder.Services.AddScoped<DAModeloDemanda>();
builder.Services.AddScoped<DAValidacionModelo>();
builder.Services.AddScoped<DAClasificacionAbc>();
builder.Services.AddScoped<DAPoliticaStock>();
builder.Services.AddScoped<DANecesidadReposicion>();
builder.Services.AddScoped<DAPlanReabastecimiento>();

// 2. Política CORS parametrizada desde configuración (Cors:AllowedOrigins)
const string PoliticaCors = "FrontendOneMass";
var origenesCorsPermitidos = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?.Where(o => !string.IsNullOrWhiteSpace(o))
    .Select(o => o.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (origenesCorsPermitidos is null || origenesCorsPermitidos.Length == 0)
{
    origenesCorsPermitidos = ["http://localhost:4200", "https://localhost:7119"];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(PoliticaCors, policy =>
    {
        policy
            .WithOrigins(origenesCorsPermitidos)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(new
                {
                    mensaje = "Ocurrió un error interno en el servidor."
                });
                return;
            }

            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync("Ocurrió un error interno en el servidor.");
        });
    });
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseCors(PoliticaCors);
app.UseRateLimiter();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud(
            context.Request.Path,
            context.Request.Method,
            context.User))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new
        {
            codigo = "CAMBIO_CONTRASENA_OBLIGATORIO",
            mensaje = "Debes cambiar tu contraseña antes de continuar operando en el ERP.",
            requiereCambioContrasena = true
        });
        return;
    }
    await next();
});
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") &&
        !context.Request.Path.StartsWithSegments("/api/seguridad") &&
        !context.Request.Path.StartsWithSegments("/api/salud") &&
        context.User.Identity?.IsAuthenticated == true &&
        !AccesoModulosApi.Permitido(
            context.Request.Path,
            context.Request.Method,
            context.User,
            app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing")))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllers().RequireAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
