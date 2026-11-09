using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Seguridad

        public DbSet<Recepcion> Recepcion { get; set; } = null!;
        public DbSet<RecepcionDetalle> RecepcionDetalle { get; set; } = null!;
        public DbSet<OrdenIngreso> OrdenIngreso { get; set; } = null!;
        public DbSet<Usuario> Usuario { get; set; } = null!;
        // Primera etapa: entidades maestras
        public DbSet<Moneda> Moneda { get; set; } = null!;
        public DbSet<TipoCambio> TipoCambio { get; set; } = null!;
        public DbSet<Proveedor> Proveedor { get; set; } = null!;
        public DbSet<CentroCosto> CentroCosto { get; set; } = null!;
        public DbSet<EntidadBancaria> EntidadBancaria { get; set; } = null!;
        public DbSet<CuentaBancaria> CuentaBancaria { get; set; } = null!;
        public DbSet<TipoComprobante> TipoComprobante { get; set; } = null!;
        public DbSet<CondicionPago> CondicionPago { get; set; } = null!;
        public DbSet<MotivoBloqueo> MotivoBloqueo { get; set; } = null!;
        public DbSet<MotivoRechazoPago> MotivoRechazoPago { get; set; } = null!;
        public DbSet<CuentaContable> CuentaContable { get; set; } = null!;
        // Segunda etapa: cuentas por pagar
        public DbSet<ComprobanteProveedor> ComprobanteProveedor { get; set; } = null!;
        public DbSet<ComprobanteProveedorDetalle> ComprobanteProveedorDetalle { get; set; } = null!;
        public DbSet<ValidacionDocumentaria> ValidacionDocumentaria { get; set; } = null!;
        public DbSet<CuentaPorPagar> CuentaPorPagar { get; set; } = null!;
        public DbSet<CuotaCuentaPorPagar> CuotaCuentaPorPagar { get; set; } = null!;
        public DbSet<MovimientoCuentaPorPagar> MovimientoCuentaPorPagar { get; set; } = null!;

        // --- MÓDULO PO.03: INVENTARIO Y PRODUCTOS (Responsable: Deisler) ---
        public DbSet<CategoriaProducto> CategoriaProducto { get; set; }
        public DbSet<UnidadMedida> UnidadMedida { get; set; }
        public DbSet<Producto> Producto { get; set; }
        public DbSet<Almacen> Almacen { get; set; }
        public DbSet<ZonaAlmacen> ZonaAlmacen { get; set; }
        public DbSet<UbicacionAnaquel> UbicacionAnaquel { get; set; }
        public DbSet<Lote> Lote { get; set; }
        public DbSet<StockUbicacion> StockUbicacion { get; set; }
        public DbSet<MovimientoInventario> MovimientoInventario { get; set; }
        public DbSet<Kardex> Kardex { get; set; }


        // MÓDULO PO.02: RECEPCIÓN DE COMPRAS
        public DbSet<RecepcionEvidencia> RecepcionEvidencia { get; set; } = null!;
        public DbSet<InspeccionLote> InspeccionLote { get; set; } = null!;
        public DbSet<Discrepancia> Discrepancia { get; set; } = null!;
        public DbSet<Comprobante> Comprobante { get; set; } = null!;

        // ENTIDADES TEMPORALES DE COMPRA
        public DbSet<OrdenCompra> OrdenCompra { get; set; } = null!;
        public DbSet<OrdenCompraDetalle> OrdenCompraDetalle { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigurarMaestros(modelBuilder);
            ConfigurarCuentasPorPagar(modelBuilder);
            ConfigurarRecepciones(modelBuilder);
            ConfigurarInventario(modelBuilder);
        }

        private static void ConfigurarRecepciones(
     ModelBuilder modelBuilder)
        {
            // Recepcion 1 --- 0..1 OrdenIngreso
            modelBuilder.Entity<OrdenIngreso>(entity =>
            {
                entity.HasOne(o => o.Recepcion)
                    .WithOne(r => r.OrdenIngreso)
                    .HasForeignKey<OrdenIngreso>(o => o.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(o => o.Numero)
                    .IsUnique();
            });

            // Recepcion -> Detalles
            // OrdenCompraDetalle -> RecepcionDetalle
            modelBuilder.Entity<RecepcionDetalle>(entity =>
            {
                entity.HasOne(d => d.Recepcion)
                    .WithMany(r => r.Detalles)
                    .HasForeignKey(d => d.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.OrdenCompraDetalle)
                    .WithMany()
                    .HasForeignKey(d => d.OrdenCompraDetalleId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Recepcion -> Comprobante
            modelBuilder.Entity<Comprobante>(entity =>
            {
                entity.Property(x => x.Importe)
                    .HasPrecision(18, 2);

                entity.HasOne(x => x.Recepcion)
                    .WithMany()
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // RecepcionDetalle -> InspeccionLote (1 a muchos)
            modelBuilder.Entity<InspeccionLote>(entity =>
            {
                entity.Property(x => x.Resultado)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                entity.HasIndex(x => new { x.RecepcionDetalleId, x.CodigoLote })
                    .IsUnique();

                entity.HasIndex(x => x.FechaVencimiento);

                entity.HasOne(x => x.RecepcionDetalle)
                    .WithMany(d => d.Inspecciones)
                    .HasForeignKey(x => x.RecepcionDetalleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Lote)
                    .WithMany()
                    .HasForeignKey(x => x.LoteId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.InspeccionadoPor)
                    .WithMany()
                    .HasForeignKey(x => x.InspeccionadoPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_InspeccionLote_Cantidades",
                        "[CantidadLote] > 0 AND [CantidadDanada] >= 0 AND " +
                        "[CantidadDanada] <= [CantidadLote]");

                    t.HasCheckConstraint(
                        "CK_InspeccionLote_Fechas",
                        "[FechaFabricacion] IS NULL OR " +
                        "[FechaVencimiento] >= [FechaFabricacion]");

                    t.HasCheckConstraint(
                        "CK_InspeccionLote_VidaUtil",
                        "[VidaUtilPct] IS NULL OR " +
                        "([VidaUtilPct] >= 0 AND [VidaUtilPct] <= 100)");
                });
            });

            // Recepcion -> Discrepancia
            modelBuilder.Entity<Discrepancia>(entity =>
            {
                entity.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);
                entity.Property(x => x.Origen).HasConversion<string>().HasMaxLength(20);
                entity.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
                entity.Property(x => x.Accion).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(x => new { x.RecepcionId, x.Estado });

                entity.HasOne(x => x.Recepcion)
                    .WithMany(r => r.Discrepancias)
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.RecepcionDetalle)
                    .WithMany()
                    .HasForeignKey(x => x.RecepcionDetalleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.InspeccionLote)
                    .WithMany()
                    .HasForeignKey(x => x.InspeccionLoteId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Producto)
                    .WithMany()
                    .HasForeignKey(x => x.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ResueltaPor)
                    .WithMany()
                    .HasForeignKey(x => x.ResueltaPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Discrepancia_Cantidad", "[Cantidad] >= 0");

                    t.HasCheckConstraint(
                        "CK_Discrepancia_Resolucion",
                        "[Estado] NOT IN ('Resuelta', 'Cerrada') OR [FechaResolucion] IS NOT NULL");
                });
            });

            // OrdenCompra -> OrdenCompraDetalle
            modelBuilder.Entity<OrdenCompraDetalle>(entity =>
            {
                entity.HasOne(x => x.OrdenCompra)
                    .WithMany()
                    .HasForeignKey(x => x.OrdenCompraId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Recepcion -> Evidencias
            modelBuilder.Entity<RecepcionEvidencia>(entity =>
            {
                entity.HasOne(x => x.Recepcion)
                    .WithMany()
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private void ConfigurarInventario(ModelBuilder modelBuilder)
        {
            // --- PO.03: Evitar ciclos de cascada en StockUbicacion ---
            modelBuilder.Entity<StockUbicacion>()
                .HasOne(s => s.Almacen).WithMany().HasForeignKey(s => s.AlmacenId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<StockUbicacion>()
                .HasOne(s => s.UbicacionAnaquel).WithMany().HasForeignKey(s => s.UbicacionAnaquelId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<StockUbicacion>()
                .HasOne(s => s.Producto).WithMany().HasForeignKey(s => s.ProductoId).OnDelete(DeleteBehavior.NoAction);

            // --- PO.03: Evitar ciclos de cascada en MovimientoInventario ---
            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Almacen).WithMany().HasForeignKey(m => m.AlmacenId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(m => m.Producto).WithMany().HasForeignKey(m => m.ProductoId).OnDelete(DeleteBehavior.NoAction);

            // --- PO.03: Evitar ciclos de cascada en Kardex ---
            modelBuilder.Entity<Kardex>()
                .HasOne(k => k.MovimientoInventario).WithMany().HasForeignKey(k => k.MovimientoInventarioId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Kardex>()
                .HasOne(k => k.Almacen).WithMany().HasForeignKey(k => k.AlmacenId).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<Kardex>()
                .HasOne(k => k.Producto).WithMany().HasForeignKey(k => k.ProductoId).OnDelete(DeleteBehavior.NoAction);
        }

        private static void ConfigurarMaestros(
            ModelBuilder modelBuilder)
        {
            // Moneda

            modelBuilder.Entity<Moneda>(entity =>
            {
                entity.HasKey(x => x.MonedaCodigo);

                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();
            });

            // Tipo de cambio

            modelBuilder.Entity<TipoCambio>(entity =>
            {
                entity.Property(x => x.MonedaOrigenCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.Property(x => x.MonedaDestinoCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.HasIndex(x => new
                {
                    x.Fecha,
                    x.MonedaOrigenCodigo,
                    x.MonedaDestinoCodigo
                })
                .IsUnique();

                entity.HasOne(x => x.MonedaOrigen)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaOrigenCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.MonedaDestino)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaDestinoCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_TipoCambio_TasaCompra",
                        "[TasaCompra] > 0");

                    t.HasCheckConstraint(
                        "CK_TipoCambio_TasaVenta",
                        "[TasaVenta] > 0");

                    t.HasCheckConstraint(
                        "CK_TipoCambio_Monedas",
                        "[MonedaOrigenCodigo] <> " +
                        "[MonedaDestinoCodigo]");
                });
            });

            // Proveedor

            modelBuilder.Entity<Proveedor>(entity =>
            {
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.HasIndex(x => x.Ruc)
                    .IsUnique();

                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Centro de costo

            modelBuilder.Entity<CentroCosto>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.HasOne(x => x.CentroCostoPadre)
                    .WithMany(x => x.CentrosHijos)
                    .HasForeignKey(x => x.CentroCostoPadreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Entidad bancaria

            modelBuilder.Entity<EntidadBancaria>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.HasIndex(x => x.Ruc)
                    .IsUnique()
                    .HasFilter("[Ruc] IS NOT NULL");
            });

            // Cuenta bancaria

            modelBuilder.Entity<CuentaBancaria>(entity =>
            {
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.HasOne(x => x.EntidadBancaria)
                    .WithMany(x => x.CuentasBancarias)
                    .HasForeignKey(x => x.EntidadBancariaId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(x => new
                {
                    x.EntidadBancariaId,
                    x.NumeroCuenta
                })
                .IsUnique();

                entity.HasIndex(
                        x => x.CodigoCuentaInterbancario)
                    .IsUnique()
                    .HasFilter(
                        "[CodigoCuentaInterbancario] IS NOT NULL");

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_CuentaBancaria_LimiteOperacion",
                        "[LimiteOperacion] >= 0");
                });
            });

            // Tipo de comprobante

            modelBuilder.Entity<TipoComprobante>(entity =>
            {
                entity.HasKey(
                    x => x.TipoComprobanteCodigo);

                entity.Property(
                        x => x.TipoComprobanteCodigo)
                    .HasMaxLength(10)
                    .IsUnicode(false);
            });

            // Condición de pago

            modelBuilder.Entity<CondicionPago>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_CondicionPago_DiasCredito",
                        "[DiasCredito] >= 0");

                    t.HasCheckConstraint(
                        "CK_CondicionPago_CantidadCuotas",
                        "[CantidadCuotas] IS NULL OR " +
                        "[CantidadCuotas] > 0");
                });
            });

            // Motivos

            modelBuilder.Entity<MotivoBloqueo>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();
            });

            modelBuilder.Entity<MotivoRechazoPago>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();
            });

            // Cuenta contable

            modelBuilder.Entity<CuentaContable>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();
            });
        }

        private static void ConfigurarCuentasPorPagar(
            ModelBuilder modelBuilder)
        {
            // Comprobante del proveedor

            modelBuilder.Entity<ComprobanteProveedor>(
                entity =>
                {
                    entity.Property(x => x.MonedaCodigo)
                        .HasMaxLength(3)
                        .IsUnicode(false)
                        .IsFixedLength();

                    entity.Property(
                            x => x.TipoComprobanteCodigo)
                        .HasMaxLength(10)
                        .IsUnicode(false);

                    entity.HasIndex(x => new
                    {
                        x.ProveedorId,
                        x.TipoComprobanteCodigo,
                        x.Serie,
                        x.Numero
                    })
                    .IsUnique();

                    entity.HasOne(x => x.Proveedor)
                        .WithMany(x => x.Comprobantes)
                        .HasForeignKey(x => x.ProveedorId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.Moneda)
                        .WithMany()
                        .HasForeignKey(x => x.MonedaCodigo)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.TipoComprobante)
                        .WithMany()
                        .HasForeignKey(
                            x => x.TipoComprobanteCodigo)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.ToTable(t =>
                    {
                        t.HasCheckConstraint(
                            "CK_Comprobante_Subtotal",
                            "[Subtotal] >= 0");

                        t.HasCheckConstraint(
                            "CK_Comprobante_Impuesto",
                            "[Impuesto] >= 0");

                        t.HasCheckConstraint(
                            "CK_Comprobante_ImporteTotal",
                            "[ImporteTotal] > 0");

                        t.HasCheckConstraint(
                            "CK_Comprobante_Fechas",
                            "[FechaRecepcion] >= " +
                            "[FechaEmision]");
                    });
                });

            // Detalle del comprobante

            modelBuilder.Entity<ComprobanteProveedorDetalle>(
                entity =>
                {
                    entity.HasOne(
                            x => x.ComprobanteProveedor)
                        .WithMany(x => x.Detalles)
                        .HasForeignKey(
                            x => x.ComprobanteProveedorId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.ToTable(t =>
                    {
                        t.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Cantidad",
                            "[Cantidad] > 0");

                        t.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Precio",
                            "[PrecioUnitario] >= 0");

                        t.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Importe",
                            "[ImporteTotal] >= 0");
                    });
                });

            // Validación documentaria

            modelBuilder.Entity<ValidacionDocumentaria>(
                entity =>
                {
                    entity.HasOne(
                            x => x.ComprobanteProveedor)
                        .WithMany()
                        .HasForeignKey(
                            x => x.ComprobanteProveedorId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasIndex(
                        x => x.ComprobanteProveedorId);
                });

            // Cuenta por pagar

            modelBuilder.Entity<CuentaPorPagar>(entity =>
            {
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.Property(x => x.Estado)
                    .HasConversion<short>();

                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                /*
                 * Una factura genera una cuenta principal.
                 * Las fechas adicionales se manejan mediante cuotas.
                 */
                entity.HasIndex(
                        x => x.ComprobanteProveedorId)
                    .IsUnique();

                entity.HasIndex(x => new
                {
                    x.Estado,
                    x.FechaVencimiento
                });

                entity.HasOne(x => x.Proveedor)
                    .WithMany(x => x.CuentasPorPagar)
                    .HasForeignKey(x => x.ProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(
                        x => x.ComprobanteProveedor)
                    .WithMany()
                    .HasForeignKey(
                        x => x.ComprobanteProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                /*
                 * Esta relación solo debe quedar si la entidad
                 * CuentaPorPagar tiene la navegación:
                 *
                 * public Usuario? BloqueadaPorUsuario { get; set; }
                 */
                entity.HasOne(
                        x => x.BloqueadaPorUsuario)
                    .WithMany()
                    .HasForeignKey(
                        x => x.BloqueadaPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_CuentaPorPagar_Importe",
                        "[ImporteOriginal] > 0");

                    t.HasCheckConstraint(
                        "CK_CuentaPorPagar_ImporteBase",
                        "[ImporteMonedaBase] > 0");

                    t.HasCheckConstraint(
                        "CK_CuentaPorPagar_Saldo",
                        "[SaldoPendiente] >= 0 AND " +
                        "[SaldoPendiente] <= " +
                        "[ImporteOriginal]");

                    t.HasCheckConstraint(
                        "CK_CuentaPorPagar_TipoCambio",
                        "[TipoCambio] > 0");

                    t.HasCheckConstraint(
                        "CK_CuentaPorPagar_Fechas",
                        "[FechaVencimiento] >= " +
                        "[FechaRegistro]");
                });
            });

            // Cuotas

            modelBuilder.Entity<CuotaCuentaPorPagar>(
                entity =>
                {
                    entity.HasIndex(x => new
                    {
                        x.CuentaPorPagarId,
                        x.NumeroCuota
                    })
                    .IsUnique();

                    entity.HasOne(x => x.CuentaPorPagar)
                        .WithMany(x => x.Cuotas)
                        .HasForeignKey(
                            x => x.CuentaPorPagarId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.ToTable(t =>
                    {
                        t.HasCheckConstraint(
                            "CK_Cuota_Importe",
                            "[ImporteCuota] > 0");

                        t.HasCheckConstraint(
                            "CK_Cuota_Saldo",
                            "[SaldoCuota] >= 0 AND " +
                            "[SaldoCuota] <= " +
                            "[ImporteCuota]");

                        t.HasCheckConstraint(
                            "CK_Cuota_Numero",
                            "[NumeroCuota] > 0");
                    });
                });

            // Movimientos de la cuenta por pagar

            modelBuilder.Entity<MovimientoCuentaPorPagar>(
                entity =>
                {
                    entity.Property(x => x.TipoMovimiento)
                        .HasConversion<short>();

                    entity.HasIndex(x => new
                    {
                        x.CuentaPorPagarId,
                        x.FechaMovimiento
                    });

                    entity.HasOne(x => x.CuentaPorPagar)
                        .WithMany(x => x.Movimientos)
                        .HasForeignKey(
                            x => x.CuentaPorPagarId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.ToTable(t =>
                    {
                        t.HasCheckConstraint(
                            "CK_MovimientoCxp_Importe",
                            "[Importe] > 0");

                        t.HasCheckConstraint(
                            "CK_MovimientoCxp_Saldos",
                            "[SaldoAnterior] >= 0 AND " +
                            "[SaldoPosterior] >= 0");
                    });
                });
        }
    }
}