using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.03.01 - Clasificación ABC y análisis de rotación de SKU.
    // Toma el dataset publicado más reciente del ciclo, agrega ventas y stock del
    // período analizado y deja una fila por SKU en ClasificacionAbc.
    //
    // Los métodos lanzan InvalidOperationException si una regla no se cumple (400)
    // y devuelven null si el ciclo no existe (404).
    public class DAClasificacionAbc
    {
        private const int TamanoMaximo = 200;
        private const int TamanoPorDefecto = 50;

        // Límites de las columnas decimal(10,4) y decimal(10,2)
        private const decimal RotacionMaxima = 999999.9999m;
        private const decimal DiasInventarioMaximo = 99999999.99m;

        private readonly ApplicationDbContext _context;

        public DAClasificacionAbc(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        public List<CriterioAbcOpcionDto> ListarCriterios()
        {
            // Margen no se ofrece: FactVentaDiaria no tiene costo.
            return new List<CriterioAbcOpcionDto>
            {
                new((short)CriterioClasificacionAbc.ValorVentas, "Valor de ventas"),
                new((short)CriterioClasificacionAbc.Volumen, "Volumen (unidades)")
            };
        }

        // Devuelve null si el ciclo no existe.
        public async Task<PaginaResultadoDto<ClasificacionAbcDto>?> ListarAsync(
            int cicloId,
            short? claseId,
            bool? soloBajaRotacion,
            int pagina,
            int tamano)
        {
            if (!await ExisteCicloAsync(cicloId))
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            IQueryable<ClasificacionAbc> consulta = _context.ClasificacionAbc
                .AsNoTracking()
                .Where(c => c.CicloPlaneamientoId == cicloId);

            if (claseId.HasValue)
            {
                var clase = (ClaseAbc)claseId.Value;
                consulta = consulta.Where(c => c.Clase == clase);
            }

            if (soloBajaRotacion == true)
            {
                consulta = consulta.Where(c => c.EsBajaRotacion);
            }

            var total = await consulta.CountAsync();

            var filas = await consulta
                .OrderByDescending(c => c.ValorBase)
                .ThenBy(c => c.Producto!.SKU)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(c => new ClasificacionFila
                {
                    Id = c.Id,
                    ProductoId = c.ProductoId,
                    ProductoSku = c.Producto!.SKU,
                    Producto = c.Producto.Nombre,
                    Categoria = c.Producto.CategoriaProducto != null
                        ? c.Producto.CategoriaProducto.Nombre
                        : string.Empty,
                    ValorBase = c.ValorBase,
                    ParticipacionPct = c.ParticipacionPct,
                    ParticipacionAcumuladaPct = c.ParticipacionAcumuladaPct,
                    Clase = c.Clase,
                    Rotacion = c.Rotacion,
                    DiasInventario = c.DiasInventario,
                    EsBajaRotacion = c.EsBajaRotacion,
                    Vigente = c.Vigente
                })
                .ToListAsync();

            var items = filas.Select(Mapear).ToList();
            return new PaginaResultadoDto<ClasificacionAbcDto>(items, total, pagina, tamano);
        }

        // Devuelve null si el ciclo no existe. Si aún no se generó, todo viene en cero.
        public async Task<ClasificacionAbcResumenDto?> ObtenerResumenAsync(int cicloId)
        {
            if (!await ExisteCicloAsync(cicloId))
            {
                return null;
            }

            var filas = await _context.ClasificacionAbc
                .AsNoTracking()
                .Where(c => c.CicloPlaneamientoId == cicloId)
                .Select(c => new
                {
                    c.Clase,
                    c.ValorBase,
                    c.EsBajaRotacion,
                    c.Criterio,
                    c.MesesAnalisis,
                    c.UmbralA,
                    c.UmbralB,
                    c.FechaCreacion,
                    c.Vigente
                })
                .ToListAsync();

            if (filas.Count == 0)
            {
                return new ClasificacionAbcResumenDto(
                    0, 0, 0, 0, 0, 0m, 0, string.Empty, 0, 0m, 0m, null, false);
            }

            var primera = filas[0];

            return new ClasificacionAbcResumenDto(
                filas.Count,
                filas.Count(f => f.Clase == ClaseAbc.A),
                filas.Count(f => f.Clase == ClaseAbc.B),
                filas.Count(f => f.Clase == ClaseAbc.C),
                filas.Count(f => f.EsBajaRotacion),
                filas.Sum(f => f.ValorBase),
                (short)primera.Criterio,
                NombreCriterio(primera.Criterio),
                primera.MesesAnalisis,
                primera.UmbralA,
                primera.UmbralB,
                filas.Max(f => f.FechaCreacion),
                filas.Any(f => f.Vigente));
        }

        // ---------------------------------------------------------------
        // GENERAR
        // Reemplaza la clasificación del ciclo (índice único ciclo + producto) y
        // deja las de otros ciclos como no vigentes, todo en una transacción.
        // ---------------------------------------------------------------

        public async Task<ClasificacionAbcResumenDto> GenerarAsync(
            GenerarClasificacionAbcDto dto,
            int? usuarioId)
        {
            var criterio = ValidarParametros(dto);
            await ValidarCicloAsync(dto.CicloPlaneamientoId);

            var dataset = await _context.DatasetLogistico
                .AsNoTracking()
                .Where(d => d.CicloPlaneamientoId == dto.CicloPlaneamientoId
                            && d.Habilitado
                            && d.Estado == EstadoDatasetLogistico.Publicado)
                .OrderByDescending(d => d.Version)
                .Select(d => new { d.Id, d.VentanaDesde, d.VentanaHasta })
                .FirstOrDefaultAsync();

            if (dataset is null)
            {
                throw new InvalidOperationException(
                    "El ciclo no tiene un dataset logístico publicado. Publique un dataset antes de clasificar.");
            }

            // Período: últimos N meses de la ventana del dataset
            var hasta = dataset.VentanaHasta.Date;
            var desde = hasta.AddMonths(-dto.MesesAnalisis).AddDays(1);

            if (desde < dataset.VentanaDesde.Date)
            {
                desde = dataset.VentanaDesde.Date;
            }

            var diasPeriodo = (hasta - desde).Days + 1;

            var ventas = await _context.FactVentaDiaria
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == dataset.Id
                            && f.Fecha!.Fecha >= desde
                            && f.Fecha!.Fecha <= hasta)
                .GroupBy(f => f.ProductoId)
                .Select(g => new
                {
                    ProductoId = g.Key,
                    Unidades = g.Sum(x => x.UnidadesVendidas),
                    Valor = g.Sum(x => x.VentaNeta)
                })
                .ToListAsync();

            if (ventas.Count == 0)
            {
                throw new InvalidOperationException(
                    "El dataset no tiene ventas en el período analizado.");
            }

            var consultaStock = _context.FactStockDiario
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == dataset.Id
                            && f.Fecha!.Fecha >= desde
                            && f.Fecha!.Fecha <= hasta);

            var diasConStock = await consultaStock
                .Select(f => f.FechaId)
                .Distinct()
                .CountAsync();

            var stock = await consultaStock
                .GroupBy(f => f.ProductoId)
                .Select(g => new { ProductoId = g.Key, Suma = g.Sum(x => x.StockCierre) })
                .ToListAsync();

            // Une ventas y stock por producto (un SKU con stock y sin ventas rota 0 veces)
            var acumulado = new Dictionary<int, Acumulador>();

            foreach (var v in ventas)
            {
                acumulado[v.ProductoId] = new Acumulador
                {
                    ProductoId = v.ProductoId,
                    Unidades = v.Unidades,
                    Valor = v.Valor
                };
            }

            foreach (var s in stock)
            {
                if (!acumulado.TryGetValue(s.ProductoId, out var fila))
                {
                    fila = new Acumulador { ProductoId = s.ProductoId };
                    acumulado[s.ProductoId] = fila;
                }

                fila.SumaStock = s.Suma;
            }

            foreach (var fila in acumulado.Values)
            {
                fila.ValorBase = criterio == CriterioClasificacionAbc.ValorVentas
                    ? fila.Valor
                    : fila.Unidades;
            }

            var ordenados = acumulado.Values
                .OrderByDescending(f => f.ValorBase)
                .ThenBy(f => f.ProductoId)
                .ToList();

            var totalBase = ordenados.Sum(f => f.ValorBase);

            if (totalBase <= 0)
            {
                throw new InvalidOperationException(
                    "Las ventas del período suman cero; no se puede clasificar.");
            }

            var ahora = DateTime.UtcNow;
            var nuevos = new List<ClasificacionAbc>(ordenados.Count);
            var acumuladaAnterior = 0m;

            foreach (var f in ordenados)
            {
                var participacion = Math.Round(f.ValorBase / totalBase * 100m, 4);
                var acumulada = Math.Min(100m, Math.Round(acumuladaAnterior + participacion, 4));

                // Se clasifica con lo acumulado ANTES de este SKU:
                // así un SKU que solo ya pasa el umbral A sigue siendo A.
                var clase = acumuladaAnterior < dto.UmbralA
                    ? ClaseAbc.A
                    : acumuladaAnterior < dto.UmbralB
                        ? ClaseAbc.B
                        : ClaseAbc.C;

                var (rotacion, dias, baja) = CalcularRotacion(
                    f.Unidades, f.SumaStock, diasConStock, diasPeriodo, dto.DiasBajaRotacion);

                nuevos.Add(new ClasificacionAbc
                {
                    CicloPlaneamientoId = dto.CicloPlaneamientoId,
                    ProductoId = f.ProductoId,
                    Criterio = criterio,
                    MesesAnalisis = dto.MesesAnalisis,
                    UmbralA = dto.UmbralA,
                    UmbralB = dto.UmbralB,
                    ValorBase = Math.Round(f.ValorBase, 2),
                    ParticipacionPct = participacion,
                    ParticipacionAcumuladaPct = acumulada,
                    Clase = clase,
                    Rotacion = rotacion,
                    DiasInventario = dias,
                    EsBajaRotacion = baja,
                    Vigente = true,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true
                });

                acumuladaAnterior = acumulada;
            }

            try
            {
                var estrategia = _context.Database.CreateExecutionStrategy();

                await estrategia.ExecuteAsync(async () =>
                {
                    await using var transaccion = await _context.Database.BeginTransactionAsync();

                    await _context.ClasificacionAbc
                        .Where(c => c.CicloPlaneamientoId == dto.CicloPlaneamientoId)
                        .ExecuteDeleteAsync();

                    await _context.ClasificacionAbc
                        .Where(c => c.Vigente)
                        .ExecuteUpdateAsync(s => s.SetProperty(c => c.Vigente, false));

                    _context.ClasificacionAbc.AddRange(nuevos);
                    await _context.SaveChangesAsync();

                    await transaccion.CommitAsync();
                });
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar la clasificación. Intente nuevamente.");
            }

            return (await ObtenerResumenAsync(dto.CicloPlaneamientoId))!;
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        // Rotación = unidades vendidas / stock promedio del período.
        // Sin inventario (stock promedio 0) no hay evidencia de baja rotación: todo en 0.
        private static (decimal Rotacion, decimal Dias, bool Baja) CalcularRotacion(
            decimal unidades,
            decimal sumaStock,
            int diasConStock,
            int diasPeriodo,
            int diasBajaRotacion)
        {
            if (diasConStock <= 0)
            {
                return (0m, 0m, false);
            }

            var stockPromedio = sumaStock / diasConStock;

            if (stockPromedio <= 0)
            {
                return (0m, 0m, false);
            }

            var rotacion = unidades / stockPromedio;
            var dias = rotacion > 0 ? diasPeriodo / rotacion : DiasInventarioMaximo;

            rotacion = Math.Min(Math.Round(rotacion, 4), RotacionMaxima);
            dias = Math.Min(Math.Round(dias, 2), DiasInventarioMaximo);

            return (rotacion, dias, dias > diasBajaRotacion);
        }

        private static CriterioClasificacionAbc ValidarParametros(GenerarClasificacionAbcDto dto)
        {
            var criterio = (CriterioClasificacionAbc)dto.CriterioId;

            if (!Enum.IsDefined(typeof(CriterioClasificacionAbc), criterio))
            {
                throw new InvalidOperationException("El criterio de clasificación no es válido.");
            }

            if (criterio == CriterioClasificacionAbc.Margen)
            {
                throw new InvalidOperationException(
                    "El criterio Margen todavía no está disponible: las ventas consolidadas no incluyen costo.");
            }

            // Misma regla que el CHECK de la base (CK_ClasificacionAbc_Umbrales)
            if (dto.UmbralA <= 0 || dto.UmbralA >= dto.UmbralB || dto.UmbralB > 100)
            {
                throw new InvalidOperationException(
                    "Los umbrales deben cumplir: 0 < umbral A < umbral B ≤ 100.");
            }

            return criterio;
        }

        private async Task ValidarCicloAsync(int cicloId)
        {
            var existe = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId && c.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException(
                    "El ciclo de planeamiento no existe o está inhabilitado.");
            }
        }

        private Task<bool> ExisteCicloAsync(int cicloId)
        {
            return _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId);
        }

        private static string NombreCriterio(CriterioClasificacionAbc criterio)
        {
            return criterio switch
            {
                CriterioClasificacionAbc.ValorVentas => "Valor de ventas",
                CriterioClasificacionAbc.Margen => "Margen",
                CriterioClasificacionAbc.Volumen => "Volumen (unidades)",
                _ => criterio.ToString()
            };
        }

        private static ClasificacionAbcDto Mapear(ClasificacionFila f)
        {
            return new ClasificacionAbcDto(
                f.Id,
                f.ProductoId,
                f.ProductoSku,
                f.Producto,
                f.Categoria,
                f.ValorBase,
                f.ParticipacionPct,
                f.ParticipacionAcumuladaPct,
                (short)f.Clase,
                f.Clase.ToString(),
                f.Rotacion,
                f.DiasInventario,
                f.EsBajaRotacion,
                f.Vigente);
        }

        private static (int Pagina, int Tamano) Normalizar(int pagina, int tamano)
        {
            if (pagina < 1)
            {
                pagina = 1;
            }

            if (tamano < 1)
            {
                tamano = TamanoPorDefecto;
            }

            if (tamano > TamanoMaximo)
            {
                tamano = TamanoMaximo;
            }

            return (pagina, tamano);
        }

        private sealed class Acumulador
        {
            public int ProductoId { get; set; }
            public decimal Unidades { get; set; }
            public decimal Valor { get; set; }
            public decimal SumaStock { get; set; }
            public decimal ValorBase { get; set; }
        }

        private sealed class ClasificacionFila
        {
            public int Id { get; set; }
            public int ProductoId { get; set; }
            public string ProductoSku { get; set; } = string.Empty;
            public string Producto { get; set; } = string.Empty;
            public string Categoria { get; set; } = string.Empty;
            public decimal ValorBase { get; set; }
            public decimal ParticipacionPct { get; set; }
            public decimal ParticipacionAcumuladaPct { get; set; }
            public ClaseAbc Clase { get; set; }
            public decimal Rotacion { get; set; }
            public decimal DiasInventario { get; set; }
            public bool EsBajaRotacion { get; set; }
            public bool Vigente { get; set; }
        }
    }
}