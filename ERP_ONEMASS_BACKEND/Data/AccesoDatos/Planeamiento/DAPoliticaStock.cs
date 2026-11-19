using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.03.02 - Cálculo de stock mínimo, máximo y de seguridad.
    // Flujo: se ELABORA (Borrador) con el modelo óptimo aprobado y la clasificación ABC
    // vigente, se ENVÍA a revisión y la Jefatura la APRUEBA (queda Vigente) o la DEVUELVE.
    // Quien elaboró no puede decidir (regla de la tabla: CK_PoliticaStock_Aprobacion).
    //
    // Los métodos de acción devuelven false si la política no existe (el controller
    // responde 404) y lanzan InvalidOperationException si una regla no se cumple (400).
    public class DAPoliticaStock
    {
        private const int TamanoMaximo = 200;
        private const int TamanoPorDefecto = 50;

        private readonly ApplicationDbContext _context;

        public DAPoliticaStock(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        // Devuelve null si el ciclo no existe.
        public async Task<List<PoliticaStockDto>?> ListarPorCicloAsync(int cicloId)
        {
            var existe = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId);

            if (!existe)
            {
                return null;
            }

            var filas = await ConsultaBase(
                    _context.PoliticaStock
                        .AsNoTracking()
                        .Where(p => p.CicloPlaneamientoId == cicloId)
                        .OrderByDescending(p => p.Version))
                .ToListAsync();

            return filas.Select(Mapear).ToList();
        }

        public async Task<PoliticaStockDto?> ObtenerAsync(int id)
        {
            var fila = await ConsultaBase(
                    _context.PoliticaStock
                        .AsNoTracking()
                        .Where(p => p.Id == id))
                .FirstOrDefaultAsync();

            return fila is null ? null : Mapear(fila);
        }

        // Devuelve null si la política no existe.
        public async Task<PaginaResultadoDto<PoliticaStockDetalleDto>?> ListarDetallesAsync(
            int politicaId,
            short? claseId,
            int pagina,
            int tamano)
        {
            var existe = await _context.PoliticaStock
                .AsNoTracking()
                .AnyAsync(p => p.Id == politicaId);

            if (!existe)
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            IQueryable<PoliticaStockDetalle> consulta = _context.PoliticaStockDetalle
                .AsNoTracking()
                .Where(d => d.PoliticaStockId == politicaId);

            if (claseId.HasValue)
            {
                var clase = (ClaseAbc)claseId.Value;
                consulta = consulta.Where(d => d.ClaseAbc == clase);
            }

            var total = await consulta.CountAsync();

            var filas = await consulta
                .OrderBy(d => d.ClaseAbc)
                .ThenBy(d => d.Producto!.SKU)
                .ThenBy(d => d.Almacen!.Nombre)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(d => new DetalleFila
                {
                    Id = d.Id,
                    ProductoSku = d.Producto!.SKU,
                    Producto = d.Producto.Nombre,
                    Almacen = d.Almacen!.Nombre,
                    Clase = d.ClaseAbc,
                    NivelServicioPct = d.NivelServicioPct,
                    ValorZ = d.ValorZ,
                    DemandaMediaDiaria = d.DemandaMediaDiaria,
                    DesviacionDemandaDiaria = d.DesviacionDemandaDiaria,
                    LeadTimeDias = d.LeadTimeDias,
                    DesviacionLeadTimeDias = d.DesviacionLeadTimeDias,
                    StockSeguridad = d.StockSeguridad,
                    StockMinimo = d.StockMinimo,
                    StockMaximo = d.StockMaximo,
                    PuntoReorden = d.PuntoReorden
                })
                .ToListAsync();

            var items = filas.Select(f => new PoliticaStockDetalleDto(
                    f.Id,
                    f.ProductoSku,
                    f.Producto,
                    f.Almacen,
                    (short)f.Clase,
                    f.Clase.ToString(),
                    f.NivelServicioPct,
                    f.ValorZ,
                    f.DemandaMediaDiaria,
                    f.DesviacionDemandaDiaria,
                    f.LeadTimeDias,
                    f.DesviacionLeadTimeDias,
                    f.StockSeguridad,
                    f.StockMinimo,
                    f.StockMaximo,
                    f.PuntoReorden))
                .ToList();

            return new PaginaResultadoDto<PoliticaStockDetalleDto>(items, total, pagina, tamano);
        }

        // ---------------------------------------------------------------
        // ELABORAR (GENERAR)
        // Crea una política en Borrador con una fila por SKU y almacén que tenga
        // demanda pronosticada. La versión suma 1 por cada política del ciclo.
        // ---------------------------------------------------------------

        public async Task<PoliticaStockDto> GenerarAsync(GenerarPoliticaStockDto dto, int? usuarioId)
        {
            ValidarParametros(dto);
            var usuario = await ValidarUsuarioAsync(usuarioId);
            await ValidarCicloAsync(dto.CicloPlaneamientoId);

            // 1. Modelo óptimo aprobado del ciclo (base de demanda)
            var modelo = await _context.ModeloDemanda
                .AsNoTracking()
                .Where(m => m.CicloPlaneamientoId == dto.CicloPlaneamientoId
                            && m.Habilitado
                            && m.EsModeloOptimo
                            && m.EstadoAprobacion == EstadoAprobacionModelo.Aprobado)
                .Select(m => new { m.Id, m.DatasetLogisticoId })
                .FirstOrDefaultAsync();

            if (modelo is null)
            {
                throw new InvalidOperationException(
                    "El ciclo no tiene un modelo óptimo aprobado. Apruebe un modelo en PE.01.02.02 antes de elaborar la política.");
            }

            // 2. Clasificación ABC vigente
            var clases = await _context.ClasificacionAbc
                .AsNoTracking()
                .Where(c => c.CicloPlaneamientoId == dto.CicloPlaneamientoId && c.Vigente)
                .Select(c => new { c.ProductoId, c.Clase })
                .ToDictionaryAsync(c => c.ProductoId, c => c.Clase);

            if (clases.Count == 0)
            {
                throw new InvalidOperationException(
                    "El ciclo no tiene una clasificación ABC vigente. Genérela en PE.01.03.01 antes de elaborar la política.");
            }

            // 3. Demanda media diaria desde el pronóstico del modelo óptimo
            var diasHorizonte = await _context.PronosticoDemanda
                .AsNoTracking()
                .Where(p => p.ModeloDemandaId == modelo.Id)
                .Select(p => p.Fecha)
                .Distinct()
                .CountAsync();

            if (diasHorizonte == 0)
            {
                throw new InvalidOperationException("El modelo óptimo no tiene pronósticos de demanda.");
            }

            var pronosticos = await _context.PronosticoDemanda
                .AsNoTracking()
                .Where(p => p.ModeloDemandaId == modelo.Id)
                .GroupBy(p => new { p.ProductoId, p.AlmacenId })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.AlmacenId,
                    Suma = g.Sum(x => x.DemandaPronosticada)
                })
                .ToListAsync();

            // 4. Variabilidad de la demanda desde las ventas históricas del dataset del modelo.
            //    Los días sin venta cuentan como cero (se divide entre todos los días del período).
            var ventana = await _context.DatasetLogistico
                .AsNoTracking()
                .Where(d => d.Id == modelo.DatasetLogisticoId)
                .Select(d => new { d.VentanaDesde, d.VentanaHasta })
                .FirstAsync();

            var hasta = ventana.VentanaHasta.Date;
            var desde = hasta.AddDays(-(dto.DiasHistoricoDemanda - 1));

            if (desde < ventana.VentanaDesde.Date)
            {
                desde = ventana.VentanaDesde.Date;
            }

            var diasHistorico = (hasta - desde).Days + 1;

            if (diasHistorico < 2)
            {
                throw new InvalidOperationException(
                    "La ventana del dataset es demasiado corta para medir la variabilidad de la demanda.");
            }

            var historico = await _context.FactVentaDiaria
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == modelo.DatasetLogisticoId
                            && f.Fecha!.Fecha >= desde
                            && f.Fecha!.Fecha <= hasta)
                .GroupBy(f => new { f.ProductoId, f.AlmacenId })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.AlmacenId,
                    Suma = g.Sum(x => (double)x.UnidadesVendidas),
                    SumaCuadrados = g.Sum(x => (double)x.UnidadesVendidas * (double)x.UnidadesVendidas)
                })
                .ToListAsync();

            var historicoPorPar = historico.ToDictionary(h => (h.ProductoId, h.AlmacenId));

            // 5. Lead time por producto desde las listas de precios de proveedor vigentes
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow);

            var plazos = await _context.PrecioProveedorProducto
                .AsNoTracking()
                .Where(p => p.Habilitado
                            && p.PlazoEntregaDias > 0
                            && (p.VigenteHasta == null || p.VigenteHasta >= hoy))
                .Select(p => new { p.ProductoId, p.PlazoEntregaDias })
                .ToListAsync();

            var leadPorProducto = plazos
                .GroupBy(p => p.ProductoId)
                .ToDictionary(
                    g => g.Key,
                    g => CalcularLeadTime(g.Select(x => (double)x.PlazoEntregaDias).ToList(), dto));

            // 6. Cálculo por SKU y almacén
            var niveles = new Dictionary<ClaseAbc, (decimal Nivel, decimal Z)>
            {
                [ClaseAbc.A] = (dto.NivelServicioA, CalcularZ(dto.NivelServicioA)),
                [ClaseAbc.B] = (dto.NivelServicioB, CalcularZ(dto.NivelServicioB)),
                [ClaseAbc.C] = (dto.NivelServicioC, CalcularZ(dto.NivelServicioC))
            };

            var ahora = DateTime.UtcNow;
            var detalles = new List<PoliticaStockDetalle>(pronosticos.Count);

            foreach (var p in pronosticos)
            {
                var demandaMedia = Math.Round(p.Suma / diasHorizonte, 4);

                // Sin demanda pronosticada no hace falta política para ese SKU y almacén
                if (demandaMedia <= 0)
                {
                    continue;
                }

                // Un SKU sin clasificación no tuvo ventas en el período analizado: se trata como C
                var clase = clases.TryGetValue(p.ProductoId, out var claseEncontrada)
                    ? claseEncontrada
                    : ClaseAbc.C;

                var (nivel, z) = niveles[clase];

                var desviacionDemanda = historicoPorPar.TryGetValue((p.ProductoId, p.AlmacenId), out var h)
                    ? Math.Round(
                        (decimal)DesviacionMuestral(h.Suma, h.SumaCuadrados, diasHistorico), 4)
                    : 0m;

                var (leadTime, desviacionLeadTime) = leadPorProducto.TryGetValue(p.ProductoId, out var lt)
                    ? lt
                    : (dto.LeadTimeDefectoDias, dto.DesviacionLeadTimeDefectoDias);

                leadTime = Math.Round(leadTime, 2);
                desviacionLeadTime = Math.Round(desviacionLeadTime, 2);

                // Stock de seguridad = Z * raíz(LT * σd² + d² * σLT²)
                var varianza =
                    (double)leadTime * Math.Pow((double)desviacionDemanda, 2)
                    + Math.Pow((double)demandaMedia, 2) * Math.Pow((double)desviacionLeadTime, 2);

                var stockSeguridad = ARedondeoSeguro(Math.Ceiling((double)z * Math.Sqrt(varianza)));

                // Mínimo = punto de reorden = demanda durante el lead time + seguridad.
                // Se calcula con los valores ya redondeados para coincidir con la columna
                // calculada PuntoReorden de la base de datos.
                var demandaLeadTime = ARedondeoSeguro((double)Math.Ceiling(demandaMedia * leadTime));
                var stockMinimo = demandaLeadTime + stockSeguridad;
                var stockMaximo = stockMinimo
                    + ARedondeoSeguro((double)Math.Ceiling(demandaMedia * dto.DiasCoberturaReposicion));

                detalles.Add(new PoliticaStockDetalle
                {
                    ProductoId = p.ProductoId,
                    AlmacenId = p.AlmacenId,
                    ClaseAbc = clase,
                    NivelServicioPct = Math.Round(nivel, 2),
                    ValorZ = Math.Round(z, 4),
                    DemandaMediaDiaria = demandaMedia,
                    DesviacionDemandaDiaria = desviacionDemanda,
                    LeadTimeDias = leadTime,
                    DesviacionLeadTimeDias = desviacionLeadTime,
                    StockSeguridad = stockSeguridad,
                    StockMinimo = stockMinimo,
                    StockMaximo = stockMaximo,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuario,
                    Habilitado = true
                });
            }

            if (detalles.Count == 0)
            {
                throw new InvalidOperationException(
                    "El pronóstico del modelo óptimo no tiene demanda positiva; no hay nada que calcular.");
            }

            var ultimaVersion = await _context.PoliticaStock
                .AsNoTracking()
                .Where(p => p.CicloPlaneamientoId == dto.CicloPlaneamientoId)
                .MaxAsync(p => (int?)p.Version) ?? 0;

            var politica = new PoliticaStock
            {
                CicloPlaneamientoId = dto.CicloPlaneamientoId,
                ModeloDemandaId = modelo.Id,
                Version = ultimaVersion + 1,
                Estado = EstadoPoliticaStock.Borrador,
                ElaboradaPorUsuarioId = usuario,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuario,
                Habilitado = true,
                Detalles = detalles
            };

            _context.PoliticaStock.Add(politica);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Dos usuarios crearon la misma versión a la vez (índice único ciclo + versión)
                throw new InvalidOperationException(
                    "No se pudo guardar la política. Verifique los datos e intente nuevamente.");
            }

            return (await ObtenerAsync(politica.Id))!;
        }

        // ---------------------------------------------------------------
        // ENVIAR A REVISIÓN
        // Solo una política en Borrador y con al menos un detalle.
        // ---------------------------------------------------------------

        public async Task<bool> EnviarARevisionAsync(int id, int? usuarioId)
        {
            var politica = await _context.PoliticaStock.FirstOrDefaultAsync(p => p.Id == id);

            if (politica is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);

            if (politica.Estado != EstadoPoliticaStock.Borrador)
            {
                throw new InvalidOperationException("Solo se puede enviar a revisión una política en Borrador.");
            }

            var tieneDetalles = await _context.PoliticaStockDetalle
                .AsNoTracking()
                .AnyAsync(d => d.PoliticaStockId == id);

            if (!tieneDetalles)
            {
                throw new InvalidOperationException("La política no tiene detalles.");
            }

            politica.Estado = EstadoPoliticaStock.EnRevision;
            politica.FechaModificacion = DateTime.UtcNow;
            politica.ModificadoPorUsuarioId = usuario;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // APROBAR
        // Solo una política EnRevisión y por un usuario distinto al que la elaboró.
        // Al aprobar, la política vigente anterior pasa a Reemplazada (la tabla permite
        // una sola Vigente a la vez), todo en una transacción.
        // ---------------------------------------------------------------

        public async Task<bool> AprobarAsync(int id, int? usuarioId, string? comentario)
        {
            var politica = await _context.PoliticaStock.FirstOrDefaultAsync(p => p.Id == id);

            if (politica is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            ValidarPendienteDeDecision(politica, usuario);

            try
            {
                var estrategia = _context.Database.CreateExecutionStrategy();

                await estrategia.ExecuteAsync(async () =>
                {
                    await using var transaccion = await _context.Database.BeginTransactionAsync();

                    var ahora = DateTime.UtcNow;

                    await _context.PoliticaStock
                        .Where(p => p.Estado == EstadoPoliticaStock.Vigente && p.Id != id)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(p => p.Estado, EstadoPoliticaStock.Reemplazada)
                            .SetProperty(p => p.VigenteHasta, (DateTime?)ahora)
                            .SetProperty(p => p.FechaModificacion, (DateTime?)ahora));

                    politica.Estado = EstadoPoliticaStock.Vigente;
                    politica.AprobadaPorUsuarioId = usuario;
                    politica.FechaAprobacion = ahora;
                    politica.ComentarioAprobacion = LimpiarComentario(comentario);
                    politica.VigenteDesde = ahora;
                    politica.FechaModificacion = ahora;
                    politica.ModificadoPorUsuarioId = usuario;

                    await _context.SaveChangesAsync();
                    await transaccion.CommitAsync();
                });
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo aprobar la política. Verifique que no haya sido modificada por otro usuario e intente nuevamente.");
            }

            return true;
        }

        // ---------------------------------------------------------------
        // DEVOLVER
        // Exige un comentario. Igual que en modelos, AprobadaPorUsuarioId y
        // FechaAprobacion guardan quién tomó la decisión y cuándo.
        // ---------------------------------------------------------------

        public async Task<bool> DevolverAsync(int id, int? usuarioId, string? comentario)
        {
            var politica = await _context.PoliticaStock.FirstOrDefaultAsync(p => p.Id == id);

            if (politica is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            ValidarPendienteDeDecision(politica, usuario);

            var comentarioLimpio = LimpiarComentario(comentario);

            if (comentarioLimpio is null)
            {
                throw new InvalidOperationException("Para devolver una política debe indicar el motivo.");
            }

            var ahora = DateTime.UtcNow;

            politica.Estado = EstadoPoliticaStock.Devuelta;
            politica.AprobadaPorUsuarioId = usuario;
            politica.FechaAprobacion = ahora;
            politica.ComentarioAprobacion = comentarioLimpio;
            politica.FechaModificacion = ahora;
            politica.ModificadoPorUsuarioId = usuario;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // CÁLCULO
        // ---------------------------------------------------------------

        // Z de la distribución normal estándar para un nivel de servicio en %.
        private static decimal CalcularZ(decimal nivelServicioPct)
        {
            var probabilidad = (double)nivelServicioPct / 100.0;
            return (decimal)InversaNormal(probabilidad);
        }

        // Inversa de la normal estándar (algoritmo de Acklam, error relativo < 1.15e-9).
        private static double InversaNormal(double p)
        {
            double[] a =
            {
                -3.969683028665376e+01, 2.209460984245205e+02, -2.759285104469687e+02,
                1.383577518672690e+02, -3.066479806614716e+01, 2.506628277459239e+00
            };
            double[] b =
            {
                -5.447609879822406e+01, 1.615858368580409e+02, -1.556989798598866e+02,
                6.680131188771972e+01, -1.328068155288572e+01
            };
            double[] c =
            {
                -7.784894002430293e-03, -3.223964580411365e-01, -2.400758277161838e+00,
                -2.549732539343734e+00, 4.374664141464968e+00, 2.938163982698783e+00
            };
            double[] d =
            {
                7.784695709041462e-03, 3.224671290700398e-01, 2.445134137142996e+00,
                3.754408661907416e+00
            };

            const double pBajo = 0.02425;
            const double pAlto = 1 - pBajo;

            if (p < pBajo)
            {
                var q = Math.Sqrt(-2 * Math.Log(p));
                return (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5])
                    / ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
            }

            if (p <= pAlto)
            {
                var q = p - 0.5;
                var r = q * q;
                return (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q
                    / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
            }

            var qAlto = Math.Sqrt(-2 * Math.Log(1 - p));
            return -(((((c[0] * qAlto + c[1]) * qAlto + c[2]) * qAlto + c[3]) * qAlto + c[4]) * qAlto + c[5])
                / ((((d[0] * qAlto + d[1]) * qAlto + d[2]) * qAlto + d[3]) * qAlto + 1);
        }

        // Desviación estándar muestral a partir de Σx y Σx² sobre n días (días sin venta = 0).
        private static double DesviacionMuestral(double suma, double sumaCuadrados, int n)
        {
            var varianza = (sumaCuadrados - suma * suma / n) / (n - 1);
            return varianza > 0 ? Math.Sqrt(varianza) : 0;
        }

        // Un solo proveedor: se usa la desviación por defecto. Varios: la de sus plazos.
        private static (decimal Media, decimal Desviacion) CalcularLeadTime(
            List<double> plazos,
            GenerarPoliticaStockDto dto)
        {
            var media = plazos.Average();

            if (plazos.Count < 2)
            {
                return ((decimal)media, dto.DesviacionLeadTimeDefectoDias);
            }

            var varianza = plazos.Sum(x => Math.Pow(x - media, 2)) / (plazos.Count - 1);
            var desviacion = Math.Sqrt(varianza);

            return desviacion > 0
                ? ((decimal)media, (decimal)desviacion)
                : ((decimal)media, dto.DesviacionLeadTimeDefectoDias);
        }

        private static int ARedondeoSeguro(double valor)
        {
            if (double.IsNaN(valor) || valor < 0)
            {
                return 0;
            }

            return valor > int.MaxValue / 4 ? int.MaxValue / 4 : (int)valor;
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        private static void ValidarParametros(GenerarPoliticaStockDto dto)
        {
            // Una clase más importante no puede tener menos servicio que una menos importante
            if (dto.NivelServicioA < dto.NivelServicioB || dto.NivelServicioB < dto.NivelServicioC)
            {
                throw new InvalidOperationException(
                    "Los niveles de servicio deben cumplir: clase A ≥ clase B ≥ clase C.");
            }
        }

        private static void ValidarPendienteDeDecision(PoliticaStock politica, int usuarioId)
        {
            if (politica.Estado != EstadoPoliticaStock.EnRevision)
            {
                throw new InvalidOperationException("Solo se puede decidir sobre una política En revisión.");
            }

            if (politica.ElaboradaPorUsuarioId == usuarioId)
            {
                throw new InvalidOperationException(
                    "Quien elaboró la política no puede decidir sobre ella. La decisión debe tomarla otro usuario.");
            }
        }

        private async Task<int> ValidarUsuarioAsync(int? usuarioId)
        {
            if (!usuarioId.HasValue)
            {
                throw new InvalidOperationException("No se pudo identificar al usuario de la sesión.");
            }

            var existe = await _context.Usuario
                .AsNoTracking()
                .AnyAsync(u => u.UsuarioId == usuarioId.Value && u.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException("El usuario no existe o está inhabilitado.");
            }

            return usuarioId.Value;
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

        private static string? LimpiarComentario(string? comentario)
        {
            return string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        }

        private async Task GuardarAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar el cambio. Verifique que la política no haya sido modificada por otro usuario e intente nuevamente.");
            }
        }

        // Los nombres de los estados (enum) se arman en memoria para no depender
        // de cómo EF traduce Enum.ToString() a SQL.
        private static IQueryable<PoliticaFila> ConsultaBase(IQueryable<PoliticaStock> consulta)
        {
            return consulta.Select(p => new PoliticaFila
            {
                Id = p.Id,
                CicloPlaneamientoId = p.CicloPlaneamientoId,
                CicloCodigo = p.CicloPlaneamiento != null ? p.CicloPlaneamiento.Codigo : string.Empty,
                ModeloDemandaId = p.ModeloDemandaId,
                ModeloVersion = p.ModeloDemanda != null ? p.ModeloDemanda.VersionModelo : string.Empty,
                Version = p.Version,
                Estado = p.Estado,
                ElaboradaPorUsuarioId = p.ElaboradaPorUsuarioId,
                ElaboradaPorNombre = p.ElaboradaPorUsuario != null
                    ? p.ElaboradaPorUsuario.Nombre + " " + p.ElaboradaPorUsuario.Apellidos
                    : string.Empty,
                AprobadaPorUsuarioId = p.AprobadaPorUsuarioId,
                AprobadaPorNombre = p.AprobadaPorUsuario != null
                    ? p.AprobadaPorUsuario.Nombre + " " + p.AprobadaPorUsuario.Apellidos
                    : null,
                FechaAprobacion = p.FechaAprobacion,
                ComentarioAprobacion = p.ComentarioAprobacion,
                VigenteDesde = p.VigenteDesde,
                VigenteHasta = p.VigenteHasta,
                TotalDetalles = p.Detalles.Count(),
                FechaCreacion = p.FechaCreacion
            });
        }

        private static PoliticaStockDto Mapear(PoliticaFila f)
        {
            return new PoliticaStockDto(
                f.Id,
                f.CicloPlaneamientoId,
                f.CicloCodigo,
                f.ModeloDemandaId,
                f.ModeloVersion,
                f.Version,
                (short)f.Estado,
                f.Estado.ToString(),
                f.ElaboradaPorUsuarioId,
                f.ElaboradaPorNombre,
                f.AprobadaPorUsuarioId,
                f.AprobadaPorNombre,
                f.FechaAprobacion,
                f.ComentarioAprobacion,
                f.VigenteDesde,
                f.VigenteHasta,
                f.TotalDetalles,
                f.FechaCreacion);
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

        private sealed class PoliticaFila
        {
            public int Id { get; set; }
            public int CicloPlaneamientoId { get; set; }
            public string CicloCodigo { get; set; } = string.Empty;
            public int ModeloDemandaId { get; set; }
            public string ModeloVersion { get; set; } = string.Empty;
            public int Version { get; set; }
            public EstadoPoliticaStock Estado { get; set; }
            public int ElaboradaPorUsuarioId { get; set; }
            public string ElaboradaPorNombre { get; set; } = string.Empty;
            public int? AprobadaPorUsuarioId { get; set; }
            public string? AprobadaPorNombre { get; set; }
            public DateTime? FechaAprobacion { get; set; }
            public string? ComentarioAprobacion { get; set; }
            public DateTime? VigenteDesde { get; set; }
            public DateTime? VigenteHasta { get; set; }
            public int TotalDetalles { get; set; }
            public DateTime FechaCreacion { get; set; }
        }

        private sealed class DetalleFila
        {
            public long Id { get; set; }
            public string ProductoSku { get; set; } = string.Empty;
            public string Producto { get; set; } = string.Empty;
            public string Almacen { get; set; } = string.Empty;
            public ClaseAbc Clase { get; set; }
            public decimal NivelServicioPct { get; set; }
            public decimal ValorZ { get; set; }
            public decimal DemandaMediaDiaria { get; set; }
            public decimal DesviacionDemandaDiaria { get; set; }
            public decimal LeadTimeDias { get; set; }
            public decimal DesviacionLeadTimeDias { get; set; }
            public int StockSeguridad { get; set; }
            public int StockMinimo { get; set; }
            public int StockMaximo { get; set; }
            public int PuntoReorden { get; set; }
        }
    }
}