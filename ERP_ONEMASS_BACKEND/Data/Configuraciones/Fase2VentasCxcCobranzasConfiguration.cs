using ERP_ONEMASS_BACKEND.Models.Entidades.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase2VentasCxcCobranzasConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        // =====================================================
        // CLIENTE
        // =====================================================
        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("Cliente", t =>
            {
                t.HasCheckConstraint("CK_Cliente_LimiteCredito", "[LimiteCredito] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.TipoDocumento, x.NumeroDocumento })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_Cliente_Documento_Activo");
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CondicionPago).WithMany()
                .HasForeignKey(x => x.CondicionPagoId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // VENTA Y DETALLE
        // =====================================================
        modelBuilder.Entity<Venta>(e =>
        {
            e.ToTable("Venta", t =>
            {
                t.HasCheckConstraint("CK_Venta_Importes",
                    "[Subtotal] >= 0 AND [Descuento] >= 0 AND [Impuesto] >= 0 AND [ImporteTotal] > 0");
                t.HasCheckConstraint("CK_Venta_TipoCambio", "[TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_Venta_Codigo");
            e.HasIndex(x => new { x.SucursalId, x.FechaVenta }).HasDatabaseName("IX_Venta_Sucursal_Fecha");
            e.HasOne(x => x.Cliente).WithMany()
                .HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Almacen).WithMany()
                .HasForeignKey(x => x.AlmacenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CondicionPago).WithMany()
                .HasForeignKey(x => x.CondicionPagoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoCostoVenta).WithMany()
                .HasForeignKey(x => x.AsientoCostoVentaId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(d => d.Venta)
                .HasForeignKey(d => d.VentaId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Comprobantes).WithOne(c => c.Venta)
                .HasForeignKey(c => c.VentaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VentaDetalle>(e =>
        {
            e.ToTable("VentaDetalle", t =>
            {
                t.HasCheckConstraint("CK_VentaDetalle_Cantidades",
                    "[Cantidad] > 0 AND [PrecioUnitario] >= 0 AND [Descuento] >= 0 AND [Subtotal] >= 0 AND [Impuesto] >= 0 AND [ImporteTotal] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.VentaId, x.NumeroLinea })
                .IsUnique()
                .HasDatabaseName("UX_VentaDetalle_Venta_Linea");
            e.HasOne(x => x.Producto).WithMany()
                .HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Almacen).WithMany()
                .HasForeignKey(x => x.AlmacenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MovimientoInventario).WithMany()
                .HasForeignKey(x => x.MovimientoInventarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kardex).WithMany()
                .HasForeignKey(x => x.KardexId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.KardexValorizado).WithMany()
                .HasForeignKey(x => x.KardexValorizadoId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // COMPROBANTE DE VENTA
        // =====================================================
        modelBuilder.Entity<ComprobanteVenta>(e =>
        {
            e.ToTable("ComprobanteVenta", t =>
            {
                t.HasCheckConstraint("CK_ComprobanteVenta_Importes",
                    "[Subtotal] >= 0 AND [Descuento] >= 0 AND [Impuesto] >= 0 AND [ImporteTotal] > 0");
                t.HasCheckConstraint("CK_ComprobanteVenta_TipoCambio", "[TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.TipoComprobanteCodigo).HasMaxLength(10).IsUnicode(false).IsRequired();
            e.HasIndex(x => new { x.TipoComprobanteCodigo, x.Serie, x.Numero })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_ComprobanteVenta_SerieNumero");
            e.HasIndex(x => x.VentaId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] = 1")
                .HasDatabaseName("UX_ComprobanteVenta_Venta_Emitido");
            e.HasIndex(x => new { x.SucursalId, x.FechaEmision }).HasDatabaseName("IX_ComprobanteVenta_Sucursal_Fecha");
            e.HasOne(x => x.Cliente).WithMany()
                .HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CondicionPago).WithMany()
                .HasForeignKey(x => x.CondicionPagoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TipoComprobante).WithMany()
                .HasForeignKey(x => x.TipoComprobanteCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComprobanteReferencia).WithMany()
                .HasForeignKey(x => x.ComprobanteReferenciaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoReconocimiento).WithMany()
                .HasForeignKey(x => x.AsientoReconocimientoId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // CUENTAS POR COBRAR, CUOTAS Y MOVIMIENTOS
        // =====================================================
        modelBuilder.Entity<CuentaPorCobrar>(e =>
        {
            e.ToTable("CuentaPorCobrar", t =>
            {
                t.HasCheckConstraint("CK_CuentaPorCobrar_Importes",
                    "[ImporteOriginal] > 0 AND [ImporteMonedaBase] > 0 AND [SaldoPendiente] >= 0 AND [SaldoPendiente] <= [ImporteOriginal]");
                t.HasCheckConstraint("CK_CuentaPorCobrar_Fechas",
                    "[FechaVencimiento] >= [FechaRegistro]");
                t.HasCheckConstraint("CK_CuentaPorCobrar_TipoCambio",
                    "[TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_CuentaPorCobrar_Codigo");
            e.HasIndex(x => x.ComprobanteVentaId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 5")
                .HasDatabaseName("UX_CuentaPorCobrar_ComprobanteVenta_Activa");
            e.HasIndex(x => new { x.SucursalId, x.Estado }).HasDatabaseName("IX_CuentaPorCobrar_Sucursal_Estado");
            e.HasIndex(x => new { x.ClienteId, x.Estado }).HasDatabaseName("IX_CuentaPorCobrar_Cliente_Estado");
            e.HasOne(x => x.Cliente).WithMany()
                .HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ComprobanteVenta).WithMany()
                .HasForeignKey(x => x.ComprobanteVentaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoReconocimiento).WithMany()
                .HasForeignKey(x => x.AsientoReconocimientoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Cuotas).WithOne(q => q.CuentaPorCobrar)
                .HasForeignKey(q => q.CuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Movimientos).WithOne(m => m.CuentaPorCobrar)
                .HasForeignKey(m => m.CuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CuotaCuentaPorCobrar>(e =>
        {
            e.ToTable("CuotaCuentaPorCobrar", t =>
            {
                t.HasCheckConstraint("CK_CuotaCuentaPorCobrar_Importes",
                    "[NumeroCuota] >= 1 AND [ImporteCuota] > 0 AND [SaldoCuota] >= 0 AND [SaldoCuota] <= [ImporteCuota]");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.CuentaPorCobrarId, x.NumeroCuota })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_CuotaCuentaPorCobrar_CxC_Numero");
        });

        modelBuilder.Entity<MovimientoCuentaPorCobrar>(e =>
        {
            e.ToTable("MovimientoCuentaPorCobrar", t =>
            {
                t.HasCheckConstraint("CK_MovimientoCuentaPorCobrar_Importes",
                    "[Importe] >= 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.CuentaPorCobrarId, x.FechaCreacion })
                .HasDatabaseName("IX_MovimientoCuentaPorCobrar_CxC_Fecha");
            e.HasOne(x => x.CuotaCuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuotaCuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // COBRANZAS Y APLICACIONES
        // =====================================================
        modelBuilder.Entity<CobranzaCliente>(e =>
        {
            e.ToTable("CobranzaCliente", t =>
            {
                t.HasCheckConstraint("CK_CobranzaCliente_Importes",
                    "[ImporteRecibido] > 0 AND [ImporteAplicado] >= 0 AND [ImporteAplicado] <= [ImporteRecibido]");
                t.HasCheckConstraint("CK_CobranzaCliente_TipoCambio", "[TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_CobranzaCliente_Codigo");
            e.HasIndex(x => new { x.CuentaBancariaId, x.Referencia })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [CuentaBancariaId] IS NOT NULL AND [Estado] <> 4 AND [Estado] <> 5")
                .HasDatabaseName("UX_CobranzaCliente_Cuenta_Referencia");
            e.HasIndex(x => new { x.SucursalId, x.Estado }).HasDatabaseName("IX_CobranzaCliente_Sucursal_Estado");
            e.HasOne(x => x.Cliente).WithMany()
                .HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SucursalContable).WithMany()
                .HasForeignKey(x => x.SucursalContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Aplicaciones).WithOne(a => a.CobranzaCliente)
                .HasForeignKey(a => a.CobranzaClienteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AplicacionCobranza>(e =>
        {
            e.ToTable("AplicacionCobranza", t =>
            {
                t.HasCheckConstraint("CK_AplicacionCobranza_Importes",
                    "[ImporteAplicado] > 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0 AND [SaldoPosterior] <= [SaldoAnterior]");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.CobranzaClienteId, x.CuentaPorCobrarId, x.CuotaCuentaPorCobrarId })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_AplicacionCobranza_Cobranza_CxC_Cuota");
            e.HasOne(x => x.CuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuotaCuentaPorCobrar).WithMany()
                .HasForeignKey(x => x.CuotaCuentaPorCobrarId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
