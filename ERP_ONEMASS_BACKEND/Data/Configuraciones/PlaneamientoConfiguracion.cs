using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.Configuraciones
{
    /// <summary>
    /// Configuración (Fluent API) de las 17 tablas del módulo de Planeamiento
    /// (PE.01). Se llama UNA sola vez desde ApplicationDbContext.OnModelCreating:
    ///     PlaneamientoConfiguracion.Configurar(modelBuilder);
    ///
    /// Está en un archivo aparte para no generar conflictos de Git con el
    /// ApplicationDbContext, que editan todos los integrantes.
    ///
    /// Los valores numéricos de los enums (ej. Estado = 3) son los que están
    /// definidos en Models/Enums/*.cs.
    /// </summary>
    public static class PlaneamientoConfiguracion
    {
        public static void Configurar(ModelBuilder modelBuilder)
        {
            ConfigurarControlDelCiclo(modelBuilder);
            ConfigurarPreparacionDeDatos(modelBuilder);
            ConfigurarModelado(modelBuilder);
            ConfigurarPoliticasDeStock(modelBuilder);
            ConfigurarReabastecimiento(modelBuilder);
            EvitarCascadasMultiples(modelBuilder);
        }

        // ---------------------------------------------------------------
        // PE.01  Ciclo y observaciones
        // ---------------------------------------------------------------
        private static void ConfigurarControlDelCiclo(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CicloPlaneamiento>(entity =>
            {
                entity.HasIndex(c => c.Codigo).IsUnique();

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_CicloPlaneamiento_Fechas",
                    "[FechaFin] IS NULL OR [FechaFin] >= [FechaInicio]"));
            });

            modelBuilder.Entity<ObservacionCiclo>(entity =>
            {
                entity.HasIndex(o => new { o.CicloPlaneamientoId, o.Resuelta });

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_ObservacionCiclo_Resolucion",
                    "[Resuelta] = 0 OR [FechaResolucion] IS NOT NULL"));
            });
        }

        // ---------------------------------------------------------------
        // PE.01.01  Preparación de datos logísticos
        // ---------------------------------------------------------------
        private static void ConfigurarPreparacionDeDatos(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DatasetLogistico>(entity =>
            {
                // Una versión por ciclo (se reextrae => versión + 1)
                entity.HasIndex(d => new { d.CicloPlaneamientoId, d.Version }).IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_DatasetLogistico_Ventana", "[VentanaDesde] < [VentanaHasta]");
                    t.HasCheckConstraint("CK_DatasetLogistico_Cobertura", "[CoberturaPct] BETWEEN 0 AND 100");
                    // Estado 4 = Publicado
                    t.HasCheckConstraint("CK_DatasetLogistico_Publicado",
                        "[Estado] <> 4 OR [FechaPublicacion] IS NOT NULL");
                });
            });

            modelBuilder.Entity<DimFecha>(entity =>
            {
                entity.HasIndex(f => f.Fecha).IsUnique();
            });

            modelBuilder.Entity<FactVentaDiaria>(entity =>
            {
                entity.HasIndex(f => new { f.DatasetLogisticoId, f.FechaId, f.AlmacenId, f.ProductoId })
                      .IsUnique();
                entity.HasIndex(f => new { f.ProductoId, f.FechaId });

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_FactVentaDiaria_Valores",
                    "[UnidadesVendidas] >= 0 AND [VentaNeta] >= 0 AND [DescuentoPromedioPct] BETWEEN 0 AND 100"));
            });

            modelBuilder.Entity<FactStockDiario>(entity =>
            {
                entity.HasIndex(f => new { f.DatasetLogisticoId, f.FechaId, f.AlmacenId, f.ProductoId })
                      .IsUnique();
                entity.HasIndex(f => new { f.ProductoId, f.FechaId });

                // Calculada por SQL Server
                entity.Property(f => f.HuboQuiebre)
                      .HasComputedColumnSql(
                          "CASE WHEN [StockCierre] = 0 THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END",
                          stored: true);

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_FactStockDiario_Valores",
                    "[StockCierre] >= 0 AND [UnidadesEntrada] >= 0 AND [UnidadesSalida] >= 0"));
            });

            modelBuilder.Entity<FeatureDemanda>(entity =>
            {
                entity.HasIndex(f => new { f.DatasetLogisticoId, f.FechaId, f.AlmacenId, f.ProductoId })
                      .IsUnique();
                entity.HasIndex(f => new { f.ProductoId, f.FechaId });
            });
        }

        // ---------------------------------------------------------------
        // PE.01.02  Modelado predictivo de demanda
        // ---------------------------------------------------------------
        private static void ConfigurarModelado(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ModeloDemanda>(entity =>
            {
                entity.HasIndex(m => new { m.CicloPlaneamientoId, m.VersionModelo }).IsUnique();

                // Solo UN modelo óptimo aprobado por ciclo
                // (EsModeloOptimo = 1 y EstadoAprobacion 2 = Aprobado)
                entity.HasIndex(m => m.CicloPlaneamientoId)
                      .IsUnique()
                      .HasFilter("[EsModeloOptimo] = 1 AND [EstadoAprobacion] = 2")
                      .HasDatabaseName("UX_ModeloDemanda_OptimoAprobado");

                entity.ToTable(t =>
                {
                    // División temporal: se entrena con el pasado, se valida con lo posterior
                    t.HasCheckConstraint("CK_ModeloDemanda_DivisionTemporal",
                        "[EntrenamientoDesde] < [EntrenamientoHasta] " +
                        "AND [EntrenamientoHasta] < [ValidacionDesde] " +
                        "AND [ValidacionDesde] < [ValidacionHasta]");

                    // Aprobado => quién y cuándo; y quien selecciona NO aprueba (segregación de funciones)
                    t.HasCheckConstraint("CK_ModeloDemanda_Aprobacion",
                        "[EstadoAprobacion] <> 2 OR ([AprobadoPorUsuarioId] IS NOT NULL " +
                        "AND [FechaAprobacion] IS NOT NULL " +
                        "AND [AprobadoPorUsuarioId] <> ISNULL([SeleccionadoPorUsuarioId], 0))");
                });
            });

            modelBuilder.Entity<ValidacionModelo>(entity =>
            {
                entity.HasIndex(v => new { v.ModeloDemandaId, v.CategoriaProductoId, v.PeriodoDesde, v.PeriodoHasta })
                      .IsUnique();

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_ValidacionModelo_Valores",
                    "[Mape] >= 0 AND [Wape] >= 0 AND [PeriodoDesde] < [PeriodoHasta]"));
            });

            modelBuilder.Entity<PronosticoDemanda>(entity =>
            {
                entity.HasIndex(p => new { p.ModeloDemandaId, p.ProductoId, p.AlmacenId, p.Fecha })
                      .IsUnique();
                entity.HasIndex(p => new { p.ProductoId, p.AlmacenId, p.Fecha });

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_PronosticoDemanda_Valores",
                    "[DemandaPronosticada] >= 0 " +
                    "AND ([LimiteInferior] IS NULL OR [LimiteInferior] <= [DemandaPronosticada]) " +
                    "AND ([LimiteSuperior] IS NULL OR [LimiteSuperior] >= [DemandaPronosticada])"));
            });
        }

        // ---------------------------------------------------------------
        // PE.01.03  Políticas de stock e inventarios
        // ---------------------------------------------------------------
        private static void ConfigurarPoliticasDeStock(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ClasificacionAbc>(entity =>
            {
                entity.HasIndex(c => new { c.CicloPlaneamientoId, c.ProductoId }).IsUnique();

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_ClasificacionAbc_Umbrales",
                    "[UmbralA] > 0 AND [UmbralA] < [UmbralB] AND [UmbralB] <= 100"));
            });

            modelBuilder.Entity<PoliticaStock>(entity =>
            {
                entity.HasIndex(p => new { p.CicloPlaneamientoId, p.Version }).IsUnique();

                // Solo UNA política vigente a la vez (Estado 3 = Vigente)
                entity.HasIndex(p => p.Estado)
                      .IsUnique()
                      .HasFilter("[Estado] = 3")
                      .HasDatabaseName("UX_PoliticaStock_UnaVigente");

                // Vigente (3) o Reemplazada (5) => fue aprobada por alguien distinto a quien la elaboró
                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_PoliticaStock_Aprobacion",
                    "[Estado] NOT IN (3, 5) OR ([AprobadaPorUsuarioId] IS NOT NULL " +
                    "AND [FechaAprobacion] IS NOT NULL " +
                    "AND [AprobadaPorUsuarioId] <> [ElaboradaPorUsuarioId])"));
            });

            modelBuilder.Entity<PoliticaStockDetalle>(entity =>
            {
                entity.HasIndex(d => new { d.PoliticaStockId, d.ProductoId, d.AlmacenId }).IsUnique();

                // Punto de reorden = demanda diaria x lead time + stock de seguridad
                entity.Property(d => d.PuntoReorden)
                      .HasComputedColumnSql(
                          "CAST(CEILING([DemandaMediaDiaria] * [LeadTimeDias]) AS int) + [StockSeguridad]",
                          stored: true);

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_PoliticaStockDetalle_Niveles",
                    "[StockSeguridad] >= 0 AND [StockMinimo] >= [StockSeguridad] AND [StockMaximo] >= [StockMinimo]"));
            });
        }

        // ---------------------------------------------------------------
        // PE.01.04  Planificación de reabastecimiento y compras
        // ---------------------------------------------------------------
        private static void ConfigurarReabastecimiento(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<NecesidadReposicion>(entity =>
            {
                entity.HasIndex(n => new { n.CicloPlaneamientoId, n.ProductoId, n.AlmacenId }).IsUnique();
                entity.HasIndex(n => new { n.CicloPlaneamientoId, n.RequiereReposicion });

                // Necesidades calculadas por SQL Server (demanda - stock - tránsito).
                // Cada expresión se escribe completa: una columna calculada no puede usar a otra.
                entity.Property(n => n.StockProyectado)
                      .HasComputedColumnSql(
                          "[StockDisponible] + [StockEnTransito] - [DemandaHorizonte]",
                          stored: true);

                entity.Property(n => n.NecesidadNeta)
                      .HasComputedColumnSql(
                          "CASE WHEN [DemandaHorizonte] - [StockDisponible] - [StockEnTransito] > 0 " +
                          "THEN [DemandaHorizonte] - [StockDisponible] - [StockEnTransito] ELSE 0 END",
                          stored: true);

                entity.Property(n => n.RequiereReposicion)
                      .HasComputedColumnSql(
                          "CASE WHEN [StockDisponible] + [StockEnTransito] - [DemandaHorizonte] < [StockMinimo] " +
                          "THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END",
                          stored: true);

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_NecesidadReposicion_Valores",
                    "[HorizonteDias] > 0 AND [DemandaHorizonte] >= 0 AND [StockDisponible] >= 0 " +
                    "AND [StockEnTransito] >= 0 AND [StockMinimo] >= 0"));
            });

            modelBuilder.Entity<PlanReabastecimiento>(entity =>
            {
                entity.HasIndex(p => new { p.CicloPlaneamientoId, p.Version }).IsUnique();

                entity.ToTable(t =>
                {
                    // Autorizado (3) o Enviado a PO.01 (5) => autorizó alguien distinto a quien lo elaboró
                    t.HasCheckConstraint("CK_PlanReabastecimiento_Autorizacion",
                        "[Estado] NOT IN (3, 5) OR ([AutorizadoPorUsuarioId] IS NOT NULL " +
                        "AND [FechaAutorizacion] IS NOT NULL " +
                        "AND [AutorizadoPorUsuarioId] <> [ElaboradoPorUsuarioId])");

                    // Enviado a PO.01 (5) => tiene fecha de envío
                    t.HasCheckConstraint("CK_PlanReabastecimiento_Envio",
                        "[Estado] <> 5 OR [FechaEnvioPO01] IS NOT NULL");
                });
            });

            modelBuilder.Entity<OrdenReposicion>(entity =>
            {
                entity.HasIndex(o => new { o.PlanReabastecimientoId, o.Estado });

                entity.ToTable(t =>
                {
                    // Tipo 1 = Compra (lleva proveedor, no origen)
                    // Tipo 2 = Transferencia (lleva origen distinto al destino, no proveedor)
                    t.HasCheckConstraint("CK_OrdenReposicion_Tipo",
                        "([Tipo] = 1 AND [ProveedorId] IS NOT NULL AND [AlmacenOrigenId] IS NULL) " +
                        "OR ([Tipo] = 2 AND [AlmacenOrigenId] IS NOT NULL AND [ProveedorId] IS NULL " +
                        "AND [AlmacenOrigenId] <> [AlmacenDestinoId])");

                    t.HasCheckConstraint("CK_OrdenReposicion_Fechas",
                        "[FechaEntregaEstimada] >= [FechaEmisionProgramada]");
                });
            });

            modelBuilder.Entity<OrdenReposicionDetalle>(entity =>
            {
                entity.HasIndex(d => new { d.OrdenReposicionId, d.ProductoId }).IsUnique();

                entity.ToTable(t => t.HasCheckConstraint(
                    "CK_OrdenReposicionDetalle_Cantidades",
                    "[CantidadSugerida] > 0 AND ([CantidadAprobada] IS NULL OR [CantidadAprobada] >= 0)"));
            });
        }

        // ---------------------------------------------------------------
        // Mismo criterio que usa el equipo en ConfigurarInventario:
        // SQL Server no permite varios caminos de borrado en cascada, así que
        // todas las llaves foráneas de Planeamiento NO borran en cascada.
        // ---------------------------------------------------------------
        private static void EvitarCascadasMultiples(ModelBuilder modelBuilder)
        {
            var espacioDeNombres = typeof(CicloPlaneamiento).Namespace;

            foreach (var llaveForanea in modelBuilder.Model.GetEntityTypes()
                         .Where(t => t.ClrType.Namespace == espacioDeNombres)
                         .SelectMany(t => t.GetForeignKeys()))
            {
                llaveForanea.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
