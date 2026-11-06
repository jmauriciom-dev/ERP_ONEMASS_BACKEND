using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data;

public class AppDbContext : DbContext
{
    // La cadena de conexión ya no vive aquí: se toma de appsettings.json
    // o, en cada máquina, de los User Secrets (ConnectionStrings:DefaultConnection)
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<OrdenCompra> OrdenesCompra => Set<OrdenCompra>();
    public DbSet<OrdenCompraDetalle> OrdenesCompraDetalle => Set<OrdenCompraDetalle>();
    public DbSet<Recepcion> Recepciones => Set<Recepcion>();
    public DbSet<RecepcionDetalle> RecepcionesDetalle => Set<RecepcionDetalle>();
    public DbSet<InspeccionLote> InspeccionesLote => Set<InspeccionLote>();
    public DbSet<Comprobante> Comprobantes => Set<Comprobante>();
    public DbSet<Discrepancias> Discrepancias => Set<Discrepancias>();
    public DbSet<OrdenIngreso> OrdenesIngreso => Set<OrdenIngreso>();

    protected override void ConfigureConventions(ModelConfigurationBuilder cb)
    {
        base.ConfigureConventions(cb);

        // Los estados se guardan como texto legible ("Aprobado") y no como número
        cb.Properties<EstadoGuia>().HaveConversion<string>().HaveMaxLength(20);
        cb.Properties<EstadoRecepcion>().HaveConversion<string>().HaveMaxLength(20);
        cb.Properties<EstadoConteo>().HaveConversion<string>().HaveMaxLength(20);
        cb.Properties<ResultadoLote>().HaveConversion<string>().HaveMaxLength(20);
        cb.Properties<ResultadoComprobante>().HaveConversion<string>().HaveMaxLength(20);
        cb.Properties<TipoDiscrepancia>().HaveConversion<string>().HaveMaxLength(20);
        cb.Properties<EstadoOrdenCompra>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        mb.Entity<Producto>().HasIndex(p => p.Sku).IsUnique();
        mb.Entity<OrdenCompra>().HasIndex(o => o.Numero).IsUnique();
        mb.Entity<OrdenIngreso>().HasIndex(o => o.Numero).IsUnique();

        mb.Entity<Recepcion>().Property(r => r.Temperatura).HasPrecision(5, 1);
        mb.Entity<InspeccionLote>().Property(i => i.VidaUtilPct).HasPrecision(5, 2);
        mb.Entity<Comprobante>().Property(c => c.Importe).HasPrecision(18, 2);
        // Datos semilla: los mismos de prueba que usa el frontend
        mb.Entity<Proveedor>().HasData(
            new Proveedor { Id = 1, Ruc = "20123456789", RazonSocial = "Alicorp S.A.A." });

        mb.Entity<Producto>().HasData(
            new Producto { Id = 1, Sku = "10045", Nombre = "Arroz Costeño 750g", VidaUtilTotalDias = 365 },
            new Producto { Id = 2, Sku = "10046", Nombre = "Aceite Primor 1L", VidaUtilTotalDias = 540 },
            new Producto { Id = 3, Sku = "10047", Nombre = "Leche Gloria 400g", VidaUtilTotalDias = 180 });

        mb.Entity<OrdenCompra>().HasData(
            new OrdenCompra
            {
                Id = 1,
                Numero = "OC-2026-000231",
                ProveedorId = 1,
                Fecha = new DateTime(2026, 10, 28),
                Estado = EstadoOrdenCompra.Emitida
            });

        mb.Entity<OrdenCompraDetalle>().HasData(
            new OrdenCompraDetalle { Id = 1, OrdenCompraId = 1, ProductoId = 1, CantidadOrdenada = 500 },
            new OrdenCompraDetalle { Id = 2, OrdenCompraId = 1, ProductoId = 2, CantidadOrdenada = 200 },
            new OrdenCompraDetalle { Id = 3, OrdenCompraId = 1, ProductoId = 3, CantidadOrdenada = 300 });
        // En un ERP no se borra en cascada: evita borrados accidentales y
        // los errores de "múltiples rutas en cascada" de SQL Server
        foreach (var fk in mb.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}