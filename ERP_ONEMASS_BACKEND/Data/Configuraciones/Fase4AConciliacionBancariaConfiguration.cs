using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase4AConciliacionBancariaConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConciliacionBancaria>(e =>
        {
            e.ToTable("ConciliacionBancaria", t =>
            {
                t.HasCheckConstraint(
                    "CK_ConciliacionBancaria_Periodo",
                    "[Anio] >= 2000 AND [Anio] <= 2100 AND [Mes] >= 1 AND [Mes] <= 12");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_ConciliacionBancaria_Codigo");
            e.HasIndex(x => new { x.CuentaBancariaId, x.Anio, x.Mes })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_ConciliacionBancaria_Cuenta_Anio_Mes");
            e.HasIndex(x => new { x.Anio, x.Mes, x.Estado })
                .HasDatabaseName("IX_ConciliacionBancaria_Periodo_Estado");

            e.HasOne(x => x.CuentaBancaria)
                .WithMany()
                .HasForeignKey(x => x.CuentaBancariaId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(x => x.Lineas)
                .WithOne(l => l.ConciliacionBancaria)
                .HasForeignKey(l => l.ConciliacionBancariaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExtractoBancarioLinea>(e =>
        {
            e.ToTable("ExtractoBancarioLinea", t =>
            {
                t.HasCheckConstraint(
                    "CK_ExtractoBancarioLinea_Importes",
                    "[NumeroLinea] > 0 AND [Cargo] >= 0 AND [Abono] >= 0 AND (([Cargo] > 0 AND [Abono] = 0) OR ([Abono] > 0 AND [Cargo] = 0))");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.ConciliacionBancariaId, x.NumeroLinea })
                .IsUnique()
                .HasDatabaseName("UX_ExtractoBancarioLinea_Conciliacion_NumeroLinea");
            e.HasIndex(x => x.MovimientoBancarioId)
                .IsUnique()
                .HasFilter("[MovimientoBancarioId] IS NOT NULL AND [Habilitado] = 1")
                .HasDatabaseName("UX_ExtractoBancarioLinea_MovimientoBancarioId");
            e.HasIndex(x => new { x.ConciliacionBancariaId, x.Estado, x.Fecha, x.ReferenciaNormalizada })
                .HasDatabaseName("IX_ExtractoBancarioLinea_BusquedaEmparejamiento");

            e.HasOne(x => x.MovimientoBancario)
                .WithMany()
                .HasForeignKey(x => x.MovimientoBancarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
