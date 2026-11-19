using System.Text.Json;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.02.01 - Entrenamiento de modelos de demanda.
    // El entrenamiento en sí lo hace el pipeline de ML; aquí se registra la corrida
    // y se consultan sus métricas y pronósticos. La selección y la aprobación del
    // modelo óptimo pertenecen a PE.01.02.02.
    public class DAModeloDemanda
    {
        private const int TamanoMaximo = 200;
        private const int TamanoPorDefecto = 50;

        private readonly ApplicationDbContext _context;

        public DAModeloDemanda(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        public async Task<List<ModeloDemandaDto>> ListarAsync(int? cicloId)
        {
            IQueryable<ModeloDemanda> consulta = _context.ModeloDemanda.AsNoTracking();

            if (cicloId.HasValue)
            {
                consulta = consulta.Where(m => m.CicloPlaneamientoId == cicloId.Value);
            }

            var datos = await ConsultaBase(
                    consulta
                        .OrderByDescending(m => m.FechaCreacion)
                        .ThenByDescending(m => m.Id))
                .ToListAsync();

            return datos.Select(Mapear).ToList();
        }

        public async Task<ModeloDemandaDto?> ObtenerPorIdAsync(int id)
        {
            var dato = await ConsultaBase(
                    _context.ModeloDemanda
                        .AsNoTracking()
                        .Where(m => m.Id == id))
                .FirstOrDefaultAsync();

            return dato is null ? null : Mapear(dato);
        }

        public List<AlgoritmoOpcionDto> ListarAlgoritmos()
        {
            return Enum.GetValues<AlgoritmoDemanda>()
                .Select(a => new AlgoritmoOpcionDto(Convert.ToInt16(a), a.ToString()))
                .ToList();
        }

        // Devuelve null si el modelo no existe (el controller responde 404).
        public async Task<PaginaResultadoDto<PronosticoDemandaDto>?> ListarPronosticosAsync(
            int modeloId,
            int pagina,
            int tamano)
        {
            var existe = await _context.ModeloDemanda
                .AsNoTracking()
                .AnyAsync(m => m.Id == modeloId);

            if (!existe)
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            var consulta = _context.PronosticoDemanda
                .AsNoTracking()
                .Where(p => p.ModeloDemandaId == modeloId);

            var total = await consulta.CountAsync();

            var items = await consulta
                .OrderByDescending(p => p.Fecha)
                .ThenBy(p => p.AlmacenId)
                .ThenBy(p => p.ProductoId)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(p => new PronosticoDemandaDto(
                    p.Id,
                    p.Fecha,
                    p.Almacen!.Nombre,
                    p.Producto!.SKU,
                    p.Producto.Nombre,
                    p.DemandaPronosticada,
                    p.LimiteInferior,
                    p.LimiteSuperior))
                .ToListAsync();

            return new PaginaResultadoDto<PronosticoDemandaDto>(items, total, pagina, tamano);
        }

        // ---------------------------------------------------------------
        // REGISTRAR
        // Crea la corrida en estado Entrenando y Propuesto. Las métricas las
        // completa después el pipeline. Lanza InvalidOperationException si hay
        // un error de validación (el controller responde 400).
        // ---------------------------------------------------------------

        public async Task<ModeloDemandaDto> RegistrarAsync(ModeloDemandaGuardarDto dto)
        {
            var version = dto.VersionModelo.Trim();

            if (string.IsNullOrWhiteSpace(version))
            {
                throw new InvalidOperationException("La versión del modelo es obligatoria.");
            }

            var algoritmo = ParsearAlgoritmo(dto.AlgoritmoId);
            var hiperparametros = NormalizarJson(dto.HiperparametrosJson);
            ValidarDivisionTemporal(dto);

            await ValidarCicloAsync(dto.CicloPlaneamientoId);
            await ValidarDatasetAsync(dto);

            var versionDuplicada = await _context.ModeloDemanda
                .AsNoTracking()
                .AnyAsync(m => m.CicloPlaneamientoId == dto.CicloPlaneamientoId
                               && m.VersionModelo == version);

            if (versionDuplicada)
            {
                throw new InvalidOperationException(
                    "Ya existe un modelo con esa versión en el ciclo seleccionado.");
            }

            var modelo = new ModeloDemanda
            {
                CicloPlaneamientoId = dto.CicloPlaneamientoId,
                DatasetLogisticoId = dto.DatasetLogisticoId,
                Algoritmo = algoritmo,
                VersionModelo = version,
                HiperparametrosJson = hiperparametros,
                EntrenamientoDesde = dto.EntrenamientoDesde.Date,
                EntrenamientoHasta = dto.EntrenamientoHasta.Date,
                ValidacionDesde = dto.ValidacionDesde.Date,
                ValidacionHasta = dto.ValidacionHasta.Date,
                EstadoEntrenamiento = EstadoEntrenamientoModelo.Entrenando,
                EsModeloOptimo = false,
                EstadoAprobacion = EstadoAprobacionModelo.Propuesto,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
                // CreadoPorUsuarioId: se llenará cuando exista el login (JWT).
            };

            _context.ModeloDemanda.Add(modelo);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Otro usuario registró la misma versión justo antes (índice único ciclo + versión).
                throw new InvalidOperationException(
                    "No se pudo registrar el modelo. Verifique que la versión no esté repetida e intente nuevamente.");
            }

            return (await ObtenerPorIdAsync(modelo.Id))!;
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        // Los nombres de los estados (enum) se arman en memoria para no depender
        // de cómo EF traduce Enum.ToString() a SQL.
        private static IQueryable<ModeloFila> ConsultaBase(IQueryable<ModeloDemanda> consulta)
        {
            return consulta.Select(m => new ModeloFila
            {
                Id = m.Id,
                CicloPlaneamientoId = m.CicloPlaneamientoId,
                CicloCodigo = m.CicloPlaneamiento != null ? m.CicloPlaneamiento.Codigo : string.Empty,
                DatasetLogisticoId = m.DatasetLogisticoId,
                DatasetVersion = m.DatasetLogistico != null ? m.DatasetLogistico.Version : 0,
                Algoritmo = m.Algoritmo,
                VersionModelo = m.VersionModelo,
                HiperparametrosJson = m.HiperparametrosJson,
                EntrenamientoDesde = m.EntrenamientoDesde,
                EntrenamientoHasta = m.EntrenamientoHasta,
                ValidacionDesde = m.ValidacionDesde,
                ValidacionHasta = m.ValidacionHasta,
                EstadoEntrenamiento = m.EstadoEntrenamiento,
                Mape = m.Mape,
                Wape = m.Wape,
                Sesgo = m.Sesgo,
                RutaArtefacto = m.RutaArtefacto,
                FechaEntrenamiento = m.FechaEntrenamiento,
                EsModeloOptimo = m.EsModeloOptimo,
                EstadoAprobacion = m.EstadoAprobacion,
                Habilitado = m.Habilitado
            });
        }

        private static ModeloDemandaDto Mapear(ModeloFila f)
        {
            return new ModeloDemandaDto(
                f.Id,
                f.CicloPlaneamientoId,
                f.CicloCodigo,
                f.DatasetLogisticoId,
                f.DatasetVersion,
                (short)f.Algoritmo,
                f.Algoritmo.ToString(),
                f.VersionModelo,
                f.HiperparametrosJson,
                f.EntrenamientoDesde,
                f.EntrenamientoHasta,
                f.ValidacionDesde,
                f.ValidacionHasta,
                (short)f.EstadoEntrenamiento,
                f.EstadoEntrenamiento.ToString(),
                f.Mape,
                f.Wape,
                f.Sesgo,
                f.RutaArtefacto,
                f.FechaEntrenamiento,
                f.EsModeloOptimo,
                (short)f.EstadoAprobacion,
                f.EstadoAprobacion.ToString(),
                f.Habilitado);
        }

        private static AlgoritmoDemanda ParsearAlgoritmo(short algoritmoId)
        {
            var algoritmo = (AlgoritmoDemanda)algoritmoId;

            if (!Enum.IsDefined(typeof(AlgoritmoDemanda), algoritmo))
            {
                throw new InvalidOperationException("El algoritmo seleccionado no es válido.");
            }

            return algoritmo;
        }

        // Vacío = "{}". Si viene texto, debe ser un JSON válido.
        private static string NormalizarJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return "{}";
            }

            try
            {
                using var documento = JsonDocument.Parse(json);
                return json.Trim();
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("Los hiperparámetros deben ser un JSON válido.");
            }
        }

        // Misma regla que el CHECK de la base de datos (CK_ModeloDemanda_DivisionTemporal).
        private static void ValidarDivisionTemporal(ModeloDemandaGuardarDto dto)
        {
            var entrenamientoDesde = dto.EntrenamientoDesde.Date;
            var entrenamientoHasta = dto.EntrenamientoHasta.Date;
            var validacionDesde = dto.ValidacionDesde.Date;
            var validacionHasta = dto.ValidacionHasta.Date;

            if (entrenamientoDesde >= entrenamientoHasta)
            {
                throw new InvalidOperationException(
                    "En el entrenamiento, la fecha desde debe ser anterior a la fecha hasta.");
            }

            if (entrenamientoHasta >= validacionDesde)
            {
                throw new InvalidOperationException(
                    "La validación debe empezar después de que termine el entrenamiento.");
            }

            if (validacionDesde >= validacionHasta)
            {
                throw new InvalidOperationException(
                    "En la validación, la fecha desde debe ser anterior a la fecha hasta.");
            }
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

        // El dataset debe ser del ciclo, y las ventanas del modelo deben caer
        // dentro de la ventana histórica del dataset (de ahí salen los datos).
        private async Task ValidarDatasetAsync(ModeloDemandaGuardarDto dto)
        {
            var dataset = await _context.DatasetLogistico
                .AsNoTracking()
                .Where(d => d.Id == dto.DatasetLogisticoId)
                .Select(d => new { d.CicloPlaneamientoId, d.VentanaDesde, d.VentanaHasta, d.Habilitado })
                .FirstOrDefaultAsync();

            if (dataset is null || !dataset.Habilitado)
            {
                throw new InvalidOperationException(
                    "El dataset logístico no existe o está inhabilitado.");
            }

            if (dataset.CicloPlaneamientoId != dto.CicloPlaneamientoId)
            {
                throw new InvalidOperationException(
                    "El dataset seleccionado no pertenece al ciclo indicado.");
            }

            if (dto.EntrenamientoDesde.Date < dataset.VentanaDesde.Date
                || dto.ValidacionHasta.Date > dataset.VentanaHasta.Date)
            {
                throw new InvalidOperationException(
                    "Las ventanas de entrenamiento y validación deben estar dentro de la ventana del dataset ("
                    + dataset.VentanaDesde.ToString("dd/MM/yyyy") + " - "
                    + dataset.VentanaHasta.ToString("dd/MM/yyyy") + ").");
            }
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

        private sealed class ModeloFila
        {
            public int Id { get; set; }
            public int CicloPlaneamientoId { get; set; }
            public string CicloCodigo { get; set; } = string.Empty;
            public int DatasetLogisticoId { get; set; }
            public int DatasetVersion { get; set; }
            public AlgoritmoDemanda Algoritmo { get; set; }
            public string VersionModelo { get; set; } = string.Empty;
            public string HiperparametrosJson { get; set; } = "{}";
            public DateTime EntrenamientoDesde { get; set; }
            public DateTime EntrenamientoHasta { get; set; }
            public DateTime ValidacionDesde { get; set; }
            public DateTime ValidacionHasta { get; set; }
            public EstadoEntrenamientoModelo EstadoEntrenamiento { get; set; }
            public decimal? Mape { get; set; }
            public decimal? Wape { get; set; }
            public decimal? Sesgo { get; set; }
            public string? RutaArtefacto { get; set; }
            public DateTime? FechaEntrenamiento { get; set; }
            public bool EsModeloOptimo { get; set; }
            public EstadoAprobacionModelo EstadoAprobacion { get; set; }
            public bool Habilitado { get; set; }
        }
    }
}