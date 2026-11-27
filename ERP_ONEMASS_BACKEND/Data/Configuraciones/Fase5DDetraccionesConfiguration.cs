using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase5DDetraccionesConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ParametrizacionDetraccion>(e =>
        {
            e.ToTable("ParametrizacionDetraccion", t =>
            {
                t.HasCheckConstraint("CK_ParamDetraccion_Pct", "[Porcentaje] > 0 AND [Porcentaje] <= 100");
                t.HasCheckConstraint("CK_ParamDetraccion_Minimo", "[ImporteMinimoSoles] >= 0");
                t.HasCheckConstraint("CK_ParamDetraccion_Vigencia", "[FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]");
                t.HasCheckConstraint("CK_ParamDetraccion_Base", "[BaseCalculo] IN ('IMPORTE_TOTAL', 'BASE_IMPONIBLE')");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.CodigoBienServicioSunat, x.Activo, x.Habilitado, x.FechaInicioVigencia })
                .HasDatabaseName("IX_ParamDetraccion_Codigo_Vigencia");

            e.HasOne(x => x.CuentaDetraccionPorCobrar).WithMany()
                .HasForeignKey(x => x.CuentaDetraccionPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaDetraccionPorPagar).WithMany()
                .HasForeignKey(x => x.CuentaDetraccionPorPagarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancariaDetracciones).WithMany()
                .HasForeignKey(x => x.CuentaBancariaDetraccionesId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OperacionDetraccion>(e =>
        {
            e.ToTable("OperacionDetraccion", t =>
            {
                t.HasCheckConstraint("CK_OpDetraccion_Importes",
                    "[BaseCalculoSoles] > 0 AND [PorcentajeAplicado] > 0 AND [ImporteDetraccion] > 0 AND [ImporteAplicado] >= 0 AND [SaldoPendienteAplicar] >= 0");
                t.HasCheckConstraint("CK_OpDetraccion_TipoCambio", "[TipoCambio] > 0");
                t.HasCheckConstraint("CK_OpDetraccion_Ambito", "[Ambito] IN ('COMPRA', 'VENTA')");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaDocumento).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();

            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_OperacionDetraccion_Codigo");
            e.HasIndex(x => x.ComprobanteProveedorId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [ComprobanteProveedorId] IS NOT NULL AND [Estado] <> 'ANULADA'")
                .HasDatabaseName("UX_OperacionDetraccion_Compra_Activa");
            e.HasIndex(x => x.ComprobanteVentaId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [ComprobanteVentaId] IS NOT NULL AND [Estado] <> 'ANULADA'")
                .HasDatabaseName("UX_OperacionDetraccion_Venta_Activa");
            e.HasIndex(x => x.NumeroConstancia)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [NumeroConstancia] IS NOT NULL AND [Estado] <> 'ANULADA'")
                .HasDatabaseName("UX_OperacionDetraccion_Constancia_Activa");
            e.HasIndex(x => new { x.PeriodoTributario, x.Estado, x.SucursalId })
                .HasDatabaseName("IX_OpDetraccion_Periodo_Estado_Sucursal");

            e.HasOne(x => x.ParametrizacionDetraccion).WithMany()
                .HasForeignKey(x => x.ParametrizacionDetraccionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComprobanteProveedor).WithMany()
                .HasForeignKey(x => x.ComprobanteProveedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComprobanteVenta).WithMany()
                .HasForeignKey(x => x.ComprobanteVentaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPorPagar).WithMany()
                .HasForeignKey(x => x.CuentaPorPagarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Proveedor).WithMany()
                .HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Cliente).WithMany()
                .HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.EntidadBancaria).WithMany()
                .HasForeignKey(x => x.EntidadBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoReversion).WithMany()
                .HasForeignKey(x => x.AsientoReversionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Aplicaciones).WithOne(a => a.OperacionDetraccion)
                .HasForeignKey(a => a.OperacionDetraccionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AplicacionDetraccion>(e =>
        {
            e.ToTable("AplicacionDetraccion", t =>
            {
                t.HasCheckConstraint("CK_AppDetraccion_Importes",
                    "[ImporteAplicadoSoles] > 0 AND [ImporteAplicadoDocumento] > 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.OperacionDetraccionId, x.Estado })
                .HasDatabaseName("IX_AppDetraccion_Op_Estado");

            e.HasOne(x => x.CuentaPorPagar).WithMany()
                .HasForeignKey(x => x.CuentaPorPagarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuotaCuentaPorPagar).WithMany()
                .HasForeignKey(x => x.CuotaCuentaPorPagarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuotaCuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuotaCuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
