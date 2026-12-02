using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.CadenaFrio;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using ERP_ONEMASS_BACKEND.Data.Configuraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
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

        // =====================================================
        // SEGURIDAD
        // =====================================================

        public DbSet<Usuario> Usuario { get; set; } = null!;
        public DbSet<Rol> Rol { get; set; } = null!;
        public DbSet<UsuarioRol> UsuarioRol { get; set; } = null!;
        public DbSet<SesionUsuario> SesionUsuario { get; set; } = null!;
        public DbSet<UsuarioSucursal> UsuarioSucursal { get; set; } = null!;

        // =====================================================
        // MAESTROS FINANCIEROS
        // =====================================================

        public DbSet<Moneda> Moneda { get; set; } = null!;
        public DbSet<TipoCambio> TipoCambio { get; set; } = null!;
        public DbSet<Proveedor> Proveedor { get; set; } = null!;
        public DbSet<PrecioProveedorProducto> PrecioProveedorProducto { get; set; } = null!;
        public DbSet<CentroCosto> CentroCosto { get; set; } = null!;
        public DbSet<Sucursal> Sucursal { get; set; } = null!;
        public DbSet<EntidadBancaria> EntidadBancaria { get; set; } = null!;
        public DbSet<CuentaBancaria> CuentaBancaria { get; set; } = null!;
        public DbSet<TipoComprobante> TipoComprobante { get; set; } = null!;
        public DbSet<CondicionPago> CondicionPago { get; set; } = null!;
        public DbSet<MotivoBloqueo> MotivoBloqueo { get; set; } = null!;
        public DbSet<MotivoRechazoPago> MotivoRechazoPago { get; set; } = null!;
        public DbSet<CuentaContable> CuentaContable { get; set; } = null!;
        public DbSet<Cliente> Cliente { get; set; } = null!;

        // =====================================================
        // VENTAS, CUENTAS POR COBRAR Y COBRANZAS (FASE 2)
        // =====================================================

        public DbSet<Venta> Venta { get; set; } = null!;
        public DbSet<VentaDetalle> VentaDetalle { get; set; } = null!;
        public DbSet<ComprobanteVenta> ComprobanteVenta { get; set; } = null!;
        public DbSet<CuentaPorCobrar> CuentaPorCobrar { get; set; } = null!;
        public DbSet<CuotaCuentaPorCobrar> CuotaCuentaPorCobrar { get; set; } = null!;
        public DbSet<MovimientoCuentaPorCobrar> MovimientoCuentaPorCobrar { get; set; } = null!;
        public DbSet<CobranzaCliente> CobranzaCliente { get; set; } = null!;
        public DbSet<AplicacionCobranza> AplicacionCobranza { get; set; } = null!;

        // =====================================================
        // TESORERÍA, CAJA, FONDO FIJO, INGRESOS Y EGRESOS (FASE 3)
        // =====================================================

        public DbSet<CategoriaIngreso> CategoriaIngreso { get; set; } = null!;
        public DbSet<IngresoTesoreria> IngresoTesoreria { get; set; } = null!;
        public DbSet<IngresoTesoreriaDetalle> IngresoTesoreriaDetalle { get; set; } = null!;
        public DbSet<CategoriaEgreso> CategoriaEgreso { get; set; } = null!;
        public DbSet<SolicitudEgreso> SolicitudEgreso { get; set; } = null!;
        public DbSet<SolicitudEgresoDetalle> SolicitudEgresoDetalle { get; set; } = null!;
        public DbSet<AprobacionEgreso> AprobacionEgreso { get; set; } = null!;
        public DbSet<EgresoTesoreria> EgresoTesoreria { get; set; } = null!;
        public DbSet<Caja> Caja { get; set; } = null!;
        public DbSet<CajaSesion> CajaSesion { get; set; } = null!;
        public DbSet<MovimientoCaja> MovimientoCaja { get; set; } = null!;
        public DbSet<ArqueoCaja> ArqueoCaja { get; set; } = null!;
        public DbSet<ArqueoCajaDetalle> ArqueoCajaDetalle { get; set; } = null!;
        public DbSet<FondoFijo> FondoFijo { get; set; } = null!;
        public DbSet<EntregaFondoFijo> EntregaFondoFijo { get; set; } = null!;
        public DbSet<RendicionFondoFijo> RendicionFondoFijo { get; set; } = null!;
        public DbSet<RendicionFondoFijoDetalle> RendicionFondoFijoDetalle { get; set; } = null!;
        public DbSet<ReposicionFondoFijo> ReposicionFondoFijo { get; set; } = null!;
        public DbSet<MovimientoBancario> MovimientoBancario { get; set; } = null!;
        public DbSet<TransferenciaBancaria> TransferenciaBancaria { get; set; } = null!;
        public DbSet<ComisionBancaria> ComisionBancaria { get; set; } = null!;
        public DbSet<ConciliacionBancaria> ConciliacionBancaria { get; set; } = null!;
        public DbSet<ExtractoBancarioLinea> ExtractoBancarioLinea { get; set; } = null!;

        // =====================================================
        // CONTABILIDAD
        // =====================================================

        public DbSet<AsientoContable> AsientoContable { get; set; } = null!;
        public DbSet<AsientoContableDetalle> AsientoContableDetalle { get; set; } = null!;
        public DbSet<ParametrizacionContable> ParametrizacionContable { get; set; } = null!;
        public DbSet<ParametrizacionContableDetalle> ParametrizacionContableDetalle { get; set; } = null!;
        public DbSet<PeriodoContable> PeriodoContable { get; set; } = null!;
        public DbSet<PeriodoContableHistorial> PeriodoContableHistorial { get; set; } = null!;
        public DbSet<NotaCreditoDebito> NotaCreditoDebito { get; set; } = null!;
        public DbSet<NotaCreditoDebitoDetalle> NotaCreditoDebitoDetalle { get; set; } = null!;
        public DbSet<AplicacionNotaCreditoDebito> AplicacionNotaCreditoDebito { get; set; } = null!;
        public DbSet<ParametrizacionTributariaIgv> ParametrizacionTributariaIgv { get; set; } = null!;
        public DbSet<LiquidacionMensualIgv> LiquidacionMensualIgv { get; set; } = null!;
        public DbSet<LiquidacionMensualIgvDocumento> LiquidacionMensualIgvDocumento { get; set; } = null!;
        public DbSet<ParametrizacionDetraccion> ParametrizacionDetraccion { get; set; } = null!;
        public DbSet<OperacionDetraccion> OperacionDetraccion { get; set; } = null!;
        public DbSet<AplicacionDetraccion> AplicacionDetraccion { get; set; } = null!;
        public DbSet<ConfiguracionLibroElectronico> ConfiguracionLibroElectronico { get; set; } = null!;
        public DbSet<GeneracionLibroElectronico> GeneracionLibroElectronico { get; set; } = null!;
        public DbSet<GeneracionLibroElectronicoObservacion> GeneracionLibroElectronicoObservacion { get; set; } = null!;

        // =====================================================
        // COMPRAS
        // =====================================================

        public DbSet<OrdenCompra> OrdenCompra { get; set; } = null!;
        public DbSet<OrdenCompraDetalle> OrdenCompraDetalle { get; set; } = null!;

        // Compras (PO.01)
        public DbSet<SolicitudPedido> SolicitudPedido { get; set; } = null!;
        public DbSet<SolicitudPedidoDetalle> SolicitudPedidoDetalle { get; set; } = null!;
        public DbSet<SolicitudCotizacion> SolicitudCotizacion { get; set; } = null!;
        public DbSet<CatalogoServicio> CatalogoServicio { get; set; } = null!;
        public DbSet<SolicitudCotizacionItem> SolicitudCotizacionItem { get; set; } = null!;
        public DbSet<SolicitudCotizacionSolicitud> SolicitudCotizacionSolicitud { get; set; } = null!;
        public DbSet<SolicitudCotizacionProveedor> SolicitudCotizacionProveedor { get; set; } = null!;
        public DbSet<Cotizacion> Cotizacion { get; set; } = null!;
        public DbSet<CotizacionDetalle> CotizacionDetalle { get; set; } = null!;

        // Distribución (PO.01 - Etapa 5)
        public DbSet<PedidoReposicion> PedidoReposicion { get; set; } = null!;
        public DbSet<PedidoReposicionDetalle> PedidoReposicionDetalle { get; set; } = null!;
        public DbSet<HojaPicking> HojaPicking { get; set; } = null!;
        public DbSet<HojaPickingDetalle> HojaPickingDetalle { get; set; } = null!;
        public DbSet<EmpaquePedido> EmpaquePedido { get; set; } = null!;
        public DbSet<GuiaRemision> GuiaRemision { get; set; } = null!;
        public DbSet<GuiaRemisionDetalle> GuiaRemisionDetalle { get; set; } = null!;
        public DbSet<RecepcionTienda> RecepcionTienda { get; set; } = null!;
        public DbSet<RecepcionTiendaDetalle> RecepcionTiendaDetalle { get; set; } = null!;
        // =====================================================
        // CUENTAS POR PAGAR
        // =====================================================

        public DbSet<ComprobanteProveedor> ComprobanteProveedor { get; set; } = null!;
        public DbSet<ComprobanteProveedorDetalle> ComprobanteProveedorDetalle { get; set; } = null!;
        public DbSet<ValidacionDocumentaria> ValidacionDocumentaria { get; set; } = null!;
        public DbSet<CuentaPorPagar> CuentaPorPagar { get; set; } = null!;
        public DbSet<CuotaCuentaPorPagar> CuotaCuentaPorPagar { get; set; } = null!;
        public DbSet<MovimientoCuentaPorPagar> MovimientoCuentaPorPagar { get; set; } = null!;
        public DbSet<DocumentoProveedorRecibido> DocumentoProveedorRecibido { get; set; } = null!;
        public DbSet<SimulacionIngresoFacturaProveedor> SimulacionIngresoFacturaProveedor { get; set; } = null!;
        public DbSet<ProgramacionPago> ProgramacionPago { get; set; } = null!;
        public DbSet<ProgramacionPagoDetalle> ProgramacionPagoDetalle { get; set; } = null!;
        public DbSet<AutorizacionPago> AutorizacionPago { get; set; } = null!;
        public DbSet<OrdenPago> OrdenPago { get; set; } = null!;
        public DbSet<PagoProveedor> PagoProveedor { get; set; } = null!;
        public DbSet<AplicacionPago> AplicacionPago { get; set; } = null!;
        public DbSet<RespuestaBancaria> RespuestaBancaria { get; set; } = null!;

        // =====================================================
        // RECEPCIONES
        // =====================================================

        public DbSet<Recepcion> Recepcion { get; set; } = null!;
        public DbSet<RecepcionDetalle> RecepcionDetalle { get; set; } = null!;
        public DbSet<OrdenIngreso> OrdenIngreso { get; set; } = null!;
        public DbSet<OrdenIngresoDetalle> OrdenIngresoDetalle { get; set; } = null!;
        public DbSet<ControlComprobante> ControlComprobante { get; set; } = null!;
        public DbSet<ActividadRecepcion> ActividadRecepcion { get; set; } = null!;
        public DbSet<BitacoraRecepcion> BitacoraRecepcion { get; set; } = null!;
        public DbSet<RecepcionEvidencia> RecepcionEvidencia { get; set; } = null!;
        public DbSet<InspeccionLote> InspeccionLote { get; set; } = null!;
        public DbSet<Discrepancia> Discrepancia { get; set; } = null!;


        // =====================================================
        // INVENTARIO Y PRODUCTOS
        // =====================================================

        public DbSet<CategoriaProducto> CategoriaProducto { get; set; } = null!;
        public DbSet<UnidadMedida> UnidadMedida { get; set; } = null!;
        public DbSet<Producto> Producto { get; set; } = null!;
        public DbSet<Almacen> Almacen { get; set; } = null!;
        public DbSet<ZonaAlmacen> ZonaAlmacen { get; set; } = null!;
        public DbSet<UbicacionAnaquel> UbicacionAnaquel { get; set; } = null!;
        public DbSet<Lote> Lote { get; set; } = null!;
        public DbSet<StockUbicacion> StockUbicacion { get; set; } = null!;
        public DbSet<MovimientoInventario> MovimientoInventario { get; set; } = null!;
        public DbSet<Kardex> Kardex { get; set; } = null!;

        // =====================================================
        // COSTOS Y VALORIZACIÓN
        // =====================================================

        public DbSet<CostoAdquisicion> CostoAdquisicion { get; set; } = null!;
        public DbSet<CostoAdquisicionDetalle> CostoAdquisicionDetalle { get; set; } = null!;
        public DbSet<KardexValorizado> KardexValorizado { get; set; } = null!;

        // =====================================================
        // ACTIVOS FIJOS
        // =====================================================

        public DbSet<ClaseActivo> ClaseActivo { get; set; } = null!;
        public DbSet<ActivoFijo> ActivoFijo { get; set; } = null!;
        public DbSet<DepreciacionActivo> DepreciacionActivo { get; set; } = null!;
        public DbSet<MovimientoActivoFijo> MovimientoActivoFijo { get; set; } = null!;
        public DbSet<ParametrizacionContableActivoFijo> ParametrizacionContableActivoFijo { get; set; } = null!;

        // =====================================================
        // LOGÍSTICA Y TRANSPORTE
        // =====================================================

        public DbSet<Conductor> Conductor { get; set; } = null!;
        public DbSet<Vehiculo> Vehiculo { get; set; } = null!;
        public DbSet<Ruta> Ruta { get; set; } = null!;
        public DbSet<CamaraFrio> CamaraFrio { get; set; } = null!;
        public DbSet<SolicitudTransporte> SolicitudTransporte { get; set; } = null!;
        public DbSet<ProgramacionTransporte> ProgramacionTransporte { get; set; } = null!;
        public DbSet<EvidenciaEntregaTransporte> EvidenciaEntregaTransporte { get; set; } = null!;
        public DbSet<FleteTransporte> FleteTransporte { get; set; } = null!;
        public DbSet<IncidenciaTransporte> IncidenciaTransporte { get; set; } = null!;
        public DbSet<RegistroTemperatura> RegistroTemperatura { get; set; } = null!;
        public DbSet<AlertaTemperatura> AlertaTemperatura { get; set; } = null!;

        // =====================================================
        // PLANEAMIENTO Y DEMANDA LOGÍSTICA (PE.01)
        // =====================================================

        public DbSet<CicloPlaneamiento> CicloPlaneamiento { get; set; } = null!;
        public DbSet<ObservacionCiclo> ObservacionCiclo { get; set; } = null!;
        public DbSet<DatasetLogistico> DatasetLogistico { get; set; } = null!;
        public DbSet<DimFecha> DimFecha { get; set; } = null!;
        public DbSet<FactVentaDiaria> FactVentaDiaria { get; set; } = null!;
        public DbSet<FactStockDiario> FactStockDiario { get; set; } = null!;
        public DbSet<FeatureDemanda> FeatureDemanda { get; set; } = null!;
        public DbSet<ModeloDemanda> ModeloDemanda { get; set; } = null!;
        public DbSet<ValidacionModelo> ValidacionModelo { get; set; } = null!;
        public DbSet<PronosticoDemanda> PronosticoDemanda { get; set; } = null!;
        public DbSet<ClasificacionAbc> ClasificacionAbc { get; set; } = null!;
        public DbSet<PoliticaStock> PoliticaStock { get; set; } = null!;
        public DbSet<PoliticaStockDetalle> PoliticaStockDetalle { get; set; } = null!;
        public DbSet<NecesidadReposicion> NecesidadReposicion { get; set; } = null!;
        public DbSet<PlanReabastecimiento> PlanReabastecimiento { get; set; } = null!;
        public DbSet<OrdenReposicion> OrdenReposicion { get; set; } = null!;
        public DbSet<OrdenReposicionDetalle> OrdenReposicionDetalle { get; set; } = null!;

        // =====================================================
        // CONFIGURACIÓN GENERAL
        // =====================================================

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Producto>()
                .Property(p => p.TipoCatalogo)
                .HasMaxLength(10)
                .HasDefaultValue(TipoSolicitudPedido.Material);

            modelBuilder.Entity<Usuario>(e =>
            {
                e.Property(x => x.DebeCambiarPassword)
                    .HasDefaultValue(false)
                    .IsRequired();
                e.Property(x => x.PasswordActualizadaEn)
                    .HasColumnType("datetime2");
            });

            modelBuilder.Entity<Rol>(e =>
            {
                e.HasKey(x => x.RolId);
                e.HasIndex(x => x.Codigo).IsUnique();
                e.HasData(RolesErp.Todos.Select(r => new Rol
                {
                    RolId = r.Id, Codigo = r.Codigo, Nombre = r.Nombre, Activo = true
                }));
            });
            modelBuilder.Entity<UsuarioRol>(e =>
            {
                e.HasKey(x => new { x.UsuarioId, x.RolId });
                e.HasIndex(x => x.RolId).IsUnique().HasFilter("[RolId] = 25");
                e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<SesionUsuario>(e =>
            {
                e.HasKey(x => x.SesionUsuarioId);
                e.HasIndex(x => x.TokenHash).IsUnique();
                e.HasIndex(x => new { x.UsuarioId, x.ExpiraUtc });
                e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<UsuarioSucursal>(e =>
            {
                e.ToTable("UsuarioSucursal", t =>
                {
                    t.HasCheckConstraint(
                        "CK_UsuarioSucursal_Permisos",
                        "[PuedeOperar] = 0 OR [PuedeConsultar] = 1");
                    t.HasCheckConstraint(
                        "CK_UsuarioSucursal_Principal",
                        "[EsPrincipal] = 0 OR [PuedeConsultar] = 1");
                    t.HasCheckConstraint(
                        "CK_UsuarioSucursal_Vigencia",
                        "[FechaFin] IS NULL OR [FechaFin] >= [FechaInicio]");
                });

                e.HasKey(x => x.Id);

                e.Property(x => x.UsuarioId).IsRequired();
                e.Property(x => x.SucursalId).IsRequired();
                e.Property(x => x.EsPrincipal).HasDefaultValue(false).IsRequired();
                e.Property(x => x.PuedeConsultar).HasDefaultValue(true).IsRequired();
                e.Property(x => x.PuedeOperar).HasDefaultValue(false).IsRequired();
                e.Property(x => x.FechaInicio).IsRequired();
                e.Property(x => x.FechaCreacion).IsRequired();
                e.Property(x => x.Habilitado).IsRequired();
                e.Property(x => x.RowVersion).IsRowVersion().IsRequired();

                e.HasIndex(x => new { x.UsuarioId, x.SucursalId })
                    .IsUnique()
                    .HasDatabaseName("IX_UsuarioSucursal_UsuarioId_SucursalId");

                e.HasIndex(x => x.UsuarioId)
                    .IsUnique()
                    .HasFilter("[EsPrincipal] = 1 AND [Habilitado] = 1")
                    .HasDatabaseName("IX_UsuarioSucursal_UsuarioId_PrincipalUnica");

                e.HasIndex(x => new { x.SucursalId, x.Habilitado })
                    .HasDatabaseName("IX_UsuarioSucursal_SucursalId_Habilitado");

                e.HasOne(x => x.Usuario)
                    .WithMany()
                    .HasForeignKey(x => x.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Sucursal)
                    .WithMany()
                    .HasForeignKey(x => x.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            ConfigurarMaestros(modelBuilder);
            ConfigurarCompras(modelBuilder);
            ConfigurarRecepciones(modelBuilder);
            ConfigurarCuentasPorPagar(modelBuilder);
            ConfigurarPagos(modelBuilder);
            ConfigurarContabilidad(modelBuilder);
            ConfigurarInventario(modelBuilder);
            ConfigurarCostos(modelBuilder);
            ConfigurarActivosFijos(modelBuilder);
            ConfigurarLogistica(modelBuilder);
            ConfigurarDistribucion(modelBuilder);
            PlaneamientoConfiguracion.Configurar(modelBuilder);
        }

        // =====================================================
        // MAESTROS
        // =====================================================

        private static void ConfigurarMaestros(
            ModelBuilder modelBuilder)
        {
            ConfigurarMoneda(modelBuilder);
            ConfigurarTipoCambio(modelBuilder);
            ConfigurarProveedor(modelBuilder);
            ConfigurarPrecioProveedorProducto(modelBuilder);
            ConfigurarCentroCosto(modelBuilder);
            ConfigurarSucursal(modelBuilder);
            ConfigurarAlmacen(modelBuilder);
            ConfigurarEntidadBancaria(modelBuilder);
            ConfigurarCuentaBancaria(modelBuilder);
            ConfigurarTipoComprobante(modelBuilder);
            ConfigurarCondicionPago(modelBuilder);
            ConfigurarMotivos(modelBuilder);
            ConfigurarCuentaContable(modelBuilder);
        }

        private static void ConfigurarMoneda(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Moneda>(entity =>
            {
                entity.HasKey(x => x.MonedaCodigo);

                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.Property(x => x.Habilitada)
                    .HasColumnName("Habilitada");
            });
        }

        private static void ConfigurarTipoCambio(
            ModelBuilder modelBuilder)
        {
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

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_TipoCambio_TasaCompra",
                        "[TasaCompra] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_TipoCambio_TasaVenta",
                        "[TasaVenta] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_TipoCambio_Monedas",
                        "[MonedaOrigenCodigo] <> " +
                        "[MonedaDestinoCodigo]"
                    );
                });
            });
        }

        private static void ConfigurarProveedor(
            ModelBuilder modelBuilder)
        {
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
        }

        private static void ConfigurarPrecioProveedorProducto(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PrecioProveedorProducto>(e =>
            {
                e.ToTable("PrecioProveedorProducto", t =>
                {
                    t.HasCheckConstraint("CK_PrecioProveedorProducto_Precio", "[PrecioUnitario] > 0");
                    t.HasCheckConstraint("CK_PrecioProveedorProducto_Plazo", "[PlazoEntregaDias] BETWEEN 1 AND 365");
                    t.HasCheckConstraint("CK_PrecioProveedorProducto_Fuente", "[Fuente] IN ('REFERENCIAL_DEMO','INFORMADO_PROVEEDOR')");
                });
                e.HasIndex(x => new { x.ProveedorId, x.ProductoId }).IsUnique();
                e.Property(x => x.PrecioUnitario).HasPrecision(18, 2);
                e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength();
                e.Property(x => x.Fuente).HasMaxLength(30);
                e.HasOne(x => x.Proveedor).WithMany().HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Moneda).WithMany().HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarCentroCosto(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CentroCosto>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.HasOne(x => x.CentroCostoPadre)
                    .WithMany(x => x.CentrosHijos)
                    .HasForeignKey(x => x.CentroCostoPadreId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarSucursal(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Sucursal>(entity =>
            {
                entity.ToTable("Sucursal");
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Codigo)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.HasIndex(x => x.Codigo)
                    .IsUnique()
                    .HasDatabaseName("IX_Sucursal_Codigo");

                entity.Property(x => x.Nombre)
                    .HasMaxLength(120)
                    .IsRequired();

                entity.Property(x => x.TipoSucursal)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.CodigoEstablecimientoSunat)
                    .HasMaxLength(10);

                entity.Property(x => x.Direccion)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Ubigeo)
                    .HasMaxLength(10)
                    .IsRequired();

                entity.Property(x => x.Telefono)
                    .HasMaxLength(30);

                entity.Property(x => x.Activo)
                    .HasDefaultValue(true);

                entity.Property(x => x.FechaCreacion)
                    .IsRequired();

                entity.Property(x => x.Habilitado)
                    .IsRequired();

                entity.Property(x => x.RowVersion)
                    .IsRowVersion()
                    .IsRequired();

                entity.HasOne(x => x.CentroCosto)
                    .WithMany()
                    .HasForeignKey(x => x.CentroCostoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(x => x.Almacenes)
                    .WithOne(x => x.Sucursal)
                    .HasForeignKey(x => x.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarAlmacen(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Almacen>(entity =>
            {
                entity.HasIndex(x => new { x.SucursalId, x.TipoAlmacen })
                    .HasDatabaseName("IX_Almacen_SucursalId_TipoAlmacen");
            });
        }

        private static void ConfigurarEntidadBancaria(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<EntidadBancaria>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.HasIndex(x => x.Nombre)
                    .IsUnique();

                entity.HasIndex(x => x.CodigoSbs)
                    .IsUnique()
                    .HasFilter("[CodigoSbs] IS NOT NULL");

                entity.HasIndex(x => x.Ruc)
                    .IsUnique()
                    .HasFilter("[Ruc] IS NOT NULL");
            });
        }

        private static void ConfigurarCuentaBancaria(
            ModelBuilder modelBuilder)
        {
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

                entity.HasIndex(x => x.CuentaContableId);

                entity.HasOne(x => x.CuentaContable)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaContableId)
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
                        "[CodigoCuentaInterbancario] IS NOT NULL"
                    );

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_CuentaBancaria_LimiteOperacion",
                        "[LimiteOperacion] >= 0"
                    );
                });
            });
        }

        private static void ConfigurarTipoComprobante(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TipoComprobante>(entity =>
            {
                entity.HasKey(
                    x => x.TipoComprobanteCodigo
                );

                entity.Property(
                        x => x.TipoComprobanteCodigo)
                    .HasMaxLength(10)
                    .IsUnicode(false);
            });
        }

        private static void ConfigurarCondicionPago(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CondicionPago>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_CondicionPago_DiasCredito",
                        "[DiasCredito] >= 0"
                    );

                    table.HasCheckConstraint(
                        "CK_CondicionPago_CantidadCuotas",
                        "[CantidadCuotas] IS NULL OR " +
                        "[CantidadCuotas] > 0"
                    );
                });
            });
        }

        private static void ConfigurarMotivos(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<MotivoBloqueo>()
                .HasIndex(x => x.Codigo)
                .IsUnique();

            modelBuilder.Entity<MotivoRechazoPago>()
                .HasIndex(x => x.Codigo)
                .IsUnique();
        }

        private static void ConfigurarCuentaContable(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CuentaContable>(entity =>
            {
                entity.HasIndex(x => x.Codigo)
                    .IsUnique();

                entity.HasIndex(x => new { x.VersionPlanContable, x.Codigo });

                entity.Property(x => x.VersionPlanContable)
                    .HasMaxLength(30)
                    .HasDefaultValue("PCGE_2019")
                    .IsRequired();

                entity.Property(x => x.TipoCuenta)
                    .HasMaxLength(30);

                entity.Property(x => x.Nivel)
                    .HasDefaultValue((byte)1);

                entity.Property(x => x.MonedaPermitida)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.Property(x => x.Estado)
                    .HasMaxLength(20)
                    .HasDefaultValue("ACTIVA")
                    .IsRequired();

                entity.HasOne(x => x.CuentaPadre)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaPadreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_CuentaContable_Nivel",
                        "[Nivel] >= 1 AND [Nivel] <= 6");
                    table.HasCheckConstraint(
                        "CK_CuentaContable_Vigencia",
                        "[VigenciaHasta] IS NULL OR [VigenciaDesde] IS NULL OR [VigenciaHasta] >= [VigenciaDesde]");
                });
            });
        }

        // =====================================================
        // COMPRAS
        // =====================================================

        private static void ConfigurarCompras(
            ModelBuilder modelBuilder)
        {
            ConfigurarOrdenCompra(modelBuilder);
            ConfigurarOrdenCompraDetalle(modelBuilder);

            // Agregamos la llamada a las nuevas tablas de PO.01
            ConfigurarSolicitudesCotizaciones(modelBuilder);
        }

        // Renombramos el método que te pasaron y le agregamos "static"
        private static void ConfigurarSolicitudesCotizaciones(ModelBuilder modelBuilder)
        {
            // Solicitud de pedido
            modelBuilder.Entity<SolicitudPedido>(e =>
            {
                e.HasOne(x => x.Sucursal).WithMany()
                    .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.SucursalId, x.Estado });
                e.HasOne(x => x.CentroCosto).WithMany()
                    .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(x => x.Detalles).WithOne(d => d.SolicitudPedido)
                    .HasForeignKey(d => d.SolicitudPedidoId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SolicitudPedidoDetalle>(e =>
            {
                e.HasOne(d => d.Producto).WithMany()
                    .HasForeignKey(d => d.ProductoId).OnDelete(DeleteBehavior.Restrict);
            });

            // Solicitud de cotización (consolidación)
            modelBuilder.Entity<SolicitudCotizacion>(e =>
            {
                e.HasOne(x => x.OrdenCompra).WithMany()
                    .HasForeignKey(x => x.OrdenCompraId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(x => x.Items).WithOne(i => i.SolicitudCotizacion)
                    .HasForeignKey(i => i.SolicitudCotizacionId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(x => x.Solicitudes).WithOne(s => s.SolicitudCotizacion)
                    .HasForeignKey(s => s.SolicitudCotizacionId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(x => x.Proveedores).WithOne(p => p.SolicitudCotizacion)
                    .HasForeignKey(p => p.SolicitudCotizacionId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(x => x.Cotizaciones).WithOne(c => c.SolicitudCotizacion)
                    .HasForeignKey(c => c.SolicitudCotizacionId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SolicitudCotizacionItem>(e =>
            {
                e.HasOne(i => i.Producto).WithMany()
                    .HasForeignKey(i => i.ProductoId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SolicitudCotizacionSolicitud>(e =>
            {
                e.HasOne(s => s.SolicitudPedido).WithMany()
                    .HasForeignKey(s => s.SolicitudPedidoId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SolicitudCotizacionProveedor>(e =>
            {
                e.HasOne(p => p.Proveedor).WithMany()
                    .HasForeignKey(p => p.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            });

            // Cotizaciones
            modelBuilder.Entity<Cotizacion>(e =>
            {
                e.HasOne(c => c.Proveedor).WithMany()
                    .HasForeignKey(c => c.ProveedorId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(c => c.Moneda).WithMany()
                    .HasForeignKey(c => c.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(c => c.Detalles).WithOne(d => d.Cotizacion)
                    .HasForeignKey(d => d.CotizacionId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CotizacionDetalle>(e =>
            {
                e.HasOne(d => d.SolicitudCotizacionItem).WithMany()
                    .HasForeignKey(d => d.SolicitudCotizacionItemId).OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarOrdenCompra(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrdenCompra>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Numero)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.TipoCompra).HasMaxLength(10).HasDefaultValue("MATERIAL").IsRequired();
                entity.HasOne<SolicitudCotizacion>().WithMany()
                    .HasForeignKey(x => x.SolicitudCotizacionId).OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(x => x.Numero)
                    .IsUnique();

                entity.Property(x => x.Habilitado)
                    .HasDefaultValue(true);

                entity.Property(x => x.Estado)
                    .HasMaxLength(30)
                    .HasDefaultValue("BORRADOR")
                    .IsRequired();

                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.TipoCambio)
                    .HasPrecision(18, 6)
                    .HasDefaultValue(1m);

                entity.Property(x => x.Subtotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.DescuentoTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImpuestoTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImporteTotal)
                    .HasPrecision(18, 2);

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
        }

        private static void ConfigurarOrdenCompraDetalle(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrdenCompraDetalle>(entity =>
            {
                entity.HasOne<SolicitudCotizacionItem>().WithMany()
                    .HasForeignKey(x => x.SolicitudCotizacionItemId).OnDelete(DeleteBehavior.Restrict);
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Estado)
                    .HasMaxLength(30)
                    .HasDefaultValue("PENDIENTE")
                    .IsRequired();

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
                    .HasPrecision(9, 4)
                    .HasDefaultValue(18m);

                entity.Property(x => x.ImporteImpuesto)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImporteTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.Observacion)
                    .HasMaxLength(300);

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

                entity.HasOne(x => x.Producto)
                    .WithMany()
                    .HasForeignKey(x => x.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurarPagos(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProgramacionPago>(entity =>
            {
                entity.HasKey(x => x.ProgramacionPagoId);
                entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength()
                    .IsRequired();
                entity.Property(x => x.ImporteTotal).HasPrecision(18, 2);
                entity.Property(x => x.Estado).HasConversion<short>();

                entity.HasIndex(x => x.Codigo).IsUnique();
                entity.HasIndex(x => new { x.Estado, x.FechaPropuestaPago });

                entity.HasOne<Moneda>()
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_ProgramacionPago_ImporteTotal",
                    "[ImporteTotal] > 0"
                ));
            });

            modelBuilder.Entity<ProgramacionPagoDetalle>(entity =>
            {
                entity.HasKey(x => x.ProgramacionPagoDetalleId);
                entity.Property(x => x.ImporteProgramado).HasPrecision(18, 2);
                entity.Property(x => x.DescuentoProntoPago).HasPrecision(18, 2);

                entity.HasIndex(x => x.ProgramacionPagoId);
                entity.HasIndex(x => x.CuentaPorPagarId);
                entity.HasIndex(x => x.CuotaCuentaPorPagarId);

                entity.HasOne(x => x.ProgramacionPago)
                    .WithMany(x => x.Detalles)
                    .HasForeignKey(x => x.ProgramacionPagoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CuentaPorPagar)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaPorPagarId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CuotaCuentaPorPagar)
                    .WithMany()
                    .HasForeignKey(x => x.CuotaCuentaPorPagarId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_ProgramacionPagoDetalle_Importe",
                        "[ImporteProgramado] > 0"
                    );
                    table.HasCheckConstraint(
                        "CK_ProgramacionPagoDetalle_Descuento",
                        "[DescuentoProntoPago] >= 0"
                    );
                });
            });

            modelBuilder.Entity<AutorizacionPago>(entity =>
            {
                entity.HasKey(x => x.AutorizacionPagoId);
                entity.Property(x => x.Decision).HasConversion<short>();
                entity.Property(x => x.Comentario).HasMaxLength(500);
                entity.HasIndex(x => new { x.ProgramacionPagoId, x.NivelAutorizacion });

                entity.HasOne(x => x.ProgramacionPago)
                    .WithMany()
                    .HasForeignKey(x => x.ProgramacionPagoId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.UsuarioAutorizador)
                    .WithMany()
                    .HasForeignKey(x => x.UsuarioAutorizadorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<OrdenPago>(entity =>
            {
                entity.HasKey(x => x.OrdenPagoId);
                entity.Property(x => x.CodigoOrden).HasMaxLength(40).IsRequired();
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength()
                    .IsRequired();
                entity.Property(x => x.Importe).HasPrecision(18, 2);
                entity.Property(x => x.ReferenciaEnvio).HasMaxLength(100);
                entity.Property(x => x.Estado).HasConversion<short>();

                entity.HasIndex(x => x.CodigoOrden).IsUnique();
                entity.HasIndex(x => x.ReferenciaEnvio)
                    .IsUnique()
                    .HasFilter("[ReferenciaEnvio] IS NOT NULL");
                entity.HasIndex(x => x.ProgramacionPagoId);
                entity.HasIndex(x => x.CuentaBancariaOrigenId);

                entity.HasOne(x => x.ProgramacionPago)
                    .WithMany()
                    .HasForeignKey(x => x.ProgramacionPagoId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.CuentaBancariaOrigen)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaBancariaOrigenId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.UsuarioEjecutor)
                    .WithMany()
                    .HasForeignKey(x => x.UsuarioEjecutorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_OrdenPago_Importe",
                    "[Importe] > 0"
                ));
            });

            modelBuilder.Entity<PagoProveedor>(entity =>
            {
                entity.HasKey(x => x.PagoProveedorId);
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength()
                    .IsRequired();
                entity.Property(x => x.ImporteConfirmado).HasPrecision(18, 2);
                entity.Property(x => x.ReferenciaBancaria).HasMaxLength(100).IsRequired();

                entity.HasIndex(x => x.OrdenPagoId);
                entity.HasIndex(x => x.ProveedorId);
                entity.HasIndex(x => x.AsientoContableId)
                    .IsUnique()
                    .HasFilter("[AsientoContableId] IS NOT NULL");

                entity.HasOne(x => x.OrdenPago)
                    .WithMany()
                    .HasForeignKey(x => x.OrdenPagoId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.Proveedor)
                    .WithMany()
                    .HasForeignKey(x => x.ProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.AsientoContable)
                    .WithMany()
                    .HasForeignKey(x => x.AsientoContableId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_PagoProveedor_ImporteConfirmado",
                    "[ImporteConfirmado] > 0"
                ));
            });

            modelBuilder.Entity<AplicacionPago>(entity =>
            {
                entity.HasKey(x => x.AplicacionPagoId);
                entity.Property(x => x.ImporteAplicado).HasPrecision(18, 2);
                entity.Property(x => x.SaldoAnterior).HasPrecision(18, 2);
                entity.Property(x => x.SaldoPosterior).HasPrecision(18, 2);
                entity.Property(x => x.TipoAplicacion).HasConversion<short>();

                entity.HasIndex(x => x.PagoProveedorId);
                entity.HasIndex(x => x.CuentaPorPagarId);

                entity.HasOne(x => x.PagoProveedor)
                    .WithMany(x => x.Aplicaciones)
                    .HasForeignKey(x => x.PagoProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.CuentaPorPagar)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaPorPagarId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_AplicacionPago_Importe",
                        "[ImporteAplicado] > 0"
                    );
                    table.HasCheckConstraint(
                        "CK_AplicacionPago_Saldos",
                        "[SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0"
                    );
                });
            });

            modelBuilder.Entity<RespuestaBancaria>(entity =>
            {
                entity.HasKey(x => x.RespuestaBancariaId);
                entity.Property(x => x.ReferenciaBancaria).HasMaxLength(100).IsRequired();
                entity.Property(x => x.FechaRespuesta).IsRequired();
                entity.Property(x => x.Resultado).HasConversion<short>();
                entity.Property(x => x.CodigoRespuesta).HasMaxLength(30);
                entity.Property(x => x.MensajeRespuesta).HasMaxLength(500);
                entity.Property(x => x.ImporteConfirmado).HasPrecision(18, 2);
                entity.HasIndex(x => new { x.OrdenPagoId, x.FechaRespuesta });

                entity.HasOne(x => x.OrdenPago)
                    .WithMany(x => x.Respuestas)
                    .HasForeignKey(x => x.OrdenPagoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_RespuestaBancaria_Importe",
                    "[ImporteConfirmado] >= 0"
                ));
            });
        }

        // =====================================================
        // CONTABILIDAD
        // =====================================================

        private static void ConfigurarContabilidad(ModelBuilder modelBuilder)
        {
            // NOTA: No se agrega TipoCambio a AsientoContable en esta fase porque
            // el caso actual opera en PEN con TC 1.000000; pagos futuros en USD
            // requerirán decisión posterior sobre tipo de cambio / moneda base.
            modelBuilder.Entity<AsientoContable>(entity =>
            {
                entity.HasKey(x => x.AsientoContableId);
                entity.Property(x => x.NumeroAsiento).HasMaxLength(30).IsRequired();
                entity.Property(x => x.TipoOperacionCodigo).HasMaxLength(40).IsRequired();
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength()
                    .IsRequired();
                entity.Property(x => x.TipoCambio)
                    .HasPrecision(18, 6)
                    .HasDefaultValue(1m);
                entity.Property(x => x.TipoDocumentoOrigen).HasMaxLength(40);
                entity.Property(x => x.TerceroTipo).HasMaxLength(20);
                entity.Property(x => x.Glosa).HasMaxLength(500).IsRequired();
                entity.Property(x => x.TotalDebe).HasPrecision(18, 2);
                entity.Property(x => x.TotalHaber).HasPrecision(18, 2);
                entity.Property(x => x.Estado).HasConversion<short>();

                entity.HasIndex(x => x.NumeroAsiento).IsUnique();
                entity.HasIndex(x => new { x.FechaContable, x.Estado });
                entity.HasIndex(x => new { x.SucursalId, x.FechaContable, x.Estado });
                entity.HasIndex(x => new { x.TipoOperacionCodigo, x.TipoDocumentoOrigen, x.DocumentoOrigenId, x.Habilitado })
                    .IsUnique()
                    .HasDatabaseName("UX_AsientoContable_Operacion_DocumentoOrigen")
                    .HasFilter("[TipoDocumentoOrigen] IS NOT NULL AND [DocumentoOrigenId] IS NOT NULL AND [Habilitado] = 1");

                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.PeriodoContable)
                    .WithMany()
                    .HasForeignKey(x => x.PeriodoContableId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Sucursal)
                    .WithMany()
                    .HasForeignKey(x => x.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.AsientoReversado)
                    .WithMany()
                    .HasForeignKey(x => x.AsientoReversadoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_AsientoContable_Cuadratura",
                        "[TotalDebe] = [TotalHaber]"
                    );
                    table.HasCheckConstraint(
                        "CK_AsientoContable_TotalDebe",
                        "[TotalDebe] > 0"
                    );
                    table.HasCheckConstraint(
                        "CK_AsientoContable_TipoCambio",
                        "[TipoCambio] > 0"
                    );
                });
            });

            modelBuilder.Entity<AsientoContableDetalle>(entity =>
            {
                entity.HasKey(x => x.AsientoContableDetalleId);
                entity.Property(x => x.Debe).HasPrecision(18, 2);
                entity.Property(x => x.Haber).HasPrecision(18, 2);
                entity.Property(x => x.Referencia).HasMaxLength(200);
                entity.Property(x => x.TerceroTipo).HasMaxLength(20);
                entity.Property(x => x.Concepto).HasMaxLength(30);

                entity.HasIndex(x => x.AsientoContableId);
                entity.HasIndex(x => new { x.CuentaContableId, x.AsientoContableId });

                entity.HasOne(x => x.AsientoContable)
                    .WithMany(x => x.Detalles)
                    .HasForeignKey(x => x.AsientoContableId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CuentaContable)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaContableId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CentroCosto)
                    .WithMany()
                    .HasForeignKey(x => x.CentroCostoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Sucursal)
                    .WithMany()
                    .HasForeignKey(x => x.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_AsientoContableDetalle_Debe",
                        "[Debe] >= 0"
                    );
                    table.HasCheckConstraint(
                        "CK_AsientoContableDetalle_Haber",
                        "[Haber] >= 0"
                    );
                    table.HasCheckConstraint(
                        "CK_AsientoContableDetalle_DebeHaberExclusivo",
                        "([Debe] > 0 AND [Haber] = 0) OR ([Haber] > 0 AND [Debe] = 0)"
                    );
                });
            });

            modelBuilder.Entity<ParametrizacionContable>(entity =>
            {
                entity.HasKey(x => x.ParametrizacionContableId);
                entity.Property(x => x.TipoOperacionCodigo).HasMaxLength(40).IsRequired();
                entity.Property(x => x.TipoMovimientoCodigo).HasMaxLength(40);
                entity.Property(x => x.TipoDocumento).HasMaxLength(30);
                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength();

                entity.HasIndex(x => new
                {
                    x.TipoOperacionCodigo,
                    x.MonedaCodigo,
                    x.Habilitado,
                    x.FechaInicio,
                    x.FechaFin
                });

                entity.HasOne(x => x.CuentaDebe)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaDebeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CuentaHaber)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaHaberId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<CentroCosto>()
                    .WithMany()
                    .HasForeignKey(x => x.CentroCostoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Sucursal)
                    .WithMany()
                    .HasForeignKey(x => x.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Moneda>()
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table => table.HasCheckConstraint(
                    "CK_ParametrizacionContable_Vigencia",
                    "[FechaFin] IS NULL OR [FechaFin] >= [FechaInicio]"
                ));
            });

            modelBuilder.Entity<ParametrizacionContableDetalle>(entity =>
            {
                entity.HasKey(x => x.ParametrizacionContableDetalleId);
                entity.Property(x => x.TipoLinea).HasMaxLength(10).IsRequired();
                entity.Property(x => x.Concepto).HasMaxLength(30).IsRequired();
                entity.Property(x => x.FormulaImporte).HasMaxLength(100);

                entity.HasIndex(x => new { x.ParametrizacionContableId, x.Orden }).IsUnique();

                entity.HasOne(x => x.ParametrizacionContable)
                    .WithMany(p => p.Detalles)
                    .HasForeignKey(x => x.ParametrizacionContableId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CuentaContable)
                    .WithMany()
                    .HasForeignKey(x => x.CuentaContableId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_ParametrizacionContableDetalle_TipoLinea",
                        "[TipoLinea] IN ('DEBE', 'HABER')");
                    table.HasCheckConstraint(
                        "CK_ParametrizacionContableDetalle_Orden",
                        "[Orden] > 0");
                });
            });

            modelBuilder.Entity<PeriodoContable>(entity =>
            {
                entity.HasKey(x => x.PeriodoContableId);
                entity.Property(x => x.Estado).HasConversion<short>();

                entity.HasIndex(x => new { x.Anio, x.Mes }).IsUnique();

                entity.HasOne(x => x.CerradoPorUsuario)
                    .WithMany()
                    .HasForeignKey(x => x.CerradoPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ReabiertoPorUsuario)
                    .WithMany()
                    .HasForeignKey(x => x.ReabiertoPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_PeriodoContable_Anio",
                        "[Anio] >= 2000 AND [Anio] <= 2100"
                    );
                    table.HasCheckConstraint(
                        "CK_PeriodoContable_Mes",
                        "[Mes] >= 1 AND [Mes] <= 12"
                    );
                });
            });
        }

        // =====================================================
        // RECEPCIONES
        // =====================================================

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

        // =====================================================
        // CUENTAS POR PAGAR
        // =====================================================

        private static void ConfigurarCuentasPorPagar(
            ModelBuilder modelBuilder)
        {
            ConfigurarComprobanteProveedor(modelBuilder);
            ConfigurarComprobanteProveedorDetalle(modelBuilder);
            ConfigurarValidacionDocumentaria(modelBuilder);
            ConfigurarCuentaPorPagar(modelBuilder);
            ConfigurarCuotaCuentaPorPagar(modelBuilder);
            ConfigurarMovimientoCuentaPorPagar(modelBuilder);
            ConfigurarDocumentoProveedorRecibido(modelBuilder);
            ConfigurarSimulacionIngresoFacturaProveedor(modelBuilder);
        }
        private static void ConfigurarDocumentoProveedorRecibido(
    ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DocumentoProveedorRecibido>(entity =>
            {
                entity.HasKey(
                    x => x.DocumentoProveedorRecibidoId
                );

                entity.Property(x => x.CanalRecepcion)
                    .HasConversion<short>();

                entity.Property(x => x.EstadoProcesamiento)
                    .HasConversion<short>();

                entity.Property(x => x.NombreArchivoOriginal)
                    .HasMaxLength(255)
                    .IsRequired();
                entity.Property(x => x.NombreArchivoAlmacenado)
                    .HasMaxLength(255)
                    .IsRequired(false);

                entity.Property(x => x.RutaAlmacenamientoXml)
                    .HasMaxLength(1000)
                    .IsRequired(false);

                entity.Property(x => x.ContenidoXml)
                    .HasColumnType("nvarchar(max)")
                    .IsRequired();

                entity.Property(x => x.RutaAlmacenamientoPdf)
                    .HasMaxLength(1000);

                entity.Property(x => x.RutaAlmacenamientoCdr)
                    .HasMaxLength(1000);

                entity.Property(x => x.TipoContenido)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.HashSha256)
                    .HasMaxLength(64)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(x => x.IdempotencyKey)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.IdentificadorExterno)
                    .HasMaxLength(150);

                entity.Property(x => x.MensajeError)
                    .HasMaxLength(2000);

                entity.Property(x => x.EstadoFirmaDigital)
                    .HasMaxLength(40)
                    .HasDefaultValue("NO_EVALUADA")
                    .IsRequired();

                entity.Property(x => x.NombreArchivoCdr)
                    .HasMaxLength(255)
                    .IsRequired(false);

                entity.Property(x => x.ContenidoCdr)
                    .HasColumnType("nvarchar(max)")
                    .IsRequired(false);

                entity.Property(x => x.HashSha256Cdr)
                    .HasMaxLength(64)
                    .IsUnicode(false)
                    .IsRequired(false);

                entity.Property(x => x.CodigoRespuestaCdr)
                    .HasMaxLength(10)
                    .IsRequired(false);

                entity.Property(x => x.DescripcionRespuestaCdr)
                    .HasMaxLength(500)
                    .IsRequired(false);

                entity.Property(x => x.EstadoSunatCdr)
                    .HasMaxLength(60)
                    .HasDefaultValue("SIN_EVIDENCIA_CDR")
                    .IsRequired();

                entity.HasIndex(x => x.HashSha256)
                    .IsUnique();

                entity.HasIndex(x => x.IdempotencyKey)
                    .IsUnique();

                entity.HasIndex(x => new
                {
                    x.EstadoProcesamiento,
                    x.FechaRecepcionUtc
                });

                entity.HasOne(x => x.Proveedor)
                    .WithMany()
                    .HasForeignKey(x => x.ProveedorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ComprobanteProveedor)
                    .WithOne()
                    .HasForeignKey<DocumentoProveedorRecibido>(
                        x => x.ComprobanteProveedorId
                    )
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_DocumentoProveedor_Tamano",
                        "[TamanoBytes] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_DocumentoProveedor_Intentos",
                        "[NumeroIntentosProcesamiento] >= 0"
                    );
                });
            });
        }

        private static void ConfigurarSimulacionIngresoFacturaProveedor(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SimulacionIngresoFacturaProveedor>(entity =>
            {
                entity.HasKey(x => x.SimulacionId);

                entity.Property(x => x.CanalOrigen).HasMaxLength(30).IsRequired();
                entity.Property(x => x.RucEmisor).HasMaxLength(11).IsRequired();
                entity.Property(x => x.TipoComprobanteCodigo).HasMaxLength(10).IsRequired();
                entity.Property(x => x.Serie).HasMaxLength(10).IsRequired();
                entity.Property(x => x.Numero).HasMaxLength(20).IsRequired();
                entity.Property(x => x.MonedaCodigo).HasMaxLength(3).IsRequired();
                entity.Property(x => x.TipoCambio).HasPrecision(18, 6);
                entity.Property(x => x.Subtotal).HasPrecision(18, 2);
                entity.Property(x => x.DescuentoTotal).HasPrecision(18, 2);
                entity.Property(x => x.Impuesto).HasPrecision(18, 2);
                entity.Property(x => x.ImporteTotal).HasPrecision(18, 2);
                entity.Property(x => x.RecepcionIdsCsv).HasMaxLength(500);
                entity.Property(x => x.PayloadNormalizadoJson).HasColumnType("nvarchar(max)").IsRequired();
                entity.Property(x => x.ResultadoSimulacionJson).HasColumnType("nvarchar(max)").IsRequired();
                entity.Property(x => x.HashIntegridad).HasMaxLength(64).IsUnicode(false).IsRequired();
                entity.Property(x => x.NombreArchivoXml).HasMaxLength(255);
                entity.Property(x => x.ContenidoXmlOriginal).HasColumnType("nvarchar(max)");
                entity.Property(x => x.HashSha256Xml).HasMaxLength(64).IsUnicode(false);
                entity.Property(x => x.EstadoFirmaDigital).HasMaxLength(40).IsRequired();
                entity.Property(x => x.NombreArchivoCdr).HasMaxLength(255);
                entity.Property(x => x.ContenidoCdrOriginal).HasColumnType("nvarchar(max)");
                entity.Property(x => x.HashSha256Cdr).HasMaxLength(64).IsUnicode(false);
                entity.Property(x => x.CodigoRespuestaCdr).HasMaxLength(10);
                entity.Property(x => x.DescripcionRespuestaCdr).HasMaxLength(500);
                entity.Property(x => x.EstadoSunatCdr).HasMaxLength(60).IsRequired();
                entity.Property(x => x.Estado).HasMaxLength(30).IsRequired();
                entity.Property(x => x.IdempotencyKeyConfirmacion).HasMaxLength(150);

                entity.HasIndex(x => new { x.UsuarioId, x.Estado, x.ExpiraEnUtc });
                entity.HasIndex(x => new { x.UsuarioId, x.IdempotencyKeyConfirmacion })
                    .IsUnique()
                    .HasFilter("[IdempotencyKeyConfirmacion] IS NOT NULL");
            });
        }
        private static void ConfigurarComprobanteProveedor(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ComprobanteProveedor>(entity =>
            {
                entity.HasKey(
                    x => x.ComprobanteProveedorId
                );

                entity.Property(x => x.TipoComprobanteCodigo)
                    .HasMaxLength(10)
                    .IsUnicode(false)
                    .IsRequired();

                entity.Property(x => x.Serie)
                    .HasMaxLength(10)
                    .IsRequired();

                entity.Property(x => x.Numero)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.FechaEmision)
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(
                        x => x.FechaRecepcionDocumento)
                    .HasColumnType("datetime2")
                    .IsRequired();

                entity.Property(x => x.MonedaCodigo)
                    .HasMaxLength(3)
                    .IsUnicode(false)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.Subtotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.Impuesto)
                    .HasPrecision(18, 2);

                entity.Property(x => x.ImporteTotal)
                    .HasPrecision(18, 2);

                entity.Property(x => x.CanalOrigen)
                    .HasMaxLength(30)
                    .HasDefaultValue("XML")
                    .IsRequired();

                entity.Property(x => x.EsDocumentoSimulado)
                    .HasDefaultValue(false);

                entity.Property(x => x.TipoCambio)
                    .HasPrecision(18, 6)
                    .HasDefaultValue(1m);

                entity.Property(x => x.DescuentoTotal)
                    .HasPrecision(18, 2)
                    .HasDefaultValue(0m);

                entity.HasOne(x => x.Sucursal)
                    .WithMany()
                    .HasForeignKey(x => x.SucursalId)
                    .OnDelete(DeleteBehavior.Restrict);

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

                entity.HasOne(x => x.TipoComprobante)
                    .WithMany()
                    .HasForeignKey(
                        x => x.TipoComprobanteCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Moneda)
                    .WithMany()
                    .HasForeignKey(x => x.MonedaCodigo)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.OrdenCompra)
                    .WithMany()
                    .HasForeignKey(x => x.OrdenCompraId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Recepcion)
                    .WithMany()
                    .HasForeignKey(x => x.RecepcionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(
                    "ComprobantesProveedor",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_Comprobante_Fechas",
                            "CONVERT(date, " +
                            "[FechaRecepcionDocumento]) " +
                            ">= [FechaEmision]"
                        );

                        table.HasCheckConstraint(
                            "CK_Comprobante_Subtotal",
                            "[Subtotal] >= 0"
                        );

                        table.HasCheckConstraint(
                            "CK_Comprobante_Impuesto",
                            "[Impuesto] >= 0"
                        );

                        table.HasCheckConstraint(
                            "CK_Comprobante_ImporteTotal",
                            "[ImporteTotal] > 0"
                        );
                    }
                );
            });
        }

        private static void ConfigurarComprobanteProveedorDetalle(
    ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ComprobanteProveedorDetalle>(
                entity =>
                {
                    entity.HasKey(
                        x => x.ComprobanteProveedorDetalleId
                    );

                    entity.Property(x => x.NumeroLinea)
                        .IsRequired();

                    entity.Property(x => x.CodigoProductoProveedor)
                        .HasMaxLength(50)
                        .IsRequired(false);

                    entity.Property(x => x.Descripcion)
                        .HasMaxLength(300)
                        .IsRequired();

                    entity.Property(x => x.Cantidad)
                        .HasPrecision(18, 4);

                    entity.Property(x => x.PrecioUnitario)
                        .HasPrecision(18, 6);

                    entity.Property(x => x.Subtotal)
                        .HasPrecision(18, 2);

                    entity.Property(x => x.PorcentajeImpuesto)
                        .HasPrecision(9, 4)
                        .HasDefaultValue(18m);

                    entity.Property(x => x.ImporteImpuesto)
                        .HasPrecision(18, 2);

                    entity.Property(x => x.ImporteTotal)
                        .HasPrecision(18, 2);

                    entity.HasIndex(x => new
                    {
                        x.ComprobanteProveedorId,
                        x.NumeroLinea
                    })
                    .IsUnique();

                    entity.HasOne(x => x.ComprobanteProveedor)
                        .WithMany(x => x.Detalles)
                        .HasForeignKey(
                            x => x.ComprobanteProveedorId)
                        .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(x => x.Producto)
                        .WithMany()
                        .HasForeignKey(x => x.ProductoId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.OrdenCompraDetalle)
                        .WithMany()
                        .HasForeignKey(
                            x => x.OrdenCompraDetalleId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.RecepcionDetalle)
                        .WithMany()
                        .HasForeignKey(
                            x => x.RecepcionDetalleId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.ToTable(table =>
                    {
                        table.HasCheckConstraint(
                            "CK_ComprobanteDetalle_NumeroLinea",
                            "[NumeroLinea] > 0"
                        );

                        table.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Cantidad",
                            "[Cantidad] > 0"
                        );

                        table.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Precio",
                            "[PrecioUnitario] >= 0"
                        );

                        table.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Subtotal",
                            "[Subtotal] >= 0"
                        );

                        table.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Impuesto",
                            "[ImporteImpuesto] >= 0"
                        );

                        table.HasCheckConstraint(
                            "CK_ComprobanteDetalle_Importe",
                            "[ImporteTotal] >= 0"
                        );
                    });
                });
        }

        private static void ConfigurarValidacionDocumentaria(
            ModelBuilder modelBuilder)
        {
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
                        x => x.ComprobanteProveedorId
                    );
                });
        }

        private static void ConfigurarCuentaPorPagar(
            ModelBuilder modelBuilder)
        {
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

                entity.HasOne(
                        x => x.BloqueadaPorUsuario)
                    .WithMany()
                    .HasForeignKey(
                        x => x.BloqueadaPorUsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(
                        x => x.AsientoReconocimiento)
                    .WithMany()
                    .HasForeignKey(
                        x => x.AsientoReconocimientoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_CuentaPorPagar_Importe",
                        "[ImporteOriginal] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_CuentaPorPagar_ImporteBase",
                        "[ImporteMonedaBase] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_CuentaPorPagar_Saldo",
                        "[SaldoPendiente] >= 0 AND " +
                        "[SaldoPendiente] <= " +
                        "[ImporteOriginal]"
                    );

                    table.HasCheckConstraint(
                        "CK_CuentaPorPagar_TipoCambio",
                        "[TipoCambio] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_CuentaPorPagar_Fechas",
                        "[FechaVencimiento] >= " +
                        "[FechaRegistro]"
                    );
                });
            });
        }

        private static void ConfigurarCuotaCuentaPorPagar(
            ModelBuilder modelBuilder)
        {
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

                    entity.ToTable(table =>
                    {
                        table.HasCheckConstraint(
                            "CK_Cuota_Importe",
                            "[ImporteCuota] > 0"
                        );

                        table.HasCheckConstraint(
                            "CK_Cuota_Saldo",
                            "[SaldoCuota] >= 0 AND " +
                            "[SaldoCuota] <= " +
                            "[ImporteCuota]"
                        );

                        table.HasCheckConstraint(
                            "CK_Cuota_Numero",
                            "[NumeroCuota] > 0"
                        );
                    });
                });
        }

        private static void ConfigurarMovimientoCuentaPorPagar(
            ModelBuilder modelBuilder)
        {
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

                    entity.ToTable(table =>
                    {
                        table.HasCheckConstraint(
                            "CK_MovimientoCxp_Importe",
                            "[Importe] > 0"
                        );

                        table.HasCheckConstraint(
                            "CK_MovimientoCxp_Saldos",
                            "[SaldoAnterior] >= 0 AND " +
                            "[SaldoPosterior] >= 0"
                        );
                    });
                });
        }

        // =====================================================
        // INVENTARIO
        // =====================================================

        private static void ConfigurarInventario(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StockUbicacion>()
                .HasOne(x => x.Almacen)
                .WithMany()
                .HasForeignKey(x => x.AlmacenId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<StockUbicacion>()
                .HasOne(x => x.UbicacionAnaquel)
                .WithMany()
                .HasForeignKey(x => x.UbicacionAnaquelId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<StockUbicacion>()
                .HasOne(x => x.Producto)
                .WithMany()
                .HasForeignKey(x => x.ProductoId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(x => x.Almacen)
                .WithMany()
                .HasForeignKey(x => x.AlmacenId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<MovimientoInventario>()
                .HasOne(x => x.Producto)
                .WithMany()
                .HasForeignKey(x => x.ProductoId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Kardex>()
                .HasOne(x => x.MovimientoInventario)
                .WithMany()
                .HasForeignKey(x => x.MovimientoInventarioId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Kardex>()
                .HasOne(x => x.Almacen)
                .WithMany()
                .HasForeignKey(x => x.AlmacenId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Kardex>()
                .HasOne(x => x.Producto)
                .WithMany()
                .HasForeignKey(x => x.ProductoId)
                .OnDelete(DeleteBehavior.NoAction);
        }

        // =====================================================
        // COSTOS Y ACTIVOS FIJOS
        // =====================================================

        private static void ConfigurarCostos(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CostoAdquisicion>(entity =>
            {
                entity.HasKey(x => x.CostoAdquisicionId);
                entity.HasMany(x => x.Detalles)
                    .WithOne(x => x.CostoAdquisicion)
                    .HasForeignKey(x => x.CostoAdquisicionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<KardexValorizado>(entity =>
            {
                entity.HasKey(x => x.KardexValorizadoId);
                entity.HasIndex(x => new { x.ProductoId, x.AlmacenId, x.FechaMovimiento });
            });
        }

        private static void ConfigurarActivosFijos(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ClaseActivo>(entity =>
            {
                entity.HasIndex(x => x.Codigo).IsUnique();
                entity.Property(x => x.PorcentajeDepreciacionAnual).HasPrecision(9, 4);
            });

            modelBuilder.Entity<ActivoFijo>(entity =>
            {
                entity.HasIndex(x => x.CodigoPatrimonial).IsUnique();
                entity.Property(x => x.ValorAdquisicion).HasPrecision(18, 2);
                entity.Property(x => x.ValorResidual).HasPrecision(18, 2);
                entity.Property(x => x.DepreciacionAcumulada).HasPrecision(18, 2);
                entity.Property(x => x.ValorNetoLibros).HasPrecision(18, 2);

                entity.HasOne(x => x.ClaseActivo)
                    .WithMany()
                    .HasForeignKey(x => x.ClaseActivoId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Almacen)
                    .WithMany()
                    .HasForeignKey(x => x.AlmacenId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CentroCosto)
                    .WithMany()
                    .HasForeignKey(x => x.CentroCostoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DepreciacionActivo>(entity =>
            {
                entity.Property(x => x.ValorLibrosAnterior).HasPrecision(18, 2);
                entity.Property(x => x.CuotaDepreciacionMes).HasPrecision(18, 2);
                entity.Property(x => x.DepreciacionAcumuladaNueva).HasPrecision(18, 2);
                entity.Property(x => x.ValorLibrosNuevo).HasPrecision(18, 2);

                entity.HasOne(x => x.ActivoFijo)
                    .WithMany()
                    .HasForeignKey(x => x.ActivoFijoId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MovimientoActivoFijo>(entity =>
            {
                entity.HasOne(x => x.ActivoFijo)
                    .WithMany()
                    .HasForeignKey(x => x.ActivoFijoId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        // =====================================================
        // LOGÍSTICA
        // =====================================================

        private static void ConfigurarLogistica(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Vehiculo>()
                .HasIndex(x => x.Placa)
                .IsUnique();

            modelBuilder.Entity<Ruta>()
                .HasIndex(x => x.CodigoRuta)
                .IsUnique();

            modelBuilder.Entity<CamaraFrio>()
                .HasIndex(x => x.CodigoCamara)
                .IsUnique();

            modelBuilder.Entity<CamaraFrio>()
                .ToTable(table =>
                    table.HasCheckConstraint(
                        "CK_CamaraFrio_Temperaturas",
                        "[TemperaturaMinima] <= " +
                        "[TemperaturaMaxima]"
                    )
                );

            modelBuilder.Entity<Conductor>()
                .HasIndex(x => new
                {
                    x.TipoDocumento,
                    x.NumeroDocumento
                })
                .IsUnique();

            modelBuilder.Entity<Conductor>()
                .HasIndex(x => x.NumeroLicencia)
                .IsUnique();

            modelBuilder.Entity<SolicitudTransporte>()
                .HasIndex(x => x.CodigoSolicitud)
                .IsUnique();

            modelBuilder.Entity<SolicitudTransporte>()
                .ToTable(table =>
                    table.HasCheckConstraint(
                        "CK_SolicitudTransporte_Peso",
                        "[PesoEstimadoKg] IS NULL OR " +
                        "[PesoEstimadoKg] > 0"
                    )
                );

            modelBuilder.Entity<ProgramacionTransporte>()
                .ToTable(table =>
                    table.HasCheckConstraint(
                        "CK_ProgramacionTransporte_Fechas",
                        "[FechaLlegadaEstimada] >= " +
                        "[FechaSalidaProgramada]"
                    )
                );

            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.SolicitudTransporte)
                .WithMany()
                .HasForeignKey(x => x.IdSolicitudTransporte)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.Vehiculo)
                .WithMany()
                .HasForeignKey(x => x.IdVehiculo)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.Conductor)
                .WithMany()
                .HasForeignKey(x => x.IdConductor)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProgramacionTransporte>()
                .HasOne(x => x.Ruta)
                .WithMany()
                .HasForeignKey(x => x.IdRuta)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<IncidenciaTransporte>()
                .HasOne(x => x.ProgramacionTransporte)
                .WithMany()
                .HasForeignKey(x => x.IdProgramacionTransporte)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RegistroTemperatura>()
                .HasOne(x => x.CamaraFrio)
                .WithMany()
                .HasForeignKey(x => x.IdCamaraFrio)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AlertaTemperatura>()
                .HasOne(x => x.RegistroTemperatura)
                .WithMany()
                .HasForeignKey(x => x.IdRegistroTemperatura)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private void ConfigurarDistribucion(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PedidoReposicion>(e =>
            {
                e.HasOne(x => x.AlmacenOrigen).WithMany()
                    .HasForeignKey(x => x.AlmacenOrigenId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AlmacenDestino).WithMany()
                    .HasForeignKey(x => x.AlmacenDestinoId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ProgramacionTransporte).WithMany()
                    .HasForeignKey(x => x.ProgramacionTransporteId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(x => x.Detalles).WithOne(d => d.PedidoReposicion)
                    .HasForeignKey(d => d.PedidoReposicionId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<PedidoReposicionDetalle>(e =>
            {
                e.HasOne(d => d.Producto).WithMany()
                    .HasForeignKey(d => d.ProductoId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<HojaPicking>(e =>
            {
                e.HasOne(h => h.PedidoReposicion).WithMany()
                    .HasForeignKey(h => h.PedidoReposicionId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(h => h.Detalles).WithOne(d => d.HojaPicking)
                    .HasForeignKey(d => d.HojaPickingId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<HojaPickingDetalle>(e =>
            {
                e.HasOne(d => d.Producto).WithMany()
                    .HasForeignKey(d => d.ProductoId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.UbicacionAnaquel).WithMany()
                    .HasForeignKey(d => d.UbicacionAnaquelId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<EmpaquePedido>(e =>
            {
                e.HasOne(x => x.PedidoReposicion).WithMany()
                    .HasForeignKey(x => x.PedidoReposicionId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GuiaRemision>(e =>
            {
                e.HasOne(g => g.PedidoReposicion).WithMany()
                    .HasForeignKey(g => g.PedidoReposicionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(g => g.Vehiculo).WithMany()
                    .HasForeignKey(g => g.VehiculoId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(g => g.Conductor).WithMany()
                    .HasForeignKey(g => g.ConductorId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(g => g.Detalles).WithOne(d => d.GuiaRemision)
                    .HasForeignKey(d => d.GuiaRemisionId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GuiaRemisionDetalle>(e =>
            {
                e.HasOne(d => d.Producto).WithMany()
                    .HasForeignKey(d => d.ProductoId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<RecepcionTienda>(e =>
            {
                e.HasOne(r => r.PedidoReposicion).WithMany()
                    .HasForeignKey(r => r.PedidoReposicionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(r => r.GuiaRemision).WithMany()
                    .HasForeignKey(r => r.GuiaRemisionId).OnDelete(DeleteBehavior.Restrict);
                e.HasMany(r => r.Detalles).WithOne(d => d.RecepcionTienda)
                    .HasForeignKey(d => d.RecepcionTiendaId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<RecepcionTiendaDetalle>(e =>
            {
                e.HasOne(d => d.Producto).WithMany()
                    .HasForeignKey(d => d.ProductoId).OnDelete(DeleteBehavior.Restrict);
            });

            Fase2VentasCxcCobranzasConfiguration.Aplicar(modelBuilder);
            Fase3TesoreriaCajaConfiguration.Aplicar(modelBuilder);
            Fase4AConciliacionBancariaConfiguration.Aplicar(modelBuilder);
            Fase4CPeriodoContableHistorialConfiguration.Aplicar(modelBuilder);
            Fase5AActivosFijosContabilidadConfiguration.Aplicar(modelBuilder);
            Fase5BNotasCreditoDebitoConfiguration.Aplicar(modelBuilder);
            Fase5CLiquidacionIgvConfiguration.Aplicar(modelBuilder);
            Fase5DDetraccionesConfiguration.Aplicar(modelBuilder);
            Fase5ELibrosElectronicosConfiguration.Aplicar(modelBuilder);
        }
    }
}
