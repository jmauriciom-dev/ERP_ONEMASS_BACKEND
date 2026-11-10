using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ActivosFijosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ActivosFijosController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================================
        // 1. LISTAR ACTIVOS FIJOS Y CLASES DE ACTIVO
        // GET: api/activosfijos
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> ObtenerActivosFijos()
        {
            await AsegurarClasesActivoBaseAsync();

            var activos = await _context.Set<ActivoFijo>()
                .Include(a => a.ClaseActivo)
                .Include(a => a.Almacen)
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            return Ok(activos.Select(a => new
            {
                id = a.Id,
                codigoPatrimonial = a.CodigoPatrimonial,
                nombre = a.Nombre,
                marca = a.Marca,
                modelo = a.Modelo,
                numeroSerie = a.NumeroSerie,
                claseActivo = a.ClaseActivo?.Nombre ?? "General",
                vidaUtilMeses = a.ClaseActivo?.VidaUtilMeses ?? 60,
                tasaAnual = a.ClaseActivo?.PorcentajeDepreciacionAnual ?? 20m,
                documentoOrigen = a.DocumentoOrigen,
                sedeUbicacion = a.Almacen?.Nombre ?? "CEDI Principal",
                areaUbicacion = a.AreaUbicacion,
                custodio = a.CustodioResponsable,
                fechaAdquisicion = a.FechaAdquisicion.ToString("yyyy-MM-dd"),
                fechaCapitalizacion = a.FechaCapitalizacion?.ToString("yyyy-MM-dd"),
                valorAdquisicion = a.ValorAdquisicion,
                valorResidual = a.ValorResidual,
                depreciacionAcumulada = a.DepreciacionAcumulada,
                valorNetoLibros = a.ValorNetoLibros,
                estado = a.Estado
            }));
        }

        // =========================================================================
        // 2. CONSULTAR RECEPCIONES CANDIDATAS A CAPITALIZACIÓN (Puente con Jhonatan)
        // GET: api/activosfijos/candidatos-recepcion
        // =========================================================================
        [HttpGet("candidatos-recepcion")]
        public async Task<IActionResult> ObtenerCandidatosCapitalizacion()
        {
            // Busca recepciones conformes marcadas por Jhonatan como candidatas a capitalización
            var recepciones = await _context.Set<Recepcion>()
                .Include(r => r.Detalles)
                    .ThenInclude(d => d.Producto)
                .Where(r => (r.Observaciones != null && (r.Observaciones.ToUpper().Contains("CAPITAL") || r.Observaciones.ToUpper().Contains("ACTIVO")))
                         || r.Detalles.Any(d => d.Observacion != null && (d.Observacion.ToUpper().Contains("CAPITAL") || d.Observacion.ToUpper().Contains("ACTIVO"))))
                .OrderByDescending(r => r.FechaLlegada)
                .ToListAsync();

            var resultado = recepciones.SelectMany(r => r.Detalles.Select(d => new
            {
                recepcionId = r.Id,
                numeroRecepcion = r.Numero,
                ordenCompraId = r.OrdenCompraId,
                fechaRecepcion = r.FechaLlegada.ToString("yyyy-MM-dd"),
                descripcionBien = d.Producto?.Nombre ?? "Bien Capitalizable",
                cantidadAceptada = d.CantidadAceptada ?? d.CantidadContada ?? d.CantidadOC,
                valorUnitario = d.PrecioUnitarioOC,
                observacionRecepcion = d.Observacion ?? r.Observaciones ?? "Candidato a Activo Fijo"
            }));

            return Ok(resultado);
        }

        // =========================================================================
        // 3. ALTA DE FICHA DE ACTIVO FIJO (Nace post-recepción, separado de Producto)
        // POST: api/activosfijos/alta
        // =========================================================================
        [HttpPost("alta")]
        public async Task<IActionResult> RegistrarAltaActivo([FromBody] AltaActivoFijoDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Nombre) || dto.ValorAdquisicion <= 0)
                return BadRequest(new { mensaje = "El nombre y un valor de adquisición mayor a 0 son obligatorios." });

            await AsegurarClasesActivoBaseAsync();

            var clase = await _context.Set<ClaseActivo>().FirstOrDefaultAsync(c => c.Id == dto.ClaseActivoId)
                        ?? await _context.Set<ClaseActivo>().FirstOrDefaultAsync();

            var almacen = await _context.Set<Almacen>().FirstOrDefaultAsync(a => a.Id == dto.AlmacenId)
                          ?? await _context.Set<Almacen>().FirstOrDefaultAsync();

            if (clase == null || almacen == null)
                return BadRequest(new { mensaje = "Falta configurar Clase de Activo o Almacén base." });

            int correlativo = await _context.Set<ActivoFijo>().CountAsync() + 1;
            string codigoPatrimonial = $"AF-{DateTime.Now:yyyy}-{correlativo:D4}";

            var nuevoActivo = new ActivoFijo
            {
                CodigoPatrimonial = codigoPatrimonial,
                Nombre = dto.Nombre.Trim(),
                Descripcion = dto.Descripcion ?? "Alta desde recepción validada",
                Marca = dto.Marca ?? "GENÉRICO",
                Modelo = dto.Modelo ?? "S/M",
                NumeroSerie = string.IsNullOrWhiteSpace(dto.NumeroSerie) ? $"SN-{Random.Shared.Next(100000, 999999)}" : dto.NumeroSerie.Trim().ToUpper(),
                ClaseActivoId = clase.Id,
                OrdenCompraId = dto.OrdenCompraId,
                RecepcionId = dto.RecepcionId,
                DocumentoOrigen = string.IsNullOrWhiteSpace(dto.DocumentoOrigen) ? "OC-DIRECTA" : dto.DocumentoOrigen.Trim().ToUpper(),
                AlmacenId = almacen.Id,
                CentroCostoId = dto.CentroCostoId,
                CustodioResponsable = string.IsNullOrWhiteSpace(dto.CustodioResponsable) ? "Jefe de Tienda / Operaciones" : dto.CustodioResponsable.Trim(),
                AreaUbicacion = string.IsNullOrWhiteSpace(dto.AreaUbicacion) ? "Operaciones Tienda" : dto.AreaUbicacion.Trim(),
                FechaAdquisicion = DateTime.Now,
                ValorAdquisicion = dto.ValorAdquisicion,
                ValorResidual = dto.ValorResidual,
                DepreciacionAcumulada = 0m,
                ValorNetoLibros = dto.ValorAdquisicion,
                Estado = "PENDIENTE_CAPITALIZAR",
                Activo = true
            };

            _context.Set<ActivoFijo>().Add(nuevoActivo);
            await _context.SaveChangesAsync();

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = nuevoActivo.Id,
                TipoMovimiento = "ALTA",
                FechaMovimiento = DateTime.Now,
                AlmacenDestinoId = almacen.Id,
                CustodioDestino = nuevoActivo.CustodioResponsable,
                MotivoObservacion = $"Alta patrimonial desde {nuevoActivo.DocumentoOrigen}",
                DocumentoSustento = nuevoActivo.CodigoPatrimonial
            });
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = $"Ficha de Activo Fijo {codigoPatrimonial} creada correctamente en estado PENDIENTE_CAPITALIZAR.",
                activoId = nuevoActivo.Id,
                codigoPatrimonial = nuevoActivo.CodigoPatrimonial
            });
        }

        // =========================================================================
        // 4. CAPITALIZAR ACTIVO FIJO (Activación financiera e inicio de vida útil)
        // POST: api/activosfijos/{id}/capitalizar
        // =========================================================================
        [HttpPost("{id}/capitalizar")]
        public async Task<IActionResult> CapitalizarActivo(int id, [FromBody] CapitalizarActivoDto? dto)
        {
            var activo = await _context.Set<ActivoFijo>().FirstOrDefaultAsync(a => a.Id == id);
            if (activo == null)
                return NotFound(new { mensaje = "No se encontró el activo fijo." });

            if (activo.Estado == "DADO_DE_BAJA")
                return BadRequest(new { mensaje = "No se puede capitalizar un activo dado de baja." });

            if (dto != null && dto.CostosAdicionalesCapitalizables > 0)
            {
                activo.ValorAdquisicion += dto.CostosAdicionalesCapitalizables;
                activo.ValorNetoLibros = activo.ValorAdquisicion - activo.DepreciacionAcumulada;
            }

            activo.FechaCapitalizacion = DateTime.Now;
            activo.Estado = "ACTIVO";

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = "CAPITALIZACION",
                FechaMovimiento = DateTime.Now,
                AlmacenDestinoId = activo.AlmacenId,
                CustodioDestino = activo.CustodioResponsable,
                MotivoObservacion = $"Activo capitalizado por S/ {activo.ValorAdquisicion:N2}. Inicia cómputo de depreciación.",
                DocumentoSustento = dto?.DocumentoComprobante ?? activo.DocumentoOrigen
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = $"Activo {activo.CodigoPatrimonial} CAPITALIZADO y ACTIVO.",
                valorCapitalizado = activo.ValorAdquisicion,
                fechaCapitalizacion = activo.FechaCapitalizacion
            });
        }

        // =========================================================================
        // 5. TRANSFERENCIA DE UBICACIÓN Y CUSTODIO
        // POST: api/activosfijos/{id}/transferir
        // =========================================================================
        [HttpPost("{id}/transferir")]
        public async Task<IActionResult> TransferirActivo(int id, [FromBody] TransferenciaActivoDto dto)
        {
            var activo = await _context.Set<ActivoFijo>().FirstOrDefaultAsync(a => a.Id == id);
            if (activo == null)
                return NotFound(new { mensaje = "No se encontró el activo fijo." });

            if (activo.Estado == "DADO_DE_BAJA")
                return BadRequest(new { mensaje = "No se puede transferir un activo que ya fue dado de baja." });

            int almacenAnterior = activo.AlmacenId;
            string custodioAnterior = activo.CustodioResponsable;

            if (dto.NuevoAlmacenId.HasValue && dto.NuevoAlmacenId.Value > 0)
                activo.AlmacenId = dto.NuevoAlmacenId.Value;

            if (!string.IsNullOrWhiteSpace(dto.NuevoCustodio))
                activo.CustodioResponsable = dto.NuevoCustodio.Trim();

            if (!string.IsNullOrWhiteSpace(dto.NuevaAreaUbicacion))
                activo.AreaUbicacion = dto.NuevaAreaUbicacion.Trim();

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = "TRANSFERENCIA",
                FechaMovimiento = DateTime.Now,
                AlmacenOrigenId = almacenAnterior,
                AlmacenDestinoId = activo.AlmacenId,
                CustodioOrigen = custodioAnterior,
                CustodioDestino = activo.CustodioResponsable,
                MotivoObservacion = string.IsNullOrWhiteSpace(dto.Motivo) ? "Reasignación operativa de custodio/sede" : dto.Motivo,
                DocumentoSustento = $"ACTA-TR-{DateTime.Now:yyyyMMdd}"
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = $"Transferencia registrada para {activo.CodigoPatrimonial}. Nuevo custodio: {activo.CustodioResponsable}."
            });
        }

        // =========================================================================
        // 6. CÁLCULO DE DEPRECIACIÓN MENSUAL (Línea Recta)
        // POST: api/activosfijos/calcular-depreciacion
        // =========================================================================
        [HttpPost("calcular-depreciacion")]
        public async Task<IActionResult> CalcularDepreciacionMensual([FromBody] CalculoDepreciacionDto dto)
        {
            int anio = dto?.Anio > 2000 ? dto.Anio : DateTime.Now.Year;
            int mes = dto?.Mes is >= 1 and <= 12 ? dto.Mes : DateTime.Now.Month;
            string periodo = $"{anio}-{mes:D2}";

            var activosDepreciables = await _context.Set<ActivoFijo>()
                .Include(a => a.ClaseActivo)
                .Where(a => a.Estado == "ACTIVO" && a.Activo && a.ValorNetoLibros > a.ValorResidual)
                .ToListAsync();

            if (!activosDepreciables.Any())
                return BadRequest(new { mensaje = "No hay activos en estado ACTIVO pendientes de depreciar." });

            var registrosGenerados = new List<DepreciacionActivo>();

            foreach (var activo in activosDepreciables)
            {
                bool yaDepreciadoEnPeriodo = await _context.Set<DepreciacionActivo>()
                    .AnyAsync(d => d.ActivoFijoId == activo.Id && d.Periodo == periodo);

                if (yaDepreciadoEnPeriodo) continue;

                int vidaUtilMeses = activo.ClaseActivo?.VidaUtilMeses > 0 ? activo.ClaseActivo.VidaUtilMeses : 60;
                decimal baseDepreciable = Math.Max(0, activo.ValorAdquisicion - activo.ValorResidual);
                decimal cuotaMensual = Math.Round(baseDepreciable / vidaUtilMeses, 2);

                decimal maximoDepreciableRestante = activo.ValorNetoLibros - activo.ValorResidual;
                if (cuotaMensual > maximoDepreciableRestante)
                    cuotaMensual = maximoDepreciableRestante;

                if (cuotaMensual <= 0) continue;

                decimal valorAnterior = activo.ValorNetoLibros;
                activo.DepreciacionAcumulada += cuotaMensual;
                activo.ValorNetoLibros -= cuotaMensual;

                if (activo.ValorNetoLibros <= activo.ValorResidual)
                    activo.Estado = "DEPRECIADO_TOTAL";

                var dep = new DepreciacionActivo
                {
                    ActivoFijoId = activo.Id,
                    Anio = anio,
                    Mes = mes,
                    Periodo = periodo,
                    FechaCalculo = DateTime.Now,
                    ValorLibrosAnterior = valorAnterior,
                    CuotaDepreciacionMes = cuotaMensual,
                    DepreciacionAcumuladaNueva = activo.DepreciacionAcumulada,
                    ValorLibrosNuevo = activo.ValorNetoLibros,
                    Contabilizado = false
                };

                _context.Set<DepreciacionActivo>().Add(dep);
                registrosGenerados.Add(dep);
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = $"Depreciación del periodo {periodo} procesada sobre {registrosGenerados.Count} activos.",
                periodo = periodo,
                totalDepreciadoMes = registrosGenerados.Sum(r => r.CuotaDepreciacionMes)
            });
        }

        // =========================================================================
        // 7. DAR DE BAJA UN ACTIVO FIJO
        // POST: api/activosfijos/{id}/baja
        // =========================================================================
        [HttpPost("{id}/baja")]
        public async Task<IActionResult> DarDeBajaActivo(int id, [FromBody] BajaActivoDto dto)
        {
            var activo = await _context.Set<ActivoFijo>().FirstOrDefaultAsync(a => a.Id == id);
            if (activo == null)
                return NotFound(new { mensaje = "No se encontró el activo fijo." });

            if (activo.Estado == "DADO_DE_BAJA")
                return BadRequest(new { mensaje = "El activo ya se encuentra dado de baja." });

            activo.Estado = "DADO_DE_BAJA";
            activo.FechaBaja = DateTime.Now;
            activo.MotivoBaja = string.IsNullOrWhiteSpace(dto?.MotivoBaja) ? "Baja por obsolescencia / siniestro" : dto.MotivoBaja.Trim();
            activo.Activo = false;

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = "BAJA",
                FechaMovimiento = DateTime.Now,
                AlmacenOrigenId = activo.AlmacenId,
                CustodioOrigen = activo.CustodioResponsable,
                MotivoObservacion = activo.MotivoBaja,
                DocumentoSustento = string.IsNullOrWhiteSpace(dto?.DocumentoResolucion) ? $"ACTA-BAJA-{DateTime.Now:yyyyMMdd}" : dto.DocumentoResolucion
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = $"Activo {activo.CodigoPatrimonial} dado de baja oficialmente.",
                valorNetoResidualBaja = activo.ValorNetoLibros,
                fechaBaja = activo.FechaBaja
            });
        }

        private async Task AsegurarClasesActivoBaseAsync()
        {
            if (!await _context.Set<ClaseActivo>().AnyAsync())
            {
                _context.Set<ClaseActivo>().AddRange(
                    new ClaseActivo
                    {
                        Codigo = "CAT-FRIO",
                        Nombre = "Equipos de Refrigeración y Cámaras de Frío",
                        Descripcion = "Congeladoras, vitrinas y cámaras frigoríficas de tienda",
                        VidaUtilMeses = 120, // 10 años
                        PorcentajeDepreciacionAnual = 10.00m,
                        CuentaContableActivo = "3331",
                        CuentaContableDepreciacion = "3913",
                        Activo = true
                    },
                    new ClaseActivo
                    {
                        Codigo = "CAT-COMP",
                        Nombre = "Equipos de Cómputo y Terminales POS",
                        Descripcion = "Servidores, lectoras de código de barras y cajas registradoras",
                        VidaUtilMeses = 48, // 4 años (25% anual SUNAT)
                        PorcentajeDepreciacionAnual = 25.00m,
                        CuentaContableActivo = "3361",
                        CuentaContableDepreciacion = "3913",
                        Activo = true
                    },
                    new ClaseActivo
                    {
                        Codigo = "CAT-MUEB",
                        Nombre = "Racks, Góndolas y Mobiliario",
                        Descripcion = "Estanterías metálicas y anaqueles de almacén",
                        VidaUtilMeses = 120, // 10 años
                        PorcentajeDepreciacionAnual = 10.00m,
                        CuentaContableActivo = "3351",
                        CuentaContableDepreciacion = "3913",
                        Activo = true
                    }
                );
                await _context.SaveChangesAsync();
            }
        }
    }

    public class AltaActivoFijoDto
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public string? NumeroSerie { get; set; }
        public int ClaseActivoId { get; set; }
        public long? OrdenCompraId { get; set; }
        public long? RecepcionId { get; set; }
        public string? DocumentoOrigen { get; set; }
        public int AlmacenId { get; set; }
        public int? CentroCostoId { get; set; }
        public string? CustodioResponsable { get; set; }
        public string? AreaUbicacion { get; set; }
        public decimal ValorAdquisicion { get; set; }
        public decimal ValorResidual { get; set; }
    }

    public class CapitalizarActivoDto
    {
        public decimal CostosAdicionalesCapitalizables { get; set; }
        public string? DocumentoComprobante { get; set; }
    }

    public class TransferenciaActivoDto
    {
        public int? NuevoAlmacenId { get; set; }
        public string? NuevoCustodio { get; set; }
        public string? NuevaAreaUbicacion { get; set; }
        public string? Motivo { get; set; }
    }

    public class CalculoDepreciacionDto
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
    }

    public class BajaActivoDto
    {
        public string MotivoBaja { get; set; } = string.Empty;
        public string? DocumentoResolucion { get; set; }
    }
}