using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones;

public static class Fase3TesoreriaCajaConfiguration
{
    public static void Aplicar(ModelBuilder modelBuilder)
    {
        // =====================================================
        // CATEGORÍAS DE INGRESO Y EGRESO
        // =====================================================
        modelBuilder.Entity<CategoriaIngreso>(e =>
        {
            e.ToTable("CategoriaIngreso");
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_CategoriaIngreso_Codigo");
            e.HasOne(x => x.CuentaContable).WithMany()
                .HasForeignKey(x => x.CuentaContableId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CategoriaEgreso>(e =>
        {
            e.ToTable("CategoriaEgreso");
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_CategoriaEgreso_Codigo");
            e.HasOne(x => x.CuentaContable).WithMany()
                .HasForeignKey(x => x.CuentaContableId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // CAJA, SESIONES, MOVIMIENTOS Y ARQUEOS
        // =====================================================
        modelBuilder.Entity<Caja>(e =>
        {
            e.ToTable("Caja", t =>
            {
                t.HasCheckConstraint("CK_Caja_Tolerancia", "[ToleranciaDiferencia] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_Caja_Codigo");
            e.HasIndex(x => new { x.SucursalId, x.Estado }).HasDatabaseName("IX_Caja_Sucursal_Estado");
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaContable).WithMany()
                .HasForeignKey(x => x.CuentaContableId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CajaSesion>(e =>
        {
            e.ToTable("CajaSesion", t =>
            {
                t.HasCheckConstraint("CK_CajaSesion_SaldoInicial", "[SaldoInicial] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            // Una sola sesión abierta por caja
            e.HasIndex(x => x.CajaId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] = 1")
                .HasDatabaseName("UX_CajaSesion_Caja_Abierta");
            e.HasOne(x => x.Caja).WithMany(c => c.Sesiones)
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoDiferencia).WithMany()
                .HasForeignKey(x => x.AsientoDiferenciaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MovimientoCaja>(e =>
        {
            e.ToTable("MovimientoCaja", t =>
            {
                t.HasCheckConstraint("CK_MovimientoCaja_Importe",
                    "[Importe] >= 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_MovimientoCaja_Codigo");
            e.HasIndex(x => new { x.CajaSesionId, x.FechaHora }).HasDatabaseName("IX_MovimientoCaja_Sesion_Fecha");
            e.HasOne(x => x.Caja).WithMany()
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CajaSesion).WithMany(s => s.Movimientos)
                .HasForeignKey(x => x.CajaSesionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArqueoCaja>(e =>
        {
            e.ToTable("ArqueoCaja", t =>
            {
                t.HasCheckConstraint("CK_ArqueoCaja_Importes",
                    "[EfectivoContado] >= 0 AND [OtrosMedios] >= 0 AND [TotalContado] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasOne(x => x.Caja).WithMany()
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CajaSesion).WithMany(s => s.Arqueos)
                .HasForeignKey(x => x.CajaSesionId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(d => d.ArqueoCaja)
                .HasForeignKey(d => d.ArqueoCajaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArqueoCajaDetalle>(e =>
        {
            e.ToTable("ArqueoCajaDetalle", t =>
            {
                t.HasCheckConstraint("CK_ArqueoCajaDetalle_Valores",
                    "[Denominacion] > 0 AND [Cantidad] >= 0 AND [Subtotal] >= 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        });

        // =====================================================
        // INGRESOS DE TESORERÍA NO COMERCIALES
        // =====================================================
        modelBuilder.Entity<IngresoTesoreria>(e =>
        {
            e.ToTable("IngresoTesoreria", t =>
            {
                t.HasCheckConstraint("CK_IngresoTesoreria_Importe", "[Importe] > 0 AND [TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_IngresoTesoreria_Codigo");
            e.HasIndex(x => new { x.CuentaBancariaId, x.Referencia })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [CuentaBancariaId] IS NOT NULL AND [Estado] <> 5")
                .HasDatabaseName("UX_IngresoTesoreria_Banco_Referencia");
            e.HasIndex(x => new { x.CajaId, x.Referencia })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [CajaId] IS NOT NULL AND [Estado] <> 5")
                .HasDatabaseName("UX_IngresoTesoreria_Caja_Referencia");
            e.HasOne(x => x.CategoriaIngreso).WithMany()
                .HasForeignKey(x => x.CategoriaIngresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caja).WithMany()
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CajaSesion).WithMany()
                .HasForeignKey(x => x.CajaSesionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(d => d.IngresoTesoreria)
                .HasForeignKey(d => d.IngresoTesoreriaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IngresoTesoreriaDetalle>(e =>
        {
            e.ToTable("IngresoTesoreriaDetalle", t =>
            {
                t.HasCheckConstraint("CK_IngresoTesoreriaDetalle_Importe", "[Importe] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.IngresoTesoreriaId, x.NumeroLinea })
                .IsUnique().HasDatabaseName("UX_IngresoTesoreriaDetalle_Linea");
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // SOLICITUDES, APROBACIONES Y EGRESOS NO COMERCIALES
        // =====================================================
        modelBuilder.Entity<SolicitudEgreso>(e =>
        {
            e.ToTable("SolicitudEgreso", t =>
            {
                t.HasCheckConstraint("CK_SolicitudEgreso_Importe", "[ImporteSolicitado] > 0 AND [TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_SolicitudEgreso_Codigo");
            e.HasIndex(x => new { x.SucursalId, x.Estado }).HasDatabaseName("IX_SolicitudEgreso_Sucursal_Estado");
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CategoriaEgreso).WithMany()
                .HasForeignKey(x => x.CategoriaEgresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(d => d.SolicitudEgreso)
                .HasForeignKey(d => d.SolicitudEgresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Aprobaciones).WithOne(a => a.SolicitudEgreso)
                .HasForeignKey(a => a.SolicitudEgresoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SolicitudEgresoDetalle>(e =>
        {
            e.ToTable("SolicitudEgresoDetalle", t =>
            {
                t.HasCheckConstraint("CK_SolicitudEgresoDetalle_Importe", "[Importe] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.SolicitudEgresoId, x.NumeroLinea })
                .IsUnique().HasDatabaseName("UX_SolicitudEgresoDetalle_Linea");
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AprobacionEgreso>(e =>
        {
            e.ToTable("AprobacionEgreso");
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
        });

        modelBuilder.Entity<EgresoTesoreria>(e =>
        {
            e.ToTable("EgresoTesoreria", t =>
            {
                t.HasCheckConstraint("CK_EgresoTesoreria_Importe", "[Importe] > 0 AND [TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_EgresoTesoreria_Codigo");
            e.HasIndex(x => x.SolicitudEgresoId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 4")
                .HasDatabaseName("UX_EgresoTesoreria_Solicitud_Activa");
            e.HasIndex(x => new { x.CuentaBancariaId, x.Referencia })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [CuentaBancariaId] IS NOT NULL AND [Estado] <> 4")
                .HasDatabaseName("UX_EgresoTesoreria_Banco_Referencia");
            e.HasOne(x => x.SolicitudEgreso).WithMany()
                .HasForeignKey(x => x.SolicitudEgresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CategoriaEgreso).WithMany()
                .HasForeignKey(x => x.CategoriaEgresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caja).WithMany()
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CajaSesion).WithMany()
                .HasForeignKey(x => x.CajaSesionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // FONDO FIJO, ENTREGAS, RENDICIONES Y REPOSICIONES
        // =====================================================
        modelBuilder.Entity<FondoFijo>(e =>
        {
            e.ToTable("FondoFijo", t =>
            {
                t.HasCheckConstraint("CK_FondoFijo_Importes",
                    "[ImporteAutorizado] > 0 AND [SaldoDisponible] >= 0 AND [SaldoDisponible] <= [ImporteAutorizado]");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_FondoFijo_Codigo");
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaContable).WithMany()
                .HasForeignKey(x => x.CuentaContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Entregas).WithOne(ent => ent.FondoFijo)
                .HasForeignKey(ent => ent.FondoFijoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EntregaFondoFijo>(e =>
        {
            e.ToTable("EntregaFondoFijo", t =>
            {
                t.HasCheckConstraint("CK_EntregaFondoFijo_Importe", "[ImporteEntregado] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_EntregaFondoFijo_Codigo");
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caja).WithMany()
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RendicionFondoFijo>(e =>
        {
            e.ToTable("RendicionFondoFijo", t =>
            {
                t.HasCheckConstraint("CK_RendicionFondoFijo_Importes",
                    "[ImporteEntregado] > 0 AND [ImporteGastado] >= 0 AND [ImporteDevuelto] >= 0 AND [ImporteRendido] = [ImporteGastado] + [ImporteDevuelto]");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_RendicionFondoFijo_Codigo");
            e.HasIndex(x => x.EntregaFondoFijoId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 4")
                .HasDatabaseName("UX_RendicionFondoFijo_Entrega");
            e.HasOne(x => x.FondoFijo).WithMany()
                .HasForeignKey(x => x.FondoFijoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.EntregaFondoFijo).WithMany()
                .HasForeignKey(x => x.EntregaFondoFijoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(d => d.RendicionFondoFijo)
                .HasForeignKey(d => d.RendicionFondoFijoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RendicionFondoFijoDetalle>(e =>
        {
            e.ToTable("RendicionFondoFijoDetalle", t =>
            {
                t.HasCheckConstraint("CK_RendicionFondoFijoDetalle_Importe", "[Importe] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => new { x.RucProveedor, x.TipoDocumento, x.SerieDocumento, x.NumeroDocumento })
                .IsUnique()
                .HasFilter("[Habilitado] = 1")
                .HasDatabaseName("UX_RendicionFondoFijoDetalle_Comprobante");
            e.HasOne(x => x.CategoriaEgreso).WithMany()
                .HasForeignKey(x => x.CategoriaEgresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReposicionFondoFijo>(e =>
        {
            e.ToTable("ReposicionFondoFijo", t =>
            {
                t.HasCheckConstraint("CK_ReposicionFondoFijo_Importe", "[ImporteRepuesto] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_ReposicionFondoFijo_Codigo");
            e.HasIndex(x => x.RendicionFondoFijoId)
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 4")
                .HasDatabaseName("UX_ReposicionFondoFijo_Rendicion");
            e.HasOne(x => x.FondoFijo).WithMany()
                .HasForeignKey(x => x.FondoFijoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RendicionFondoFijo).WithMany()
                .HasForeignKey(x => x.RendicionFondoFijoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caja).WithMany()
                .HasForeignKey(x => x.CajaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
        });

        // =====================================================
        // BANCOS, TRANSFERENCIAS Y COMISIONES
        // =====================================================
        modelBuilder.Entity<MovimientoBancario>(e =>
        {
            e.ToTable("MovimientoBancario", t =>
            {
                t.HasCheckConstraint("CK_MovimientoBancario_Importes",
                    "[Importe] > 0 AND [Cargo] >= 0 AND [Abono] >= 0 AND (([Cargo] > 0 AND [Abono] = 0) OR ([Abono] > 0 AND [Cargo] = 0))");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_MovimientoBancario_Codigo");
            e.HasIndex(x => new { x.CuentaBancariaId, x.DocumentoOrigenTipo, x.DocumentoOrigenId })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 4")
                .HasDatabaseName("UX_MovimientoBancario_Origen_Cuenta");
            e.HasIndex(x => new { x.CuentaBancariaId, x.FechaOperacion })
                .HasDatabaseName("IX_MovimientoBancario_Cuenta_Fecha");
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TransferenciaBancaria>(e =>
        {
            e.ToTable("TransferenciaBancaria", t =>
            {
                t.HasCheckConstraint("CK_TransferenciaBancaria_CuentasEImportes",
                    "[CuentaOrigenId] <> [CuentaDestinoId] AND [ImporteOrigen] > 0 AND [ImporteDestino] > 0 AND [TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaOrigenCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.Property(x => x.MonedaDestinoCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_TransferenciaBancaria_Codigo");
            e.HasIndex(x => new { x.CuentaOrigenId, x.CuentaDestinoId, x.Referencia })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 4 AND [Estado] <> 5")
                .HasDatabaseName("UX_TransferenciaBancaria_Cuentas_Referencia");
            e.HasOne(x => x.CuentaOrigen).WithMany()
                .HasForeignKey(x => x.CuentaOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CuentaDestino).WithMany()
                .HasForeignKey(x => x.CuentaDestinoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SucursalOrigen).WithMany()
                .HasForeignKey(x => x.SucursalOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SucursalDestino).WithMany()
                .HasForeignKey(x => x.SucursalDestinoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MonedaOrigen).WithMany()
                .HasForeignKey(x => x.MonedaOrigenCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MonedaDestino).WithMany()
                .HasForeignKey(x => x.MonedaDestinoCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MovimientoSalida).WithMany()
                .HasForeignKey(x => x.MovimientoSalidaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MovimientoEntrada).WithMany()
                .HasForeignKey(x => x.MovimientoEntradaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ComisionBancaria>(e =>
        {
            e.ToTable("ComisionBancaria", t =>
            {
                t.HasCheckConstraint("CK_ComisionBancaria_Importe", "[Importe] > 0 AND [TipoCambio] > 0");
            });
            e.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            e.Property(x => x.MonedaCodigo).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("UX_ComisionBancaria_Codigo");
            e.HasIndex(x => new { x.CuentaBancariaId, x.Referencia, x.Fecha, x.Importe })
                .IsUnique()
                .HasFilter("[Habilitado] = 1 AND [Estado] <> 4")
                .HasDatabaseName("UX_ComisionBancaria_Unica");
            e.HasOne(x => x.CuentaBancaria).WithMany()
                .HasForeignKey(x => x.CuentaBancariaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CentroCosto).WithMany()
                .HasForeignKey(x => x.CentroCostoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CategoriaEgreso).WithMany()
                .HasForeignKey(x => x.CategoriaEgresoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Moneda).WithMany()
                .HasForeignKey(x => x.MonedaCodigo).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MovimientoBancario).WithMany()
                .HasForeignKey(x => x.MovimientoBancarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AsientoContable).WithMany()
                .HasForeignKey(x => x.AsientoContableId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
