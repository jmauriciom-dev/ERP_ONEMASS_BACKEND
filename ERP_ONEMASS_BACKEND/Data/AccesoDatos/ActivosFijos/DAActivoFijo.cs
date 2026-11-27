using System.Data;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.ActivosFijos
{
    /// <summary>
    /// Bandeja de control de activos fijos.
    /// Almacén: recibe el bien, crea la ficha patrimonial y controla custodio y ubicación.
    /// Finanzas (Mauricio) es dueño de capitalización, depreciación y baja contable:
    /// esos métodos se conservan aquí solo para no romper el frontend actual
    /// y deben migrarse a su módulo.
    /// Usa las entidades ActivoFijo, ClaseActivo, MovimientoActivoFijo y DepreciacionActivo.
    /// </summary>
    public class DAActivoFijo
    {
        private const string Pendiente = "PENDIENTE_CAPITALIZAR";
        private const string Activo = "ACTIVO";
        private const string DepreciadoTotal = "DEPRECIADO_TOTAL";
        private const string DadoDeBaja = "DADO_DE_BAJA";

        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService? _sucursalScope;

        public DAActivoFijo(ApplicationDbContext context, ISucursalScopeService? sucursalScope = null)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        private static DateTime HoyPeru() => DateTime.UtcNow.AddHours(-5).Date;

        private static string Truncar(string texto, int maximo)
            => texto.Length <= maximo ? texto : texto[..maximo];

        // =====================================================================
        // Consulta
        // =====================================================================

        public async Task<List<ActivoFijoVistaDto>> ListarAsync(string? estado = null, int? sucursalId = null, int? almacenId = null)
        {
            var q = _context.ActivoFijo.AsNoTracking().Where(a => a.Habilitado);

            if (_sucursalScope is not null)
            {
                if (sucursalId.HasValue)
                    await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                if (almacenId.HasValue)
                    await _sucursalScope.ValidarConsultaAlmacenAsync(almacenId.Value, sucursalId);

                if (!sucursalId.HasValue && !almacenId.HasValue)
                {
                    var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                    if (!alcance.AlcanceGlobalConsulta)
                    {
                        var permitidas = alcance.SucursalesConsultaIds;
                        q = q.Where(a => a.Almacen != null && a.Almacen.SucursalId.HasValue && permitidas.Contains(a.Almacen.SucursalId.Value));
                    }
                }
            }

            if (sucursalId.HasValue) q = q.Where(a => a.Almacen != null && a.Almacen.SucursalId == sucursalId.Value);
            if (almacenId.HasValue) q = q.Where(a => a.AlmacenId == almacenId.Value);

            if (!string.IsNullOrWhiteSpace(estado))
            {
                var e = estado.Trim().ToUpper();
                q = q.Where(a => a.Estado == e);
            }
            return await ProyectarAsync(q.OrderByDescending(a => a.Id));
        }

        public async Task<ActivoFijoVistaDto?> ObtenerPorIdAsync(int id)
        {
            var meta = await _context.ActivoFijo.AsNoTracking()
                .Where(a => a.Id == id && a.Habilitado)
                .Select(a => new { a.AlmacenId })
                .FirstOrDefaultAsync();

            if (meta is null) return null;

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarConsultaAlmacenAsync(meta.AlmacenId);

            return (await ProyectarAsync(_context.ActivoFijo.AsNoTracking().Where(a => a.Id == id && a.Habilitado)))
                .FirstOrDefault();
        }

        private async Task<List<ActivoFijoVistaDto>> ProyectarAsync(IQueryable<ActivoFijo> q)
        {
            var datos = await q.Select(a => new
            {
                a.Id,
                a.CodigoPatrimonial,
                a.Nombre,
                a.Marca,
                a.Modelo,
                a.NumeroSerie,
                a.ClaseActivoId,
                Clase = a.ClaseActivo!.Nombre,
                Vida = a.ClaseActivo!.VidaUtilMeses,
                Tasa = a.ClaseActivo!.PorcentajeDepreciacionAnual,
                a.DocumentoOrigen,
                a.OrdenCompraId,
                a.AlmacenId,
                Almacen = a.Almacen!.Nombre,
                a.AreaUbicacion,
                a.CustodioResponsable,
                a.FechaAdquisicion,
                a.ValorAdquisicion,
                a.ValorResidual,
                a.DepreciacionAcumulada,
                a.ValorNetoLibros,
                a.Estado
            }).ToListAsync();

            var ocIds = datos.Where(d => d.OrdenCompraId.HasValue).Select(d => d.OrdenCompraId!.Value).Distinct().ToList();
            var ocNumeros = ocIds.Count == 0
                ? new Dictionary<long, string>()
                : await _context.OrdenCompra.AsNoTracking()
                    .Where(o => ocIds.Contains(o.Id))
                    .ToDictionaryAsync(o => o.Id, o => o.Numero);

            return datos.Select(d => new ActivoFijoVistaDto
            {
                Id = d.Id,
                CodigoPatrimonial = d.CodigoPatrimonial,
                Nombre = d.Nombre,
                Marca = d.Marca,
                Modelo = d.Modelo,
                NumeroSerie = d.NumeroSerie,
                ClaseActivoId = d.ClaseActivoId,
                ClaseActivo = d.Clase,
                VidaUtilMeses = d.Vida,
                TasaAnual = d.Tasa,
                DocumentoOrigen = d.DocumentoOrigen,
                OrdenCompraId = d.OrdenCompraId,
                NumeroOrdenCompra = d.OrdenCompraId.HasValue ? ocNumeros.GetValueOrDefault(d.OrdenCompraId.Value) : null,
                AlmacenId = d.AlmacenId,
                Almacen = d.Almacen,
                AreaUbicacion = d.AreaUbicacion,
                Custodio = d.CustodioResponsable,
                FechaAdquisicion = d.FechaAdquisicion.ToString("yyyy-MM-dd"),
                ValorAdquisicion = d.ValorAdquisicion,
                ValorResidual = d.ValorResidual,
                DepreciacionAcumulada = d.DepreciacionAcumulada,
                ValorNetoLibros = d.ValorNetoLibros,
                Estado = d.Estado
            }).ToList();
        }

        // =====================================================================
        // Clases de activo
        // =====================================================================

        public async Task<List<ClaseActivoDto>> ListarClasesAsync()
            => await _context.ClaseActivo.AsNoTracking()
                .Where(c => c.Habilitado && c.Activo)
                .OrderBy(c => c.Codigo)
                .Select(c => new ClaseActivoDto(c.Id, c.Codigo, c.Nombre, c.Descripcion, c.VidaUtilMeses,
                    c.PorcentajeDepreciacionAnual, c.CuentaContableActivo, c.CuentaContableDepreciacion, c.Activo))
                .ToListAsync();

        public async Task<ClaseActivoDto> CrearClaseAsync(ClaseActivoGuardarDto dto)
        {
            var codigo = dto.Codigo.Trim().ToUpperInvariant();
            if (await _context.ClaseActivo.AnyAsync(c => c.Codigo == codigo))
                throw new InvalidOperationException($"Ya existe la clase de activo {codigo}.");

            var clase = new ClaseActivo
            {
                Codigo = codigo,
                Nombre = dto.Nombre.Trim(),
                Descripcion = dto.Descripcion?.Trim() ?? string.Empty,
                VidaUtilMeses = dto.VidaUtilMeses,
                PorcentajeDepreciacionAnual = dto.PorcentajeDepreciacionAnual
                    ?? Math.Round(1200m / dto.VidaUtilMeses, 4),
                CuentaContableActivo = dto.CuentaContableActivo.Trim(),
                CuentaContableDepreciacion = dto.CuentaContableDepreciacion.Trim()
            };
            _context.ClaseActivo.Add(clase);
            await _context.SaveChangesAsync();

            return new ClaseActivoDto(clase.Id, clase.Codigo, clase.Nombre, clase.Descripcion, clase.VidaUtilMeses,
                clase.PorcentajeDepreciacionAnual, clase.CuentaContableActivo, clase.CuentaContableDepreciacion, clase.Activo);
        }

        // =====================================================================
        // Bandeja de control: activos recibidos que aún no tienen ficha
        // =====================================================================

        /// <summary>
        /// Órdenes de ingreso de OC tipo ACTIVO con unidades todavía sin ficha patrimonial.
        /// </summary>
        public async Task<List<ActivoPendienteDto>> ListarPendientesAsync(int? sucursalId = null)
        {
            var q = _context.OrdenIngreso.AsNoTracking()
                .Where(o => o.Habilitado
                            && o.Estado == EstadoOrdenIngreso.Emitida
                            && o.Recepcion.OrdenCompra.TipoCompra == "ACTIVO");

            if (_sucursalScope is not null)
            {
                if (sucursalId.HasValue)
                {
                    await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                    q = q.Where(o => o.Recepcion.SucursalId == sucursalId.Value);
                }
                else
                {
                    var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                    if (!alcance.AlcanceGlobalConsulta)
                    {
                        var permitidas = alcance.SucursalesConsultaIds;
                        q = q.Where(o => o.Recepcion.SucursalId.HasValue && permitidas.Contains(o.Recepcion.SucursalId.Value));
                    }
                }
            }
            else if (sucursalId.HasValue)
            {
                q = q.Where(o => o.Recepcion.SucursalId == sucursalId.Value);
            }

            var ordenes = await q
                .OrderBy(o => o.Fecha)
                .Select(o => new
                {
                    o.Id,
                    o.Numero,
                    OcId = o.Recepcion.OrdenCompraId,
                    OcNumero = o.Recepcion.OrdenCompra.Numero,
                    Proveedor = o.Recepcion.Proveedor.RazonSocial,
                    o.AlmacenId,
                    Almacen = o.Almacen.Nombre,
                    o.Fecha,
                    Lineas = o.Detalles.OrderBy(d => d.NumeroLinea).Select(d => new
                    {
                        d.Id,
                        d.NumeroLinea,
                        d.ProductoId,
                        Sku = d.Producto.SKU,
                        Nombre = d.Producto.Nombre,
                        d.CantidadAceptada,
                        d.CostoUnitario
                    }).ToList()
                })
                .ToListAsync();

            var documentos = ordenes.SelectMany(o => o.Lineas.Select(l => DocumentoLinea(o.Numero, l.NumeroLinea))).ToList();
            var registradas = documentos.Count == 0
                ? new Dictionary<string, int>()
                : await _context.ActivoFijo.AsNoTracking()
                    .Where(a => a.Habilitado && documentos.Contains(a.DocumentoOrigen))
                    .GroupBy(a => a.DocumentoOrigen)
                    .Select(g => new { Doc = g.Key, Total = g.Count() })
                    .ToDictionaryAsync(x => x.Doc, x => x.Total);

            return ordenes.Select(o => new ActivoPendienteDto(
                o.Id, o.Numero, o.OcId, o.OcNumero, o.Proveedor, o.AlmacenId, o.Almacen, o.Fecha,
                o.Lineas.Select(l =>
                {
                    var recibidas = (int)l.CantidadAceptada;
                    var hechas = registradas.GetValueOrDefault(DocumentoLinea(o.Numero, l.NumeroLinea));
                    return new ActivoPendienteLineaDto(l.Id, l.NumeroLinea, l.ProductoId, l.Sku, l.Nombre,
                        recibidas, hechas, Math.Max(0, recibidas - hechas), l.CostoUnitario);
                }).ToList()))
                .ToList();
        }

        private static string DocumentoLinea(string numeroOrdenIngreso, int numeroLinea)
            => $"{numeroOrdenIngreso}-L{numeroLinea}";

        /// <summary>
        /// Crea una ficha patrimonial por cada unidad física de los activos recibidos.
        /// Una OC puede traer varios productos: se procesan todas las líneas enviadas en una transacción.
        /// </summary>
        public async Task<List<ActivoFijoVistaDto>?> CrearAltaDesdeOrdenAsync(AltaDesdeOrdenDto dto)
        {
            var estrategia = _context.Database.CreateExecutionStrategy();

            var ids = await estrategia.ExecuteAsync<List<int>?>(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var oi = await _context.OrdenIngreso
                    .Include(o => o.Detalles).ThenInclude(d => d.Producto)
                    .Include(o => o.Recepcion).ThenInclude(r => r.OrdenCompra)
                    .FirstOrDefaultAsync(o => o.Id == dto.OrdenIngresoId && o.Habilitado);
                if (oi is null) return null;

                if (_sucursalScope is not null)
                    await _sucursalScope.ValidarOperacionAlmacenAsync(oi.AlmacenId);

                var oc = oi.Recepcion.OrdenCompra;
                if (oc.TipoCompra != "ACTIVO")
                    throw new InvalidOperationException($"La OC {oc.Numero} no es de activo fijo.");
                if (oi.Estado != EstadoOrdenIngreso.Emitida)
                    throw new InvalidOperationException($"La orden de ingreso {oi.Numero} ya fue atendida.");
                if (dto.Lineas.Count == 0)
                    throw new InvalidOperationException("No se enviaron líneas.");

                var lineasIds = dto.Lineas.Select(l => l.OrdenIngresoDetalleId).ToList();
                if (lineasIds.Count != lineasIds.Distinct().Count())
                    throw new InvalidOperationException("Hay líneas repetidas en la solicitud.");

                var documentos = oi.Detalles.Select(d => DocumentoLinea(oi.Numero, d.NumeroLinea)).ToList();
                var yaRegistradas = await _context.ActivoFijo.AsNoTracking()
                    .Where(a => a.Habilitado && documentos.Contains(a.DocumentoOrigen))
                    .GroupBy(a => a.DocumentoOrigen)
                    .Select(g => new { Doc = g.Key, Total = g.Count() })
                    .ToDictionaryAsync(x => x.Doc, x => x.Total);

                var fecha = DateTime.UtcNow;
                var hoy = HoyPeru();
                var prefijo = $"AF-{hoy.Year}-";
                var secuencia = await SiguienteSecuenciaAsync(prefijo);
                var creados = new List<ActivoFijo>();
                var registradasAhora = new Dictionary<string, int>();

                foreach (var linea in dto.Lineas)
                {
                    var detalle = oi.Detalles.FirstOrDefault(d => d.Id == linea.OrdenIngresoDetalleId)
                        ?? throw new InvalidOperationException(
                            $"La línea {linea.OrdenIngresoDetalleId} no pertenece a la orden {oi.Numero}.");

                    if (!await _context.ClaseActivo.AnyAsync(c => c.Id == linea.ClaseActivoId && c.Activo))
                        throw new InvalidOperationException($"La clase de activo {linea.ClaseActivoId} no existe. Créala primero.");

                    var doc = DocumentoLinea(oi.Numero, detalle.NumeroLinea);
                    var recibidas = (int)detalle.CantidadAceptada;
                    var pendientes = recibidas - yaRegistradas.GetValueOrDefault(doc);
                    var unidades = linea.Unidades.Count > 0
                        ? linea.Unidades
                        : Enumerable.Range(0, Math.Max(0, pendientes)).Select(_ => new UnidadActivoDto()).ToList();

                    if (unidades.Count == 0)
                        throw new InvalidOperationException($"La línea {detalle.NumeroLinea} ya tiene todas sus fichas.");
                    if (unidades.Count > pendientes)
                        throw new InvalidOperationException(
                            $"La línea {detalle.NumeroLinea} solo tiene {pendientes} unidad(es) pendiente(s) y enviaste {unidades.Count}.");

                    foreach (var unidad in unidades)
                    {
                        var ficha = new ActivoFijo
                        {
                            CodigoPatrimonial = $"{prefijo}{secuencia++:D4}",
                            Nombre = Truncar(detalle.Producto.Nombre, 150),
                            Descripcion = "Alta desde recepción validada",
                            Marca = unidad.Marca.Trim(),
                            Modelo = unidad.Modelo.Trim(),
                            NumeroSerie = unidad.NumeroSerie.Trim(),
                            ClaseActivoId = linea.ClaseActivoId,
                            OrdenCompraId = oc.Id,
                            RecepcionId = oi.RecepcionId,
                            DocumentoOrigen = doc,
                            AlmacenId = oi.AlmacenId,
                            CustodioResponsable = linea.CustodioResponsable.Trim(),
                            AreaUbicacion = linea.AreaUbicacion.Trim(),
                            FechaAdquisicion = hoy,
                            ValorAdquisicion = detalle.CostoUnitario,
                            ValorResidual = 0m,
                            DepreciacionAcumulada = 0m,
                            ValorNetoLibros = detalle.CostoUnitario,
                            Estado = Pendiente
                        };
                        _context.ActivoFijo.Add(ficha);
                        _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
                        {
                            ActivoFijo = ficha,
                            TipoMovimiento = "ALTA",
                            FechaMovimiento = fecha,
                            AlmacenDestinoId = oi.AlmacenId,
                            CustodioDestino = ficha.CustodioResponsable,
                            MotivoObservacion = $"Alta por recepción de OC {oc.Numero}",
                            DocumentoSustento = oi.Numero
                        });
                        creados.Add(ficha);
                    }
                    registradasAhora[doc] = unidades.Count;
                }

                // Si todas las unidades de la orden ya tienen ficha, la orden queda atendida
                var completa = oi.Detalles.All(d =>
                {
                    var doc = DocumentoLinea(oi.Numero, d.NumeroLinea);
                    return yaRegistradas.GetValueOrDefault(doc) + registradasAhora.GetValueOrDefault(doc) >= (int)d.CantidadAceptada;
                });
                if (completa)
                {
                    oi.Estado = EstadoOrdenIngreso.Atendida;
                    oi.FechaAtencion = fecha;
                    oi.FechaModificacion = fecha;
                }

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
                return creados.Select(c => c.Id).ToList();
            });

            if (ids is null) return null;
            return await ProyectarAsync(_context.ActivoFijo.AsNoTracking().Where(a => ids.Contains(a.Id)).OrderBy(a => a.Id));
        }

        private async Task<int> SiguienteSecuenciaAsync(string prefijo)
        {
            // Trae todos los códigos del año (activos e inactivos/borrados) para mantener el correlativo continuo sin choques
            var codigos = await _context.ActivoFijo.AsNoTracking()
                .Where(a => a.CodigoPatrimonial.StartsWith(prefijo))
                .Select(a => a.CodigoPatrimonial)
                .ToListAsync();

            int max = 0;
            foreach (var cod in codigos)
            {
                if (int.TryParse(cod[prefijo.Length..], out var n) && n > max)
                {
                    max = n;
                }
            }
            return max + 1;
        }

        private static (string Marca, string Modelo, string Serie) ExtraerMarcaModeloSerie(
            string? marcaInput, string? modeloInput, string? serieInput)
        {
            var texto = (marcaInput ?? string.Empty).Trim();
            var partes = texto.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            string modelo = (modeloInput ?? string.Empty).Trim();
            string serie = (serieInput ?? string.Empty).Trim();

            // Si en la página se escribió "Truper / Mod. PAT-25" o "Zebra / Serie LS-2208" o "Marca / Modelo / Serie"
            if (partes.Length >= 3)
            {
                modelo = System.Text.RegularExpressions.Regex.Replace(partes[1], @"^(mod\.?|modelo)\s*[:\-]?\s*", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
                serie = System.Text.RegularExpressions.Regex.Replace(partes[2], @"^(serie|sn|s\/n)\s*[:\-]?\s*", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
            }
            else if (partes.Length == 2)
            {
                var p2 = partes[1];
                if (System.Text.RegularExpressions.Regex.IsMatch(p2, @"^(serie|sn|s\/n)", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                {
                    serie = System.Text.RegularExpressions.Regex.Replace(p2, @"^(serie|sn|s\/n)\s*[:\-]?\s*", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
                    if (string.IsNullOrWhiteSpace(modelo) || modelo == texto || modelo == "S/M")
                        modelo = p2;
                }
                else
                {
                    modelo = System.Text.RegularExpressions.Regex.Replace(p2, @"^(mod\.?|modelo)\s*[:\-]?\s*", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
                    if (string.IsNullOrWhiteSpace(serie) || serie == texto)
                        serie = modelo;
                }
            }

            if (string.IsNullOrWhiteSpace(modelo)) modelo = texto;
            if (string.IsNullOrWhiteSpace(serie)) serie = modelo;

            return (texto, Truncar(modelo, 80), Truncar(serie, 80));
        }

        // =====================================================================
        // Ficha manual (activo que no viene de una OC)
        // =====================================================================

        public async Task<ActivoFijoVistaDto> CrearAltaAsync(AltaActivoFijoDto dto)
        {
            if (!await _context.ClaseActivo.AnyAsync(c => c.Id == dto.ClaseActivoId && c.Activo))
                throw new InvalidOperationException($"La clase de activo {dto.ClaseActivoId} no existe. Créala primero.");
            if (!await _context.Almacen.AnyAsync(a => a.Id == dto.AlmacenId && a.Habilitado))
                throw new InvalidOperationException($"El almacén {dto.AlmacenId} no existe.");
            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(dto.AlmacenId);
            if (dto.ValorResidual >= dto.ValorAdquisicion)
                throw new InvalidOperationException("El valor residual debe ser menor al valor de adquisición.");

            var hoy = HoyPeru();
            var prefijo = $"AF-{hoy.Year}-";
            var siguiente = await SiguienteSecuenciaAsync(prefijo);
            var (marcaFinal, modeloFinal, serieFinal) = ExtraerMarcaModeloSerie(dto.Marca, dto.Modelo, dto.NumeroSerie);

            var ficha = new ActivoFijo
            {
                CodigoPatrimonial = $"{prefijo}{siguiente:D4}",
                Nombre = dto.Nombre.Trim(),
                Descripcion = "Alta desde recepción validada",
                Marca = marcaFinal,
                Modelo = modeloFinal,
                NumeroSerie = serieFinal,
                ClaseActivoId = dto.ClaseActivoId,
                DocumentoOrigen = dto.DocumentoOrigen.Trim().ToUpperInvariant(),
                AlmacenId = dto.AlmacenId,
                CustodioResponsable = dto.CustodioResponsable.Trim(),
                AreaUbicacion = dto.AreaUbicacion.Trim(),
                FechaAdquisicion = hoy,
                ValorAdquisicion = dto.ValorAdquisicion,
                ValorResidual = dto.ValorResidual,
                ValorNetoLibros = dto.ValorAdquisicion,
                Estado = Pendiente
            };
            _context.ActivoFijo.Add(ficha);
            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijo = ficha,
                TipoMovimiento = "ALTA",
                FechaMovimiento = DateTime.UtcNow,
                AlmacenDestinoId = dto.AlmacenId,
                CustodioDestino = ficha.CustodioResponsable,
                MotivoObservacion = "Alta desde recepción validada",
                DocumentoSustento = ficha.DocumentoOrigen
            });
            await _context.SaveChangesAsync();
            return (await ObtenerPorIdAsync(ficha.Id))!;
        }

        // =====================================================================
        // Custodia y ubicación (responsabilidad de Almacén)
        // =====================================================================

        public async Task<ActivoFijoVistaDto?> TransferirAsync(int id, TransferirActivoDto dto)
        {
            var ficha = await _context.ActivoFijo.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (ficha is null) return null;
            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(ficha.AlmacenId);
            if (ficha.Estado == DadoDeBaja)
                throw new InvalidOperationException("No se puede transferir un activo dado de baja.");

            int? almacenDestino = null;
            if (dto.NuevoAlmacenId.HasValue && dto.NuevoAlmacenId.Value != ficha.AlmacenId)
            {
                if (!await _context.Almacen.AnyAsync(a => a.Id == dto.NuevoAlmacenId.Value && a.Habilitado && a.Activo))
                    throw new InvalidOperationException($"El almacén {dto.NuevoAlmacenId} no existe o está inactivo.");
                almacenDestino = dto.NuevoAlmacenId.Value;
            }

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = ficha.Id,
                TipoMovimiento = "TRANSFERENCIA",
                FechaMovimiento = DateTime.UtcNow,
                AlmacenOrigenId = ficha.AlmacenId,
                AlmacenDestinoId = almacenDestino ?? ficha.AlmacenId,
                CustodioOrigen = ficha.CustodioResponsable,
                CustodioDestino = dto.NuevoCustodio.Trim(),
                MotivoObservacion = Truncar(dto.Motivo?.Trim() ?? string.Empty, 300)
            });

            ficha.CustodioResponsable = dto.NuevoCustodio.Trim();
            if (!string.IsNullOrWhiteSpace(dto.NuevaAreaUbicacion)) ficha.AreaUbicacion = dto.NuevaAreaUbicacion.Trim();
            if (almacenDestino.HasValue) ficha.AlmacenId = almacenDestino.Value;
            ficha.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerPorIdAsync(id);
        }

        // =====================================================================
        // Operaciones contables (propiedad de Finanzas: migrar al módulo de Mauricio)
        // =====================================================================

        public async Task<ActivoFijoVistaDto?> CapitalizarAsync(int id, decimal costosAdicionales)
        {
            var ficha = await _context.ActivoFijo.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (ficha is null) return null;
            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(ficha.AlmacenId);
            if (ficha.Estado != Pendiente)
                throw new InvalidOperationException("Solo se capitaliza un activo en estado PENDIENTE_CAPITALIZAR.");
            if (costosAdicionales < 0)
                throw new InvalidOperationException("Los costos adicionales no pueden ser negativos.");

            ficha.ValorAdquisicion += costosAdicionales;
            ficha.ValorNetoLibros = ficha.ValorAdquisicion - ficha.DepreciacionAcumulada;
            ficha.FechaCapitalizacion = HoyPeru();
            ficha.Estado = Activo;
            ficha.FechaModificacion = DateTime.UtcNow;

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = ficha.Id,
                TipoMovimiento = "CAPITALIZACION",
                FechaMovimiento = DateTime.UtcNow,
                MotivoObservacion = costosAdicionales > 0 ? $"Costos adicionales: {costosAdicionales:N2}" : "Capitalización"
            });

            await _context.SaveChangesAsync();
            return await ObtenerPorIdAsync(id);
        }

        public async Task<ActivoFijoVistaDto?> RevertirCapitalizacionAsync(int id)
        {
            var ficha = await _context.ActivoFijo.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (ficha is null) return null;
            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(ficha.AlmacenId);
            if (ficha.Estado != Activo)
                throw new InvalidOperationException("Solo se puede revertir la capitalización de un activo en estado ACTIVO.");
            if (ficha.DepreciacionAcumulada > 0)
                throw new InvalidOperationException("No se puede revertir porque el activo ya tiene depreciaciones mensuales ejecutadas.");

            ficha.FechaCapitalizacion = null;
            ficha.Estado = Pendiente;
            ficha.FechaModificacion = DateTime.UtcNow;

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = ficha.Id,
                TipoMovimiento = "REVERSION_CAPITALIZACION",
                FechaMovimiento = DateTime.UtcNow,
                MotivoObservacion = "Reversión a PENDIENTE_CAPITALIZAR por corrección operativa"
            });

            await _context.SaveChangesAsync();
            return await ObtenerPorIdAsync(id);
        }

        /// <summary>Depreciación lineal del periodo indicado. No duplica un periodo ya depreciado.</summary>
        public async Task<ResultadoDepreciacionDto> EjecutarDepreciacionMensualAsync(int anio, int mes)
        {
            var hoy = HoyPeru();
            if (mes < 1 || mes > 12) throw new InvalidOperationException("El mes debe estar entre 1 y 12.");
            if (anio < 2000 || new DateTime(anio, mes, 1) > new DateTime(hoy.Year, hoy.Month, 1))
                throw new InvalidOperationException("No se puede depreciar un periodo futuro.");

            var finPeriodo = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));
            var activos = await _context.ActivoFijo
                .Include(a => a.ClaseActivo)
                .Where(a => a.Habilitado && a.Estado == Activo
                            && a.FechaCapitalizacion != null && a.FechaCapitalizacion <= finPeriodo)
                .ToListAsync();

            var depreciaciones = _context.Set<DepreciacionActivo>();
            var yaHechos = await depreciaciones.AsNoTracking()
                .Where(d => d.Anio == anio && d.Mes == mes)
                .Select(d => d.ActivoFijoId)
                .ToListAsync();

            decimal total = 0m;
            int procesados = 0, omitidos = 0;

            foreach (var activo in activos)
            {
                if (yaHechos.Contains(activo.Id)) { omitidos++; continue; }

                var vida = activo.ClaseActivo != null && activo.ClaseActivo.VidaUtilMeses > 0
                    ? activo.ClaseActivo.VidaUtilMeses : 60;
                var baseDepreciable = activo.ValorAdquisicion - activo.ValorResidual;
                var cuota = Math.Min(Math.Round(baseDepreciable / vida, 2), baseDepreciable - activo.DepreciacionAcumulada);
                if (cuota <= 0) continue;

                var anterior = activo.ValorNetoLibros;
                activo.DepreciacionAcumulada += cuota;
                activo.ValorNetoLibros = activo.ValorAdquisicion - activo.DepreciacionAcumulada;
                if (activo.ValorNetoLibros <= activo.ValorResidual) activo.Estado = DepreciadoTotal;
                activo.FechaModificacion = DateTime.UtcNow;

                depreciaciones.Add(new DepreciacionActivo
                {
                    ActivoFijoId = activo.Id,
                    Anio = anio,
                    Mes = mes,
                    Periodo = $"{anio}-{mes:D2}",
                    FechaCalculo = DateTime.UtcNow,
                    ValorLibrosAnterior = anterior,
                    CuotaDepreciacionMes = cuota,
                    DepreciacionAcumuladaNueva = activo.DepreciacionAcumulada,
                    ValorLibrosNuevo = activo.ValorNetoLibros
                });

                total += cuota;
                procesados++;
            }

            await _context.SaveChangesAsync();
            return new ResultadoDepreciacionDto($"{anio}-{mes:D2}", total, procesados, omitidos);
        }

        public async Task<ActivoFijoVistaDto?> DarDeBajaAsync(int id, string motivo)
        {
            var ficha = await _context.ActivoFijo.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (ficha is null) return null;
            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(ficha.AlmacenId);
            if (ficha.Estado == DadoDeBaja)
                throw new InvalidOperationException("El activo ya fue dado de baja.");
            if (string.IsNullOrWhiteSpace(motivo))
                throw new InvalidOperationException("El motivo de la baja es obligatorio.");

            ficha.Estado = DadoDeBaja;
            ficha.FechaBaja = HoyPeru();
            ficha.MotivoBaja = Truncar(motivo.Trim(), 300);
            ficha.Activo = false;
            ficha.FechaModificacion = DateTime.UtcNow;

            _context.Set<MovimientoActivoFijo>().Add(new MovimientoActivoFijo
            {
                ActivoFijoId = ficha.Id,
                TipoMovimiento = "BAJA",
                FechaMovimiento = DateTime.UtcNow,
                AlmacenOrigenId = ficha.AlmacenId,
                CustodioOrigen = ficha.CustodioResponsable,
                MotivoObservacion = ficha.MotivoBaja
            });

            await _context.SaveChangesAsync();
            return await ObtenerPorIdAsync(id);
        }

        /// <summary>
        /// Elimina (baja lógica de la fila) solo fichas manuales aún sin capitalizar.
        /// Una ficha nacida de una OC no se borra: se da de baja con motivo.
        /// </summary>
        public async Task<bool> EliminarAsync(int id)
        {
            var ficha = await _context.ActivoFijo.FirstOrDefaultAsync(a => a.Id == id && a.Habilitado);
            if (ficha is null) return false;
            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(ficha.AlmacenId);

            if (ficha.Estado != Pendiente)
                throw new InvalidOperationException("Solo se pueden eliminar fichas en estado PENDIENTE_CAPITALIZAR.");

            // Queda guardada en la BD con Habilitado = false como registro histórico y se oculta en la página
            ficha.Habilitado = false;
            ficha.FechaModificacion = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
