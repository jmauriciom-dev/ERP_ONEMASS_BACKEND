using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var conexionBaseDatos =
    builder.Configuration.GetConnectionString(
        "DefaultConnection"
    )
    ?? throw new InvalidOperationException(
        "No se encontró ConnectionStrings:DefaultConnection."
    );

<<<<<<< HEAD
builder.Services.AddDbContext<ApplicationDbContext>(
    options =>
        options.UseSqlServer(
            conexionBaseDatos,
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 6,
                    maxRetryDelay:
                        TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null
                );
=======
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
>>>>>>> 5656221e8d592984b42683d218625c2a2e81aa97

builder.Services.AddControllersWithViews();

// Servicios de acceso a datos del equipo
builder.Services.AddScoped<DAProveedor>();
builder.Services.AddScoped<DAMoneda>();
builder.Services.AddScoped<DATipoCambio>();
builder.Services.AddScoped<DATipoComprobante>();
builder.Services.AddScoped<DACondicionPago>();
builder.Services.AddScoped<DACentroCosto>();
builder.Services.AddScoped<DAEntidadBancaria>();
builder.Services.AddScoped<DACuentaBancaria>();
builder.Services.AddScoped<DACuentaContable>();
builder.Services.AddScoped<DAComprobanteProveedor>();
builder.Services.AddScoped<DAOrdenCompra>();
builder.Services.AddScoped<DACicloPlaneamiento>();
builder.Services.AddScoped<LectorFacturaXmlService>();
builder.Services.AddScoped<DAPedidoReposicion>();
builder.Services.AddScoped<DADespacho>();

// 2. Política CORS unificada
const string PoliticaCors = "FrontendOneMass";
builder.Services.AddCors(options =>
{
    options.AddPolicy(PoliticaCors, policy =>
    {
        policy
            .WithOrigins(
                "https://erp-onemass-frontend.pages.dev",
                "http://localhost:4200"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// app.UseHttpsRedirection();
app.UseRouting();

app.UseCors(PoliticaCors);

app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();