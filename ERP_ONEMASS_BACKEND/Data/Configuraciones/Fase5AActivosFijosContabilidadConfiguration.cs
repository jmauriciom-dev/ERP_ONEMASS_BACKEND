using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase5AActivosFijosContabilidadConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ParametrizacionContableActivoFijo>(e =>
        {
            e.ToTable("ParametrizacionContableActivoFijo", table =>
            {
                table.HasCheckConstraint("CK_ParamActivoFijo_VidaUtil", "[VidaUtilMeses] > 0");
                table.HasCheckConstraint("CK_ParamActivoFijo_ValorResidual", "[ValorResidualPorDefecto] >= 0");
                table.HasCheckConstraint("CK_ParamActivoFijo_PorcentajeResidual", "[PorcentajeValorResidual] IS NULL OR ([PorcentajeValorResidual] >= 0 AND [PorcentajeValorResidual] < 100)");
                table.HasCheckConstraint("CK_ParamActivoFijo_Vigencia", "[FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]");
            });

            e.HasKey(x => x.ParametrizacionContableActivoFijoId);
            e.Property(x => x.MetodoDepreciacion).HasMaxLength(30).IsRequired();
            e.Property(x => x.PoliticaInicioDepreciacion).HasMaxLength(30).IsRequired();
            e.Property(x => x.ValorResidualPorDefecto).HasPrecision(18, 2);
            e.Property(x => x.PorcentajeValorResidual).HasPrecision(5, 2);
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

            e.HasIndex(x => new { x.ClaseActivoId, x.Activo, x.Habilitado, x.FechaInicioVigencia })
                .HasDatabaseName("IX_ParametrizacionActivoFijo_Clase_Vigencia");

            e.HasOne(x => x.ClaseActivo)
                .WithMany()
                .HasForeignKey(x => x.ClaseActivoId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CuentaActivo)
                .WithMany()
                .HasForeignKey(x => x.CuentaActivoId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CuentaDepreciacionAcumulada)
                .WithMany()
                .HasForeignKey(x => x.CuentaDepreciacionAcumuladaId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CuentaGastoDepreciacion)
                .WithMany()
                .HasForeignKey(x => x.CuentaGastoDepreciacionId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CuentaOrigenCapitalizacionPorDefecto)
                .WithMany()
                .HasForeignKey(x => x.CuentaOrigenCapitalizacionPorDefectoId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CentroCosto)
                .WithMany()
                .HasForeignKey(x => x.CentroCostoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ActivoFijo>(e =>
        {
            e.ToTable(table =>
            {
                table.HasCheckConstraint("CK_ActivoFijo_Mejoras", "[TotalMejorasCapitalizadas] >= 0");
            });

            e.HasIndex(x => x.AsientoCapitalizacionId)
                .IsUnique()
                .HasDatabaseName("UX_ActivoFijo_AsientoCapitalizacion")
                .HasFilter("[AsientoCapitalizacionId] IS NOT NULL");

            e.HasOne(x => x.AsientoCapitalizacion)
                .WithMany()
                .HasForeignKey(x => x.AsientoCapitalizacionId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CuentaOrigenCapitalizacion)
                .WithMany()
                .HasForeignKey(x => x.CuentaOrigenCapitalizacionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DepreciacionActivo>(e =>
        {
            e.ToTable(table =>
            {
                table.HasCheckConstraint("CK_DepreciacionActivo_Mes", "[Mes] >= 1 AND [Mes] <= 12");
                table.HasCheckConstraint("CK_DepreciacionActivo_Cuota", "[CuotaDepreciacionMes] > 0");
            });

            e.Property(x => x.Estado).HasMaxLength(20).HasDefaultValue("GENERADA").IsRequired();
            e.Property(x => x.MetodoDepreciacion).HasMaxLength(30).HasDefaultValue("LINEA_RECTA").IsRequired();
            e.Property(x => x.BaseDepreciableAplicada).HasPrecision(18, 2);

            e.HasIndex(x => new { x.ActivoFijoId, x.Anio, x.Mes })
                .IsUnique()
                .HasDatabaseName("UX_DepreciacionActivo_Activo_Periodo_Activa")
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 'REVERTIDA'");

            e.HasOne(x => x.AsientoContable)
                .WithMany()
                .HasForeignKey(x => x.AsientoContableId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.AsientoReversion)
                .WithMany()
                .HasForeignKey(x => x.AsientoReversionId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CentroCosto)
                .WithMany()
                .HasForeignKey(x => x.CentroCostoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MovimientoActivoFijo>(e =>
        {
            e.HasIndex(x => new { x.ActivoFijoId, x.FechaMovimiento })
                .HasDatabaseName("IX_MovimientoActivoFijo_Activo_Fecha");

            e.HasOne(x => x.AsientoContable)
                .WithMany()
                .HasForeignKey(x => x.AsientoContableId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CentroCostoOrigen)
                .WithMany()
                .HasForeignKey(x => x.CentroCostoOrigenId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CentroCostoDestino)
                .WithMany()
                .HasForeignKey(x => x.CentroCostoDestinoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
