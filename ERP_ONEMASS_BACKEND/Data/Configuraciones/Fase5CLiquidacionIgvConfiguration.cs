using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase5CLiquidacionIgvConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ParametrizacionTributariaIgv>(e =>
        {
            e.ToTable("ParametrizacionTributariaIgv", t =>
            {
                t.HasCheckConstraint("CK_ParamIgv_Tasa", "[TasaIgvPorcentaje] >= 0 AND [TasaIgvPorcentaje] <= 100");
                t.HasCheckConstraint("CK_ParamIgv_Vigencia", "[FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.Activo, x.Habilitado, x.FechaInicioVigencia })
                .HasDatabaseName("IX_ParamIgv_Vigencia");

            e.HasOne(x => x.CuentaIgvDebitoFiscal).WithMany()
                .HasForeignKey(x => x.CuentaIgvDebitoFiscalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaIgvCreditoFiscal).WithMany()
                .HasForeignKey(x => x.CuentaIgvCreditoFiscalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaIgvPorPagar).WithMany()
                .HasForeignKey(x => x.CuentaIgvPorPagarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaSaldoFavorIgv).WithMany()
                .HasForeignKey(x => x.CuentaSaldoFavorIgvId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LiquidacionMensualIgv>(e =>
        {
            e.ToTable("LiquidacionMensualIgv", t =>
            {
                t.HasCheckConstraint("CK_LiquidacionIgv_Mes", "[Mes] >= 1 AND [Mes] <= 12");
                t.HasCheckConstraint("CK_LiquidacionIgv_Saldos",
                    "[SaldoFavorPeriodoAnterior] >= 0 AND [CreditoFiscalUtilizado] >= 0 AND [IgvPorPagarResultante] >= 0 AND [SaldoFavorResultante] >= 0");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_LiquidacionMensualIgv_Codigo");
            e.HasIndex(x => new { x.Anio, x.Mes })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [SucursalId] IS NULL AND [Estado] <> 'REVERTIDA'")
                .HasDatabaseName("UX_LiquidacionIgv_Periodo_Global_Activa");
            e.HasIndex(x => new { x.Anio, x.Mes, x.SucursalId })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [SucursalId] IS NOT NULL AND [Estado] <> 'REVERTIDA'")
                .HasDatabaseName("UX_LiquidacionIgv_Periodo_Sucursal_Activa");

            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ParametrizacionTributariaIgv).WithMany()
                .HasForeignKey(x => x.ParametrizacionTributariaIgvId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoReversion).WithMany()
                .HasForeignKey(x => x.AsientoReversionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Documentos).WithOne(d => d.LiquidacionMensualIgv)
                .HasForeignKey(d => d.LiquidacionMensualIgvId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LiquidacionMensualIgvDocumento>(e =>
        {
            e.ToTable("LiquidacionMensualIgvDocumento");
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => new { x.LiquidacionMensualIgvId, x.Incluido })
                .HasDatabaseName("IX_LiquidacionIgvDoc_Liq_Incluido");
        });
    }
}
