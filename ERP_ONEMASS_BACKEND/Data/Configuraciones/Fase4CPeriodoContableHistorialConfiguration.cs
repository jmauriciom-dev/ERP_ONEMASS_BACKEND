using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase4CPeriodoContableHistorialConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PeriodoContableHistorial>(e =>
        {
            e.ToTable("PeriodoContableHistorial");
            e.HasKey(x => x.PeriodoContableHistorialId);
            e.Property(x => x.Accion).HasMaxLength(30).IsRequired();
            e.Property(x => x.Motivo).HasMaxLength(500);
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

            e.HasIndex(x => new { x.PeriodoContableId, x.FechaEvento })
                .HasDatabaseName("IX_PeriodoContableHistorial_Periodo_Fecha");

            e.HasOne(x => x.PeriodoContable)
                .WithMany()
                .HasForeignKey(x => x.PeriodoContableId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
