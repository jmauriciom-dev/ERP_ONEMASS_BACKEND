using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;

var builder = WebApplication.CreateBuilder(args);
var conneccionBaseDatos = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? builder.Configuration["DefaultConnection"]
            ?? throw new InvalidOperationException("ConexionInvalida string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(conneccionBaseDatos));  
// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
