using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.CadenaFrio;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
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
        public DbSet<OrdenIngresoDetalle> OrdenIngresoDetalle { get; set; } = null!;
        public DbSet<Recepcion> Recepcion { get; set; } = null!;
        public DbSet<RecepcionDetalle> RecepcionDetalle { get; set; } = null!;
        public DbSet<OrdenIngreso> OrdenIngreso { get; set; } = null!;
        public DbSet<ControlComprobante> ControlComprobante { get; set; } = null!;
        public DbSet<ActividadRecepcion> ActividadRecepcion { get; set; } = null!;
        public DbSet<BitacoraRecepcion> BitacoraRecepcion { get; set; } = null!;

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

        // ENTIDADES TEMPORALES DE COMPRA
        public DbSet<OrdenCompra> OrdenCompra { get; set; } = null!;
        public DbSet<OrdenCompraDetalle> OrdenCompraDetalle { get; set; } = null!;


        // MÓDULO LOGÍSTICA 
        public DbSet<Conductor> Conductor { get; set; } = null!;
        public DbSet<Vehiculo> Vehiculo { get; set; } = null!;
        public DbSet<Ruta> Ruta { get; set; } = null!;
        public DbSet<CamaraFrio> CamaraFrio { get; set; } = null!;

        // GESTIÓN DE TRANSPORTE
        public DbSet<SolicitudTransporte> SolicitudTransporte { get; set; } = null!;
        public DbSet<ProgramacionTransporte> ProgramacionTransporte { get; set; } = null!;
        public DbSet<IncidenciaTransporte> IncidenciaTransporte { get; set; } = null!;

        // GESTIÓN DE CADENA DE FRÍO
        public DbSet<RegistroTemperatura> RegistroTemperatura { get; set; } = null!;
        public DbSet<AlertaTemperatura> AlertaTemperatura { get; set; } = null!;



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigurarMaestros(modelBuilder);
            ConfigurarCuentasPorPagar(modelBuilder);
            ConfigurarRecepciones(modelBuilder);
            ConfigurarInventario(modelBuilder);


            // MÓDULO LOGÍSTICA 

            // OrdenCompras
           


            // Evitar placas duplicadas
            modelBuilder.Entity<Vehiculo>()
                .HasIndex(x => x.Placa)
                .IsUnique();

            // Evitar códigos de rutas duplicados
            modelBuilder.Entity<Ruta>()
                .HasIndex(x => x.CodigoRuta)
                .IsUnique();

            // Evitar códigos de cámaras duplicados
            modelBuilder.Entity<CamaraFrio>()
                .HasIndex(x => x.CodigoCamara)
                .IsUnique();

            // Validar temperaturas de cámaras de frío
            modelBuilder.Entity<CamaraFrio>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_CamaraFrio_Temperaturas",
                    "[TemperaturaMinima] <= [TemperaturaMaxima]"));

            // Evitar conductores con documentos duplicados
            modelBuilder.Entity<Conductor>()
                .HasIndex(x => new { x.TipoDocumento, x.NumeroDocumento })
                .IsUnique();

            // Evitar números de licencia duplicados
            modelBuilder.Entity<Conductor>()
                .HasIndex(x => x.NumeroLicencia)
                .IsUnique();


            // RELACIONES DEL MÓDULO LOGÍSTICA 

            // Programación -> Solicitud
            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.SolicitudTransporte)
                .WithMany()
                .HasForeignKey(x => x.IdSolicitudTransporte)
                .OnDelete(DeleteBehavior.Restrict);

            // Programación -> Vehículo
            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.Vehiculo)
                .WithMany()
                .HasForeignKey(x => x.IdVehiculo)
                .OnDelete(DeleteBehavior.Restrict);

            // Programación -> Conductor
            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.Conductor)
                .WithMany()
                .HasForeignKey(x => x.IdConductor)
                .OnDelete(DeleteBehavior.Restrict);

            // Programación -> Ruta
            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.Ruta)
                .WithMany()
                .HasForeignKey(x => x.IdRuta)
                .OnDelete(DeleteBehavior.Restrict);

            // Incidencia -> Programación
            modelBuilder.Entity<IncidenciaTransporte>()
                .HasOne(x => x.ProgramacionTransporte)
                .WithMany()
                .HasForeignKey(x => x.IdProgramacionTransporte)
                .OnDelete(DeleteBehavior.Restrict);

            // Registro de temperatura -> Cámara de frío
            modelBuilder.Entity<RegistroTemperatura>()
                .HasOne(x => x.CamaraFrio)
                .WithMany()
                .HasForeignKey(x => x.IdCamaraFrio)
                .OnDelete(DeleteBehavior.Restrict);

            // Alerta -> Registro de temperatura
            modelBuilder.Entity<AlertaTemperatura>()
                .HasOne(x => x.RegistroTemperatura)
                .WithMany()
                .HasForeignKey(x => x.IdRegistroTemperatura)
                .OnDelete(DeleteBehavior.Restrict);


            // Evitar códigos de solicitud duplicados
            modelBuilder.Entity<SolicitudTransporte>()
                .HasIndex(x => x.CodigoSolicitud)
                .IsUnique();

            // Validar que el peso estimado sea positivo
            modelBuilder.Entity<SolicitudTransporte>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_SolicitudTransporte_Peso",
                    "[PesoEstimadoKg] IS NULL OR [PesoEstimadoKg] > 0"));

            // La llegada estimada no puede ser anterior a la salida
            modelBuilder.Entity<ProgramacionTransporte>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_ProgramacionTransporte_Fechas",
                    "[FechaLlegadaEstimada] >= [FechaSalidaProgramada]"));


        }

        private static void ConfigurarRecepciones(
     ModelBuilder modelBuilder)
        {
            // Recepcion 1 --- 0..1 OrdenIngreso
            modelBuilder.Entity<OrdenIngreso>(entity =>
            {
                entity.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(o => o.Numero).IsUnique();
                entity.HasIndex(o => new { o.AlmacenId, o.Estado });

                entity.HasOne(o => o.Recepcion)
                    .WithOne(r => r.OrdenIngreso)
                    .HasForeignKey<OrdenIngreso>(o => o.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.Almacen)
                    .WithMany()
                    .HasForeignKey(o => o.AlmacenId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.AutorizadaPor)
                    .WithMany()
                    .HasForeignKey(o => o.AutorizadaPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                    t.HasCheckConstraint("CK_OrdenIngreso_Total", "[TotalAceptado] >= 0"));
            });

            // OrdenIngreso -> OrdenIngresoDetalle
            modelBuilder.Entity<OrdenIngresoDetalle>(entity =>
            {
                entity.HasIndex(x => new { x.OrdenIngresoId, x.NumeroLinea }).IsUnique();

                entity.HasOne(x => x.OrdenIngreso)
                    .WithMany(o => o.Detalles)
                    .HasForeignKey(x => x.OrdenIngresoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.RecepcionDetalle)
                    .WithMany()
                    .HasForeignKey(x => x.RecepcionDetalleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Producto)
                    .WithMany()
                    .HasForeignKey(x => x.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Lote)
                    .WithMany()
                    .HasForeignKey(x => x.LoteId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_OrdenIngresoDetalle_Linea", "[NumeroLinea] > 0");
                    t.HasCheckConstraint("CK_OrdenIngresoDetalle_Cantidad", "[CantidadAceptada] > 0");
                    t.HasCheckConstraint("CK_OrdenIngresoDetalle_Costo", "[CostoUnitario] >= 0");
                });
            });

            // Recepcion (cabecera)
            modelBuilder.Entity<Recepcion>(entity =>
            {
                entity.Property(x => x.EstadoGuia).HasConversion<string>().HasMaxLength(20);
                entity.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(x => x.Numero).IsUnique();
                entity.HasIndex(x => x.OrdenCompraId);
                entity.HasIndex(x => new { x.Estado, x.FechaLlegada });

                // Una guía válida solo puede usarse en una recepción
                entity.HasIndex(x => new { x.ProveedorId, x.SerieGuia, x.NumeroGuia })
                    .IsUnique()
                    .HasFilter("[EstadoGuia] = 'Valida'");

                entity.HasOne(x => x.OrdenCompra)
                    .WithMany()
                    .HasForeignKey(x => x.OrdenCompraId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Proveedor)
                    .WithMany()
                    .HasForeignKey(x => x.ProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Almacen)
                    .WithMany()
                    .HasForeignKey(x => x.AlmacenId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Usuario>()
                    .WithMany()
                    .HasForeignKey(x => x.CerradaPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Recepcion_Bultos",
                        "[Bultos] IS NULL OR [Bultos] > 0");

                    t.HasCheckConstraint(
                        "CK_Recepcion_Descarga",
                        "[InicioDescarga] IS NULL OR [FinDescarga] IS NULL OR " +
                        "[FinDescarga] > [InicioDescarga]");

                    t.HasCheckConstraint(
                        "CK_Recepcion_Temperatura",
                        "[Temperatura] IS NULL OR " +
                        "([Temperatura] >= -40 AND [Temperatura] <= 60)");

                    t.HasCheckConstraint(
                        "CK_Recepcion_Cierre",
                        "[Estado] IN ('EnProceso', 'Anulada') OR [FechaCierre] IS NOT NULL");
                });
            });

            // Recepcion -> RecepcionDetalle
            // OrdenCompraDetalle -> RecepcionDetalle
            modelBuilder.Entity<RecepcionDetalle>(entity =>
            {
                entity.Property(x => x.EstadoConteo).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(x => new { x.RecepcionId, x.NumeroLinea }).IsUnique();
                entity.HasIndex(x => x.OrdenCompraDetalleId);

                entity.HasOne(d => d.Recepcion)
                    .WithMany(r => r.Detalles)
                    .HasForeignKey(d => d.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.OrdenCompraDetalle)
                    .WithMany()
                    .HasForeignKey(d => d.OrdenCompraDetalleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Producto)
                    .WithMany()
                    .HasForeignKey(d => d.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_RecepcionDetalle_Linea", "[NumeroLinea] > 0");

                    t.HasCheckConstraint(
                        "CK_RecepcionDetalle_Cantidades",
                        "[CantidadOC] >= 0 AND [CantidadGuia] >= 0 AND " +
                        "([CantidadContada] IS NULL OR [CantidadContada] >= 0) AND " +
                        "([CantidadAceptada] IS NULL OR [CantidadAceptada] >= 0) AND " +
                        "([CantidadRechazada] IS NULL OR [CantidadRechazada] >= 0) AND " +
                        "[PrecioUnitarioOC] >= 0");
                });
            });

            // Recepcion -> ControlComprobante -> ComprobanteProveedor
            modelBuilder.Entity<ControlComprobante>(entity =>
            {
                entity.Property(x => x.Resultado).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(x => new { x.RecepcionId, x.Secuencia }).IsUnique();
                entity.HasIndex(x => x.ComprobanteProveedorId);

                entity.HasOne(x => x.Recepcion)
                    .WithMany(r => r.ControlesComprobante)
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ComprobanteProveedor)
                    .WithMany()
                    .HasForeignKey(x => x.ComprobanteProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ValidadoPor)
                    .WithMany()
                    .HasForeignKey(x => x.ValidadoPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_ControlComprobante_Secuencia", "[Secuencia] > 0");

                    t.HasCheckConstraint(
                        "CK_ControlComprobante_Importes",
                        "[ImporteFacturado] >= 0 AND [ImporteEsperado] >= 0");

                    t.HasCheckConstraint(
                        "CK_ControlComprobante_Observacion",
                        "[Resultado] IN ('Pendiente', 'Conforme') OR [Observacion] IS NOT NULL");

                    t.HasCheckConstraint(
                        "CK_ControlComprobante_Refacturacion",
                        "[RefacturacionSolicitada] = 0 OR [FechaSolicitudRefacturacion] IS NOT NULL");
                });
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
            // Recepcion -> RecepcionEvidencia
            modelBuilder.Entity<RecepcionEvidencia>(entity =>
            {
                entity.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(x => new { x.RecepcionId, x.CodigoActividad });

                entity.HasOne(x => x.Recepcion)
                    .WithMany(r => r.Evidencias)
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.RecepcionDetalle)
                    .WithMany()
                    .HasForeignKey(x => x.RecepcionDetalleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Discrepancia)
                    .WithMany()
                    .HasForeignKey(x => x.DiscrepanciaId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CapturadaPor)
                    .WithMany()
                    .HasForeignKey(x => x.CapturadaPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                    t.HasCheckConstraint("CK_RecepcionEvidencia_Tamano", "[TamanoBytes] >= 0"));
            });
            // Catálogo de actividades de PO.02 (15 filas fijas)
            modelBuilder.Entity<ActividadRecepcion>(entity =>
            {
                entity.HasKey(x => x.Codigo);
                entity.Property(x => x.Codigo).HasMaxLength(12).IsUnicode(false);
                entity.Property(x => x.Modalidad).HasConversion<string>().HasMaxLength(20);
                entity.HasIndex(x => x.Orden).IsUnique();

                static ActividadRecepcion A(
                    string codigo, string nombre, string subCodigo, string subNombre,
                    ModalidadActividad modalidad, int orden) => new()
                    {
                        Codigo = codigo,
                        Nombre = nombre,
                        SubprocesoCodigo = subCodigo,
                        SubprocesoNombre = subNombre,
                        Modalidad = modalidad,
                        Orden = orden
                    };

                const string s1 = "Recepción y validación documental";
                const string s2 = "Conteo y verificación física";
                const string s3 = "Inspección de calidad y vencimiento";
                const string s4 = "Validación del comprobante de pago";
                const string s5 = "Registro y cierre de recepción";

                entity.HasData(
                    A("PO.02.01.01", "Recibir transporte", "PO.02.01", s1, ModalidadActividad.Manual, 1),
                    A("PO.02.01.02", "Verificar guía", "PO.02.01", s1, ModalidadActividad.Automatica, 2),
                    A("PO.02.01.03", "Cotejar documentos", "PO.02.01", s1, ModalidadActividad.Automatica, 3),
                    A("PO.02.02.01", "Descargar mercadería", "PO.02.02", s2, ModalidadActividad.Manual, 4),
                    A("PO.02.02.02", "Contar unidades", "PO.02.02", s2, ModalidadActividad.Semiautomatica, 5),
                    A("PO.02.02.03", "Contrastar conteo", "PO.02.02", s2, ModalidadActividad.Automatica, 6),
                    A("PO.02.03.01", "Inspeccionar calidad", "PO.02.03", s3, ModalidadActividad.Semiautomatica, 7),
                    A("PO.02.03.02", "Verificar vencimiento", "PO.02.03", s3, ModalidadActividad.Semiautomatica, 8),
                    A("PO.02.03.03", "Clasificar lote", "PO.02.03", s3, ModalidadActividad.Automatica, 9),
                    A("PO.02.04.01", "Recibir comprobante", "PO.02.04", s4, ModalidadActividad.Semiautomatica, 10),
                    A("PO.02.04.02", "Cotejar comprobante", "PO.02.04", s4, ModalidadActividad.Automatica, 11),
                    A("PO.02.04.03", "Verificar facturación", "PO.02.04", s4, ModalidadActividad.Automatica, 12),
                    A("PO.02.05.01", "Registrar discrepancias", "PO.02.05", s5, ModalidadActividad.Semiautomatica, 13),
                    A("PO.02.05.02", "Emitir orden de ingreso", "PO.02.05", s5, ModalidadActividad.Semiautomatica, 14),
                    A("PO.02.05.03", "Notificar recepción", "PO.02.05", s5, ModalidadActividad.Automatica, 15));
            });

            // Recepcion -> BitacoraRecepcion
            modelBuilder.Entity<BitacoraRecepcion>(entity =>
            {
                entity.Property(x => x.ActividadCodigo).HasMaxLength(12).IsUnicode(false);
                entity.Property(x => x.Resultado).HasConversion<string>().HasMaxLength(20);

                entity.HasIndex(x => new { x.RecepcionId, x.FechaRegistro });
                entity.HasIndex(x => x.ActividadCodigo);

                entity.HasOne(x => x.Recepcion)
                    .WithMany(r => r.Bitacora)
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Actividad)
                    .WithMany()
                    .HasForeignKey(x => x.ActividadCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Usuario)
                    .WithMany()
                    .HasForeignKey(x => x.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                    t.HasCheckConstraint(
                        "CK_BitacoraRecepcion_Duracion",
                        "[DuracionSegundos] IS NULL OR [DuracionSegundos] >= 0"));
            });
            // OrdenCompra -> OrdenCompra


            modelBuilder.Entity<OrdenCompra>(entity =>
            {
                entity.HasKey(x => x.Id);
                modelBuilder.Entity<OrdenCompra>()
                    .Property(x => x.Habilitado)
                    .HasDefaultValue(true);
                entity.Property(x => x.Estado)
                    .HasMaxLength(30)
                    .HasDefaultValue("BORRADOR")
                    .IsRequired();

                entity.Property(x => x.TipoCambio)
                    .HasPrecision(18, 6)
                    .HasDefaultValue(1m);
                entity.HasIndex(x => x.Numero)
                    .IsUnique();

                entity.Property(x => x.Numero)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsRequired();

                entity.Property(x => x.TipoCambio)
                    .HasPrecision(18, 6);

                entity.Property(x => x.Subtotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.DescuentoTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImpuestoTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImporteTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.Estado)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Observacion)
                    .HasMaxLength(500);

                entity.Property(x => x.MotivoAnulacion)
                    .HasMaxLength(500);

                entity.HasOne(x => x.Proveedor)
                    .WithMany()
                    .HasForeignKey(x => x.ProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CondicionPago)
                    .WithMany()
                    .HasForeignKey(x => x.CondicionPagoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CentroCosto)
                    .WithMany()
                    .HasForeignKey(x => x.CentroCostoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(x => x.Detalles)
                    .WithOne(x => x.OrdenCompra)
                    .HasForeignKey(x => x.OrdenCompraId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // OrdenCompraDetalle 

            modelBuilder.Entity<OrdenCompraDetalle>(entity =>
            {
                entity.Property(x => x.Estado)
       .HasMaxLength(30)
       .HasDefaultValue("PENDIENTE")
       .IsRequired();

                entity.Property(x => x.PorcentajeImpuesto)
                    .HasPrecision(9, 4)
                    .HasDefaultValue(18m);

                entity.HasKey(x => x.Id);

                entity.HasIndex(x => new
                {
                    x.OrdenCompraId,
                    x.NumeroLinea
                })
                .IsUnique();

                entity.HasIndex(x => new
                {
                    x.OrdenCompraId,
                    x.ProductoId
                });

                entity.Property(x => x.CantidadOrdenada)
                    .HasPrecision(18, 4);

                entity.Property(x => x.CantidadRecibida)
                    .HasPrecision(18, 4);

                entity.Property(x => x.PrecioUnitario)
                    .HasPrecision(18, 6);

                entity.Property(x => x.PorcentajeDescuento)
                    .HasPrecision(9, 4);

                entity.Property(x => x.ImporteDescuento)
                    .HasPrecision(18, 2);

                entity.Property(x => x.Subtotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.PorcentajeImpuesto)
                    .HasPrecision(9, 4);

                entity.Property(x => x.ImporteImpuesto)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImporteTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.Estado)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Observacion)
                    .HasMaxLength(300);

                entity.HasOne(x => x.Producto)
                    .WithMany()
                    .HasForeignKey(x => x.ProductoId)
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