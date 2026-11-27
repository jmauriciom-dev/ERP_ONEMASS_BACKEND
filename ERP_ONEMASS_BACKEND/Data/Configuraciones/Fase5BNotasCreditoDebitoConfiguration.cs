using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase5BNotasCreditoDebitoConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotaCreditoDebito>(e =>
        {
            e.ToTable("NotaCreditoDebito", t =>
            {
                t.HasCheckConstraint("CK_NotaCD_Importes",
                    "[BaseImponible] >= 0 AND [Igv] >= 0 AND [ImporteTotal] > 0 AND [ImporteAplicado] >= 0 AND [SaldoDisponible] >= 0");
                t.HasCheckConstraint("CK_NotaCD_TipoCambio", "[TipoCambio] > 0");
                t.HasCheckConstraint("CK_NotaCD_PorcentajeIgv", "[PorcentajeIgv] >= 0 AND [PorcentajeIgv] <= 100");
                t.HasCheckConstraint("CK_NotaCD_Ambito", "[Ambito] IN ('VENTA', 'COMPRA')");
                t.HasCheckConstraint("CK_NotaCD_TipoNota", "[TipoNota] IN ('NOTA_CREDITO', 'NOTA_DEBITO')");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.TipoComprobanteCodigo).HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();

            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_NotaCreditoDebito_Codigo");
            e.HasIndex(x => new { x.Ambito, x.TipoNota, x.Serie, x.Numero })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Ambito] = 'VENTA' AND [Estado] <> 'ANULADA'")
                .HasDatabaseName("UX_NotaCreditoDebito_Venta_TipoSerieNumero");
            e.HasIndex(x => new { x.Ambito, x.ProveedorId, x.TipoNota, x.Serie, x.Numero })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Ambito] = 'COMPRA' AND [ProveedorId] IS NOT NULL AND [Estado] <> 'ANULADA'")
                .HasDatabaseName("UX_NotaCreditoDebito_Compra_ProvTipoSerieNumero");
            e.HasIndex(x => new { x.SucursalId, x.FechaEmision, x.Estado })
                .HasDatabaseName("IX_NotaCreditoDebito_Sucursal_Fecha_Estado");
            e.HasIndex(x => x.ComprobanteVentaOrigenId)
                .HasDatabaseName("IX_NotaCreditoDebito_ComprobanteVentaOrigen");
            e.HasIndex(x => x.ComprobanteProveedorOrigenId)
                .HasDatabaseName("IX_NotaCreditoDebito_ComprobanteProveedorOrigen");

            e.HasOne(x => x.TipoComprobante).WithMany()
                .HasForeignKey(x => x.TipoComprobanteCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Cliente).WithMany()
                .HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Proveedor).WithMany()
                .HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComprobanteVentaOrigen).WithMany()
                .HasForeignKey(x => x.ComprobanteVentaOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComprobanteProveedorOrigen).WithMany()
                .HasForeignKey(x => x.ComprobanteProveedorOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPorCobrarOrigen).WithMany()
                .HasForeignKey(x => x.CuentaPorCobrarOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPorPagarOrigen).WithMany()
                .HasForeignKey(x => x.CuentaPorPagarOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoReversion).WithMany()
                .HasForeignKey(x => x.AsientoReversionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(d => d.NotaCreditoDebito)
                .HasForeignKey(d => d.NotaCreditoDebitoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Aplicaciones).WithOne(a => a.NotaCreditoDebito)
                .HasForeignKey(a => a.NotaCreditoDebitoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaCreditoDebitoDetalle>(e =>
        {
            e.ToTable("NotaCreditoDebitoDetalle", t =>
            {
                t.HasCheckConstraint("CK_NotaCDDetalle_Cantidades",
                    "[NumeroLinea] > 0 AND [Cantidad] > 0 AND [ValorUnitario] >= 0 AND [BaseImponible] >= 0 AND [Igv] >= 0 AND [ImporteTotal] > 0");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.NotaCreditoDebitoId, x.NumeroLinea })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_NotaCDDetalle_Nota_Linea");

            e.HasOne(x => x.Producto).WithMany()
                .HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaContable).WithMany()
                .HasForeignKey(x => x.CuentaContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AplicacionNotaCreditoDebito>(e =>
        {
            e.ToTable("AplicacionNotaCreditoDebito", t =>
            {
                t.HasCheckConstraint("CK_AplicacionNotaCD_Importes",
                    "[ImporteAplicado] > 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
            });

            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.NotaCreditoDebitoId, x.Estado })
                .HasDatabaseName("IX_AplicacionNotaCD_Nota_Estado");
            e.HasIndex(x => x.CuentaPorCobrarId)
                .HasDatabaseName("IX_AplicacionNotaCD_CxC");
            e.HasIndex(x => x.CuentaPorPagarId)
                .HasDatabaseName("IX_AplicacionNotaCD_CxP");

            e.HasOne(x => x.CuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuotaCuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuotaCuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaPorPagar).WithMany()
                .HasForeignKey(x => x.CuentaPorPagarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuotaCuentaPorPagar).WithMany()
                .HasForeignKey(x => x.CuotaCuentaPorPagarId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
