using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var conexionBaseDatos =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "No se encontró ConnectionStrings:DefaultConnection."
    );

builder.Services.AddDbContext<ApplicationDbContext>(
    options =>
        options.UseSqlServer(
            builder.Configuration.GetConnectionString(
                "DefaultConnection"
            ),
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 6,
                    maxRetryDelay:
                        TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null
                );

                sqlOptions.CommandTimeout(60);
            }
        )
);
// Add services to the container.
builder.Services.AddControllersWithViews();
const string PoliticaCors = "FrontendOneMass";






//servicios de acceso a datos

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
builder.Services.AddScoped<LectorFacturaXmlService>();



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

////PRrrrrrrrrrrrrrrrr
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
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
