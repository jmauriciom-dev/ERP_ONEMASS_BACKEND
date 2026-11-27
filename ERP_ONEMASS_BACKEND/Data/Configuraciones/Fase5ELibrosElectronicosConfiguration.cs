using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase5ELibrosElectronicosConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConfiguracionLibroElectronico>(e =>
        {
            e.ToTable("ConfiguracionLibroElectronico", t =>
            {
                t.HasCheckConstraint("CK_ConfigLibro_Sistema", "[Sistema] IN ('PLE', 'SIRE')");
                t.HasCheckConstraint("CK_ConfigLibro_Ruc", "LEN([RucEmpresa]) = 11");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.RucEmpresa, x.Sistema, x.CodigoLibro })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Activo] = 1")
                .HasDatabaseName("UX_ConfigLibro_Ruc_Sistema_Codigo_Activa");
        });

        modelBuilder.Entity<GeneracionLibroElectronico>(e =>
        {
            e.ToTable("GeneracionLibroElectronico", t =>
            {
                t.HasCheckConstraint("CK_GenLibro_Mes", "[Mes] >= 1 AND [Mes] <= 12");
                t.HasCheckConstraint("CK_GenLibro_Version", "[NumeroVersion] >= 1");
                t.HasCheckConstraint("CK_GenLibro_Registros", "[NumeroRegistros] >= 0");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_GeneracionLibro_Codigo");
            e.HasIndex(x => new { x.CodigoLibro, x.Anio, x.Mes, x.NumeroVersion })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_GeneracionLibro_Libro_Periodo_Version");
            e.HasIndex(x => new { x.Anio, x.Mes, x.Sistema })
                .HasDatabaseName("IX_GeneracionLibro_Periodo_Sistema");

            e.HasOne(x => x.ConfiguracionLibroElectronico).WithMany()
                .HasForeignKey(x => x.ConfiguracionLibroElectronicoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Observaciones).WithOne(o => o.GeneracionLibroElectronico)
                .HasForeignKey(o => o.GeneracionLibroElectronicoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GeneracionLibroElectronicoObservacion>(e =>
        {
            e.ToTable("GeneracionLibroElectronicoObservacion");
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.GeneracionLibroElectronicoId, x.Severidad })
                .HasDatabaseName("IX_GenLibroObs_Gen_Severidad");
        });
    }
}
