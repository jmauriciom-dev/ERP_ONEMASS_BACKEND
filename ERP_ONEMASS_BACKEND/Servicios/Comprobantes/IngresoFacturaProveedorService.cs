using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ERP_ONEMASS_BACKEND.Servicios.Comprobantes;

public sealed class IngresoFacturaProveedorException : Exception
{
    public int StatusCode { get; }
    public string CodigoError { get; }
    public object? DetalleExtra { get; }

    public IngresoFacturaProveedorException(int statusCode, string codigoError, string message, object? detalleExtra = null)
        : base(message)
    {
        StatusCode = statusCode;
        CodigoError = codigoError;
        DetalleExtra = detalleExtra;
    }
}

public interface IIngresoFacturaProveedorService
{
    Task<SimulacionFacturaProveedorRespuestaDto> SimularDesdeXmlAsync(
        IFormFile? archivoXml,
        IFormFile? archivoCdr,
        SimularXmlFormularioMetadata? metadata,
        int usuarioId,
        CancellationToken cancellationToken = default);

    Task<SimulacionFacturaProveedorRespuestaDto> SimularDesdeJsonAsync(
        SimularFacturaDualDto? dto,
        int usuarioId,
        ClaimsPrincipal usuario,
        CancellationToken cancellationToken = default);

    Task<ConfirmacionFacturaProveedorRespuestaDto> ConfirmarSimulacionAsync(
        Guid simulacionId,
        ConfirmarSimulacionFacturaDto? dto,
        int usuarioId,
        ClaimsPrincipal usuario,
        CancellationToken cancellationToken = default);

    Task<AdjuntarCdrRespuestaDto> AdjuntarCdrAsync(
        long documentoProveedorRecibidoId,
        IFormFile? archivoCdr,
        int usuarioId,
        CancellationToken cancellationToken = default);
}

public sealed class IngresoFacturaProveedorService : IIngresoFacturaProveedorService
{
    private const string CanalXml = "XML";
    private const string CanalSimulador = "SIMULADOR";
    private static readonly Regex RegexSerieSimulada = new(@"^SIM[A-Z0-9]{1,7}$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private readonly ApplicationDbContext _context;
    private readonly LectorFacturaXmlService _lectorXml;
    private readonly DARecepcion _daRecepcion;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly IHostEnvironment _environment;
    private readonly IngresoFacturaProveedorOptions _options;

    public IngresoFacturaProveedorService(
        ApplicationDbContext context,
        LectorFacturaXmlService lectorXml,
        DARecepcion daRecepcion,
        ISucursalScopeService sucursalScope,
        IHostEnvironment environment,
        IOptions<IngresoFacturaProveedorOptions>? options = null)
    {
        _context = context;
        _lectorXml = lectorXml;
        _daRecepcion = daRecepcion;
        _sucursalScope = sucursalScope;
        _environment = environment;
        _options = options?.Value ?? new IngresoFacturaProveedorOptions();
    }

    public async Task<SimulacionFacturaProveedorRespuestaDto> SimularDesdeXmlAsync(
        IFormFile? archivoXml,
        IFormFile? archivoCdr,
        SimularXmlFormularioMetadata? metadata,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (archivoXml is null)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "ARCHIVO_XML_OBLIGATORIO", "Debe adjuntar un archivo XML en el campo archivoXml.");

        var nombreXml = Path.GetFileName(archivoXml.FileName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreXml) || !string.Equals(Path.GetExtension(nombreXml), ".xml", StringComparison.OrdinalIgnoreCase))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "EXTENSION_XML_INVALIDA", "Solo se permiten archivos con extensión .xml.");

        if (archivoXml.Length <= 0)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "XML_VACIO", "El archivo XML está vacío.");

        var maxXmlBytes = _lectorXml.TamanoMaximoXmlBytes;
        if (archivoXml.Length > maxXmlBytes)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "TAMANO_XML_EXCEDIDO", $"El archivo XML supera el tamaño máximo permitido de {maxXmlBytes} bytes.");

        byte[] xmlBytes;
        await using (var uploadStream = archivoXml.OpenReadStream())
        using (var ms = new MemoryStream())
        {
            await uploadStream.CopyToAsync(ms, cancellationToken);
            xmlBytes = ms.ToArray();
        }

        if (xmlBytes.Length > maxXmlBytes)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "TAMANO_XML_EXCEDIDO", $"El archivo XML supera el tamaño máximo permitido de {maxXmlBytes} bytes.");

        FacturaXmlExtraida facturaXml;
        try
        {
            await using var parseStream = new MemoryStream(xmlBytes, writable: false);
            facturaXml = await _lectorXml.LeerAsync(parseStream, validarCuadreAritmeticoEstricto: false, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            var cod = ex.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase)
                ? "DTD_XXE_PROHIBIDO"
                : ex.Message.Contains("vacío", StringComparison.OrdinalIgnoreCase)
                    ? "XML_VACIO"
                    : ex.Message.Contains("límite", StringComparison.OrdinalIgnoreCase)
                        ? "TAMANO_XML_EXCEDIDO"
                        : "XML_INVALIDO";
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, cod, ex.Message);
        }

        var contenidoXmlOriginal = Encoding.UTF8.GetString(xmlBytes).TrimStart('\uFEFF').Trim();
        var hashXml = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(contenidoXmlOriginal))).ToLowerInvariant();

        CdrXmlExtraido? cdrExtraido = null;
        if (archivoCdr is not null && archivoCdr.Length > 0)
        {
            try
            {
                await using var cdrStream = archivoCdr.OpenReadStream();
                cdrExtraido = await _lectorXml.LeerCdrAsync(cdrStream, Path.GetFileName(archivoCdr.FileName ?? string.Empty), cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "CDR_INVALIDO", ex.Message);
            }
        }

        var recepcionesMeta = ParsearIdsCsv(metadata?.RecepcionIds);

        var normalizada = new FacturaProveedorNormalizadaDto
        {
            CanalOrigen = CanalXml,
            EsDocumentoSimulado = false,
            RucEmisor = facturaXml.RucEmisor.Trim(),
            RazonSocialEmisor = facturaXml.RazonSocialEmisor,
            TipoComprobanteCodigo = facturaXml.TipoComprobanteCodigo.Trim().ToUpperInvariant(),
            Serie = facturaXml.Serie.Trim().ToUpperInvariant(),
            Numero = NormalizarNumero(facturaXml.Numero),
            FechaEmision = facturaXml.FechaEmision,
            FechaVencimiento = facturaXml.FechaVencimiento,
            MonedaCodigo = facturaXml.MonedaCodigo.Trim().ToUpperInvariant(),
            TipoCambioSolicitado = metadata?.TipoCambio,
            BaseGravada = facturaXml.BaseGravada,
            BaseExonerada = facturaXml.BaseExonerada,
            BaseInafecta = facturaXml.BaseInafecta,
            Subtotal = facturaXml.Subtotal,
            DescuentoTotal = facturaXml.DescuentoTotal,
            Impuesto = facturaXml.Impuesto,
            ImporteTotal = facturaXml.ImporteTotal,
            NumeroOrdenCompraReferencia = facturaXml.NumeroOrdenCompra,
            ReferenciasRecepcion = facturaXml.ReferenciasRecepcion,
            OrdenCompraIdSolicitada = metadata?.OrdenCompraId,
            RecepcionIdsSolicitadas = recepcionesMeta,
            SucursalIdSolicitada = metadata?.SucursalId,
            NombreArchivoXml = nombreXml,
            ContenidoXmlOriginal = contenidoXmlOriginal,
            TamanoBytesXml = xmlBytes.LongLength,
            HashSha256Xml = hashXml,
            ContieneFirmaDigital = facturaXml.ContieneFirmaDigital,
            EstadoFirmaDigital = facturaXml.ContieneFirmaDigital ? "PRESENTE_NO_VERIFICADA" : "SIN_FIRMA",
            NombreArchivoCdr = cdrExtraido?.NombreArchivoXml,
            ContenidoCdrOriginal = cdrExtraido?.ContenidoXml,
            TamanoBytesCdr = cdrExtraido?.TamanoBytes,
            HashSha256Cdr = cdrExtraido?.HashSha256,
            CodigoRespuestaCdr = cdrExtraido?.ResponseCode,
            DescripcionRespuestaCdr = cdrExtraido?.Description,
            EstadoSunatCdr = cdrExtraido is null
                ? "SIN_EVIDENCIA_CDR"
                : ResolverEstadoCdr(cdrExtraido.ResponseCode),
            Lineas = facturaXml.Detalles.Select((d, idx) => new FacturaProveedorNormalizadaLineaDto
            {
                NumeroLinea = idx + 1,
                CodigoProducto = d.CodigoProducto.Trim(),
                Descripcion = d.Descripcion.Trim(),
                Cantidad = d.Cantidad,
                PrecioUnitario = d.PrecioUnitario,
                Descuento = d.DescuentoLinea,
                Subtotal = d.ImporteTotal,
                PorcentajeImpuesto = d.PorcentajeImpuesto,
                ImporteImpuesto = d.ImporteImpuesto,
                ImporteTotal = Math.Round(d.ImporteTotal + d.ImporteImpuesto, 2)
            }).ToList()
        };

        return await SimularNormalizadaAsync(normalizada, cdrExtraido, usuarioId, cancellationToken);
    }

    public async Task<SimulacionFacturaProveedorRespuestaDto> SimularDesdeJsonAsync(
        SimularFacturaDualDto? dto,
        int usuarioId,
        ClaimsPrincipal usuario,
        CancellationToken cancellationToken = default)
    {
        ExigirEntornoYRolSimulador(usuario);

        if (dto is null)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "SOLICITUD_VACIA", "El cuerpo JSON de simulación es obligatorio.");

        var serie = (dto.Serie ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(serie) || !RegexSerieSimulada.IsMatch(serie))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "SERIE_SIMULADOR_INVALIDA", "El canal simulador exige una serie con prefijo SIM (ejemplo: SIM1 o SIM01).");

        var numero = NormalizarNumero(dto.Numero);
        if (string.IsNullOrWhiteSpace(numero))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "NUMERO_OBLIGATORIO", "El número del comprobante es obligatorio.");

        var ruc = (dto.RucProveedor ?? string.Empty).Trim();
        if (ruc.Length != 11 || !ruc.All(char.IsDigit))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "RUC_INVALIDO", "El RucProveedor debe contener 11 dígitos.");

        if (string.IsNullOrWhiteSpace(dto.MonedaCodigo))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "MONEDA_OBLIGATORIA", "La moneda del comprobante es obligatoria.");

        if (dto.Lineas is null || dto.Lineas.Count == 0)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "LINEAS_OBLIGATORIAS", "Debe especificar al menos una línea en la factura simulada.");

        if (dto.Lineas.Any(l => string.IsNullOrWhiteSpace(l.CodigoProducto) || l.Cantidad <= 0m || l.PrecioUnitario < 0m))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "LINEA_INVALIDA", "Cada línea debe indicar CodigoProducto, Cantidad > 0 y PrecioUnitario >= 0.");

        if (dto.Subtotal < 0m || dto.Impuesto < 0m || dto.ImporteTotal <= 0m)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "IMPORTES_INVALIDOS", "Los importes de cabecera deben ser válidos y el ImporteTotal mayor a cero.");

        var fechaEmision = dto.FechaEmision == default ? HoraPeru.Hoy() : dto.FechaEmision;
        var recepcionIds = (dto.RecepcionIds ?? [])
            .Concat(dto.RecepcionId.HasValue ? [dto.RecepcionId.Value] : [])
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        var normalizada = new FacturaProveedorNormalizadaDto
        {
            CanalOrigen = CanalSimulador,
            EsDocumentoSimulado = true,
            RucEmisor = ruc,
            ProveedorIdSolicitado = dto.ProveedorId,
            TipoComprobanteCodigo = string.IsNullOrWhiteSpace(dto.TipoComprobanteCodigo) ? "FACTURA" : dto.TipoComprobanteCodigo.Trim().ToUpperInvariant(),
            Serie = serie,
            Numero = numero,
            FechaEmision = fechaEmision,
            FechaVencimiento = dto.FechaVencimiento,
            MonedaCodigo = dto.MonedaCodigo.Trim().ToUpperInvariant(),
            TipoCambioSolicitado = dto.TipoCambio,
            BaseGravada = dto.BaseGravada > 0m || dto.BaseExonerada > 0m || dto.BaseInafecta > 0m
                ? dto.BaseGravada
                : (dto.Impuesto > 0m ? dto.Subtotal : 0m),
            BaseExonerada = dto.BaseExonerada > 0m || dto.BaseGravada > 0m || dto.BaseInafecta > 0m
                ? dto.BaseExonerada
                : (dto.Impuesto == 0m ? dto.Subtotal : 0m),
            BaseInafecta = dto.BaseInafecta,
            Subtotal = dto.Subtotal,
            DescuentoTotal = dto.DescuentoTotal,
            Impuesto = dto.Impuesto,
            ImporteTotal = dto.ImporteTotal,
            OrdenCompraIdSolicitada = dto.OrdenCompraId,
            RecepcionIdsSolicitadas = recepcionIds,
            SucursalIdSolicitada = dto.SucursalId,
            EstadoFirmaDigital = "NO_APLICA",
            EstadoSunatCdr = "NO_APLICA",
            Lineas = dto.Lineas.Select((l, idx) =>
            {
                var sub = l.Subtotal > 0m ? l.Subtotal : Math.Round(l.Cantidad * l.PrecioUnitario - l.Descuento, 2);
                var pct = l.PorcentajeImpuesto >= 0m ? l.PorcentajeImpuesto : (dto.Impuesto > 0m ? 18m : 0m);
                var imp = l.ImporteImpuesto > 0m ? l.ImporteImpuesto : Math.Round(sub * pct / 100m, 2);
                var tot = l.ImporteTotal > 0m ? l.ImporteTotal : Math.Round(sub + imp, 2);
                return new FacturaProveedorNormalizadaLineaDto
                {
                    NumeroLinea = idx + 1,
                    CodigoProducto = l.CodigoProducto.Trim(),
                    Descripcion = string.IsNullOrWhiteSpace(l.Descripcion) ? l.CodigoProducto.Trim() : l.Descripcion.Trim(),
                    Cantidad = l.Cantidad,
                    PrecioUnitario = l.PrecioUnitario,
                    Descuento = l.Descuento,
                    Subtotal = sub,
                    PorcentajeImpuesto = pct,
                    ImporteImpuesto = imp,
                    ImporteTotal = tot,
                    RecepcionDetalleIdSolicitado = l.RecepcionDetalleId
                };
            }).ToList()
        };

        return await SimularNormalizadaAsync(normalizada, cdrExtraido: null, usuarioId, cancellationToken);
    }

    private async Task<SimulacionFacturaProveedorRespuestaDto> SimularNormalizadaAsync(
        FacturaProveedorNormalizadaDto dto,
        CdrXmlExtraido? cdrExtraido,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var diferencias = new List<DiferenciaSimulacionFacturaDto>();
        var observaciones = new List<string>();

        void AgregarDiferencia(string codigo, string severidad, string campo, string mensaje, string? esperado = null, string? documento = null)
        {
            diferencias.Add(new DiferenciaSimulacionFacturaDto
            {
                Codigo = codigo,
                Severidad = severidad,
                Campo = campo,
                Mensaje = mensaje,
                ValorEsperado = esperado,
                ValorDocumento = documento
            });
            observaciones.Add(mensaje);
        }

        // 1. Proveedor
        var proveedor = await _context.Proveedor
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Ruc == dto.RucEmisor && p.Habilitado, cancellationToken);

        if (proveedor is null)
        {
            AgregarDiferencia("PROVEEDOR_NO_IDENTIFICADO", "ERROR", "rucEmisor",
                $"No existe un proveedor habilitado con RUC {dto.RucEmisor}.", null, dto.RucEmisor);
        }
        else if (dto.ProveedorIdSolicitado.HasValue && dto.ProveedorIdSolicitado.Value != proveedor.ProveedorId)
        {
            AgregarDiferencia("PROVEEDOR_INCONSISTENTE", "ERROR", "proveedorId",
                $"El proveedorId ({dto.ProveedorIdSolicitado.Value}) no corresponde al RUC {dto.RucEmisor}.",
                proveedor.ProveedorId.ToString(), dto.ProveedorIdSolicitado.Value.ToString());
        }

        // 2. Tipo de comprobante
        var tipoComp = await _context.TipoComprobante
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Habilitado &&
                (t.TipoComprobanteCodigo == dto.TipoComprobanteCodigo || t.CodigoSunat == dto.TipoComprobanteCodigo),
                cancellationToken);

        var tipoCodigoResuelto = tipoComp?.TipoComprobanteCodigo ?? dto.TipoComprobanteCodigo;
        if (tipoComp is null)
        {
            AgregarDiferencia("TIPO_COMPROBANTE_INVALIDO", "ERROR", "tipoComprobanteCodigo",
                $"El tipo de comprobante '{dto.TipoComprobanteCodigo}' no está registrado o habilitado.", null, dto.TipoComprobanteCodigo);
        }

        // 3. Duplicidad por hash y por proveedor/tipo/serie/número
        var duplicadoHash = dto.CanalOrigen == CanalXml
            && !string.IsNullOrWhiteSpace(dto.HashSha256Xml)
            && await _context.DocumentoProveedorRecibido.AsNoTracking()
                .AnyAsync(d => d.HashSha256 == dto.HashSha256Xml, cancellationToken);

        if (duplicadoHash)
        {
            AgregarDiferencia("HASH_XML_DUPLICADO", "ERROR", "hashSha256",
                "Ya existe un documento XML registrado con el mismo hash SHA-256.", null, dto.HashSha256Xml);
        }

        var numSinCeros = dto.Numero.TrimStart('0');
        var duplicadoSerieNumero = proveedor is not null
            && await _context.ComprobanteProveedor.AsNoTracking()
                .AnyAsync(c => c.Habilitado
                    && c.ProveedorId == proveedor.ProveedorId
                    && c.TipoComprobanteCodigo == tipoCodigoResuelto
                    && c.Serie == dto.Serie
                    && (c.Numero == dto.Numero || (!string.IsNullOrEmpty(numSinCeros) && c.Numero == numSinCeros)),
                    cancellationToken);

        if (duplicadoSerieNumero)
        {
            AgregarDiferencia("COMPROBANTE_DUPLICADO", "ERROR", "serieNumero",
                $"Ya existe un comprobante registrado ({tipoCodigoResuelto} {dto.Serie}-{dto.Numero}) para el proveedor {dto.RucEmisor}.",
                null, $"{dto.Serie}-{dto.Numero}");
        }

        // 4. Sucursal explícita solicitada
        if (dto.SucursalIdSolicitada.HasValue)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalIdSolicitada.Value, cancellationToken);
        }

        // 5. Resolver OC y recepciones explícitas / propuestas
        OrdenCompra? ordenCompra = null;
        if (dto.OrdenCompraIdSolicitada.HasValue)
        {
            ordenCompra = await _context.OrdenCompra
                .AsNoTracking()
                .Include(o => o.Detalles)
                .Include(o => o.CondicionPago)
                .FirstOrDefaultAsync(o => o.Id == dto.OrdenCompraIdSolicitada.Value && o.Habilitado, cancellationToken);

            if (ordenCompra is null)
                throw new IngresoFacturaProveedorException(StatusCodes.Status404NotFound, "ORDEN_COMPRA_NO_ENCONTRADA", $"La orden de compra {dto.OrdenCompraIdSolicitada.Value} no existe o no está habilitada.");
        }
        else if (!string.IsNullOrWhiteSpace(dto.NumeroOrdenCompraReferencia))
        {
            ordenCompra = await _context.OrdenCompra
                .AsNoTracking()
                .Include(o => o.Detalles)
                .Include(o => o.CondicionPago)
                .FirstOrDefaultAsync(o => o.Numero == dto.NumeroOrdenCompraReferencia && o.Habilitado, cancellationToken);

            if (ordenCompra is null)
            {
                AgregarDiferencia("OC_REFERENCIA_NO_ENCONTRADA", "ERROR", "ordenCompra",
                    $"La orden de compra referenciada '{dto.NumeroOrdenCompraReferencia}' no existe.", null, dto.NumeroOrdenCompraReferencia);
            }
        }

        List<Recepcion> recepcionesVinculadas = [];
        if (dto.RecepcionIdsSolicitadas.Count > 0)
        {
            recepcionesVinculadas = await _context.Recepcion
                .AsNoTracking()
                .Include(r => r.Sucursal)
                .Include(r => r.OrdenCompra).ThenInclude(o => o.Detalles)
                .Include(r => r.OrdenCompra).ThenInclude(o => o.CondicionPago)
                .Include(r => r.Detalles).ThenInclude(d => d.Producto)
                .Where(r => dto.RecepcionIdsSolicitadas.Contains(r.Id) && r.Habilitado)
                .ToListAsync(cancellationToken);

            if (recepcionesVinculadas.Count != dto.RecepcionIdsSolicitadas.Count)
            {
                var encontradas = recepcionesVinculadas.Select(r => r.Id).ToHashSet();
                var faltante = dto.RecepcionIdsSolicitadas.First(id => !encontradas.Contains(id));
                throw new IngresoFacturaProveedorException(StatusCodes.Status404NotFound, "RECEPCION_NO_ENCONTRADA", $"La recepción {faltante} no existe o no está habilitada.");
            }
        }
        else if (dto.ReferenciasRecepcion.Count > 0)
        {
            var refs = dto.ReferenciasRecepcion;
            recepcionesVinculadas = await _context.Recepcion
                .AsNoTracking()
                .Include(r => r.Sucursal)
                .Include(r => r.OrdenCompra).ThenInclude(o => o.Detalles)
                .Include(r => r.OrdenCompra).ThenInclude(o => o.CondicionPago)
                .Include(r => r.Detalles).ThenInclude(d => d.Producto)
                .Where(r => r.Habilitado &&
                    (refs.Contains(r.Numero) || refs.Contains(r.SerieGuia + "-" + r.NumeroGuia)))
                .ToListAsync(cancellationToken);

            if (recepcionesVinculadas.Count == 0)
            {
                AgregarDiferencia("RECEPCION_REFERENCIA_NO_ENCONTRADA", "ERROR", "recepciones",
                    $"No se encontraron recepciones para las referencias: {string.Join(", ", refs)}.", null, string.Join(", ", refs));
            }
        }

        // Proponer recepciones confirmadas con saldo pendiente
        var recepcionesPropuestas = await _daRecepcion.ListarPendientesFacturacionAsync(
            dto.SucursalIdSolicitada,
            proveedor?.ProveedorId,
            ordenCompra?.Id,
            null,
            cancellationToken);

        if (recepcionesVinculadas.Count == 0 && dto.ReferenciasRecepcion.Count == 0 && recepcionesPropuestas.Count > 0)
        {
            var propuestasIds = ordenCompra is not null
                ? recepcionesPropuestas.Where(p => p.OrdenCompraId == ordenCompra.Id).Select(p => p.RecepcionId).ToList()
                : (recepcionesPropuestas.Select(p => p.OrdenCompraId).Distinct().Count() == 1
                    ? recepcionesPropuestas.Select(p => p.RecepcionId).ToList()
                    : []);

            if (propuestasIds.Count > 0)
            {
                recepcionesVinculadas = await _context.Recepcion
                    .AsNoTracking()
                    .Include(r => r.Sucursal)
                    .Include(r => r.OrdenCompra).ThenInclude(o => o.Detalles)
                    .Include(r => r.OrdenCompra).ThenInclude(o => o.CondicionPago)
                    .Include(r => r.Detalles).ThenInclude(d => d.Producto)
                    .Where(r => propuestasIds.Contains(r.Id) && r.Habilitado)
                    .ToListAsync(cancellationToken);
            }
        }

        if (ordenCompra is null && recepcionesVinculadas.Count > 0)
        {
            ordenCompra = recepcionesVinculadas[0].OrdenCompra;
        }

        // 6. Validar sucursal y alcance territorial (403 si fuera de alcance o conflicto de sucursal)
        var sucursalesDetectadas = recepcionesVinculadas
            .Select(r => r.SucursalId)
            .Concat([ordenCompra?.SucursalId])
            .Where(s => s.HasValue)
            .Select(s => s!.Value)
            .Distinct()
            .ToList();

        if (sucursalesDetectadas.Count > 1)
        {
            AgregarDiferencia("SUCURSALES_MULTIPLES_INCOMPATIBLES", "ERROR", "sucursalId",
                "Las recepciones y orden de compra seleccionadas pertenecen a distintas sucursales.");
        }

        var sucursalIdResuelta = dto.SucursalIdSolicitada
            ?? (sucursalesDetectadas.Count == 1 ? sucursalesDetectadas[0] : (int?)null);

        foreach (var suc in sucursalesDetectadas)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(suc, cancellationToken);
        }

        if (sucursalIdResuelta.HasValue)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(sucursalIdResuelta.Value, cancellationToken);
            if (dto.SucursalIdSolicitada.HasValue && sucursalesDetectadas.Any(s => s != dto.SucursalIdSolicitada.Value))
            {
                throw new IngresoFacturaProveedorException(StatusCodes.Status403Forbidden, "SUCURSAL_NO_AUTORIZADA_RECURSO",
                    "La sucursal solicitada no coincide con la sucursal de la orden de compra o recepción.");
            }
        }

        string? sucursalNombre = recepcionesVinculadas.Select(r => r.Sucursal?.Nombre).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
        if (sucursalNombre is null && sucursalIdResuelta.HasValue)
        {
            sucursalNombre = await _context.Sucursal.AsNoTracking()
                .Where(s => s.Id == sucursalIdResuelta.Value)
                .Select(s => s.Nombre)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // 7. Compatibilidad OC y recepciones
        bool ocCompatible = ordenCompra is not null;
        if (ordenCompra is null)
        {
            AgregarDiferencia("OC_REQUERIDA", "ERROR", "ordenCompraId",
                "No se pudo identificar una orden de compra asociada al comprobante.");
        }
        else if (proveedor is not null && ordenCompra.ProveedorId != proveedor.ProveedorId)
        {
            ocCompatible = false;
            AgregarDiferencia("OC_PROVEEDOR_INCOMPATIBLE", "ERROR", "ordenCompraId",
                $"La orden de compra {ordenCompra.Numero} pertenece a otro proveedor.",
                ordenCompra.ProveedorId.ToString(), proveedor.ProveedorId.ToString());
        }

        bool recepcionesCompatibles = recepcionesVinculadas.Count > 0;
        if (recepcionesVinculadas.Count == 0)
        {
            AgregarDiferencia("RECEPCION_REQUERIDA", "ERROR", "recepcionIds",
                "No existe ninguna recepción confirmada pendiente asociada al comprobante.");
        }
        else
        {
            foreach (var rec in recepcionesVinculadas)
            {
                if (rec.Estado != EstadoRecepcion.Conforme)
                {
                    recepcionesCompatibles = false;
                    AgregarDiferencia("RECEPCION_ESTADO_INCOMPATIBLE", "ERROR", "recepcionIds",
                        $"La recepción {rec.Numero} está en estado '{rec.Estado}' y debe estar 'Conforme'.",
                        nameof(EstadoRecepcion.Conforme), rec.Estado.ToString());
                }

                if (ordenCompra is not null && rec.OrdenCompraId != ordenCompra.Id)
                {
                    recepcionesCompatibles = false;
                    AgregarDiferencia("RECEPCION_OC_INCOMPATIBLE", "ERROR", "recepcionIds",
                        $"La recepción {rec.Numero} no pertenece a la orden de compra {ordenCompra.Numero}.",
                        ordenCompra.Numero, rec.OrdenCompraId.ToString());
                }

                if (proveedor is not null && rec.ProveedorId != proveedor.ProveedorId)
                {
                    recepcionesCompatibles = false;
                    AgregarDiferencia("RECEPCION_PROVEEDOR_INCOMPATIBLE", "ERROR", "recepcionIds",
                        $"La recepción {rec.Numero} pertenece a otro proveedor.",
                        proveedor.ProveedorId.ToString(), rec.ProveedorId.ToString());
                }
            }
        }

        // 8. Moneda y Tipo de Cambio
        var monedaHabilitada = await _context.Moneda.AsNoTracking()
            .AnyAsync(m => m.MonedaCodigo == dto.MonedaCodigo && m.Habilitada, cancellationToken);

        if (!monedaHabilitada)
        {
            AgregarDiferencia("MONEDA_NO_HABILITADA", "ERROR", "monedaCodigo",
                $"La moneda '{dto.MonedaCodigo}' no está registrada o habilitada.");
        }

        var monedaCoincide = ordenCompra is null
            || string.Equals(ordenCompra.MonedaCodigo, dto.MonedaCodigo, StringComparison.OrdinalIgnoreCase);

        if (!monedaCoincide && ordenCompra is not null)
        {
            AgregarDiferencia("MONEDA_INCOMPATIBLE_OC", "ERROR", "monedaCodigo",
                $"La moneda del comprobante ({dto.MonedaCodigo}) no coincide con la moneda de la OC ({ordenCompra.MonedaCodigo}).",
                ordenCompra.MonedaCodigo, dto.MonedaCodigo);
        }

        var tipoCambio = await ResolverTipoCambioAsync(dto.MonedaCodigo, dto.FechaEmision, dto.TipoCambioSolicitado, ordenCompra?.TipoCambio, cancellationToken);
        if (tipoCambio <= 0m)
        {
            AgregarDiferencia("TIPO_CAMBIO_NO_DISPONIBLE", "ERROR", "tipoCambio",
                $"No existe tipo de cambio válido para la moneda {dto.MonedaCodigo} a la fecha {dto.FechaEmision:yyyy-MM-dd}.");
            tipoCambio = 1m;
        }

        var importeTotalBase = Math.Round(dto.ImporteTotal * tipoCambio, 2);

        // 9. Productos, saldos por RecepcionDetalle, precios, cuadres aritméticos e IGV
        var skus = dto.Lineas.Select(l => l.CodigoProducto).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var productosDb = await _context.Producto.AsNoTracking()
            .Where(p => skus.Contains(p.SKU) && p.Habilitado)
            .ToDictionaryAsync(p => p.SKU, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var recDetalleIdsAll = recepcionesVinculadas
            .SelectMany(r => r.Detalles.Where(d => d.Habilitado && (d.CantidadAceptada ?? 0m) > 0m).Select(d => d.Id))
            .Distinct()
            .ToList();

        var facturadoPrevioRows = recDetalleIdsAll.Count == 0
            ? []
            : await _context.ComprobanteProveedorDetalle.AsNoTracking()
                .Where(d => d.RecepcionDetalleId.HasValue
                    && recDetalleIdsAll.Contains(d.RecepcionDetalleId.Value)
                    && d.ComprobanteProveedor.Habilitado)
                .Select(d => new { Id = d.RecepcionDetalleId!.Value, d.Cantidad })
                .ToListAsync(cancellationToken);

        var facturadoPrevio = facturadoPrevioRows
            .GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Cantidad));

        // Copia mutable de saldo restante por RecepcionDetalle para asignar líneas durante la simulación
        var saldosDisponibles = recepcionesVinculadas
            .SelectMany(r => r.Detalles.Where(d => d.Habilitado && (d.CantidadAceptada ?? 0m) > 0m)
                .Select(d => new SaldoDetalleTracker
                {
                    RecepcionId = r.Id,
                    RecepcionDetalleId = d.Id,
                    OrdenCompraDetalleId = d.OrdenCompraDetalleId,
                    ProductoId = d.ProductoId,
                    PrecioUnitarioOc = d.PrecioUnitarioOC > 0m
                        ? d.PrecioUnitarioOC
                        : (ordenCompra?.Detalles.FirstOrDefault(od => od.Id == d.OrdenCompraDetalleId)?.PrecioUnitario ?? 0m),
                    CantidadOrdenada = ordenCompra?.Detalles.FirstOrDefault(od => od.Id == d.OrdenCompraDetalleId)?.CantidadOrdenada ?? d.CantidadOC,
                    PorcentajeImpuestoOc = ordenCompra?.Detalles.FirstOrDefault(od => od.Id == d.OrdenCompraDetalleId)?.PorcentajeImpuesto ?? 18m,
                    SaldoDisponible = Math.Max(0m, Math.Round((d.CantidadAceptada ?? 0m) - facturadoPrevio.GetValueOrDefault(d.Id, 0m), 4))
                }))
            .ToList();

        var lineasRespuesta = new List<SimulacionLineaValidadaDto>();
        var asignacionesPersistencia = new List<AsignacionLineaRecepcionPlan>();
        bool productosIdentificados = true;
        bool cantidadesValidas = true;
        bool preciosCoinciden = true;
        bool esFacturacionParcial = false;
        decimal sumaSubtotalesLineas = 0m;
        decimal igvEsperadoTotal = 0m;

        foreach (var linea in dto.Lineas)
        {
            productosDb.TryGetValue(linea.CodigoProducto, out var prod);
            if (prod is null)
            {
                productosIdentificados = false;
                AgregarDiferencia("SKU_NO_IDENTIFICADO", "ERROR", $"lineas[{linea.NumeroLinea}].codigoProducto",
                    $"El SKU '{linea.CodigoProducto}' en la línea {linea.NumeroLinea} no existe o está deshabilitado.",
                    null, linea.CodigoProducto);
            }

            var subCalculado = Math.Round(linea.Cantidad * linea.PrecioUnitario - linea.Descuento, 2);
            if (Math.Abs(subCalculado - Math.Round(linea.Subtotal, 2)) > 0.02m)
            {
                AgregarDiferencia("LINEA_SUBTOTAL_INCONSISTENTE", "ERROR", $"lineas[{linea.NumeroLinea}].subtotal",
                    $"La línea {linea.NumeroLinea} ({linea.CodigoProducto}) tiene subtotal {linea.Subtotal:0.00}, esperado {subCalculado:0.00}.",
                    subCalculado.ToString("0.00"), linea.Subtotal.ToString("0.00"));
            }

            sumaSubtotalesLineas += Math.Round(linea.Subtotal, 2);

            List<SaldoDetalleTracker> candidatos = [];
            if (prod is not null)
            {
                candidatos = saldosDisponibles
                    .Where(s => s.ProductoId == prod.Id && (!linea.RecepcionDetalleIdSolicitado.HasValue || s.RecepcionDetalleId == linea.RecepcionDetalleIdSolicitado.Value))
                    .ToList();

                if (linea.RecepcionDetalleIdSolicitado.HasValue && candidatos.Count == 0)
                {
                    cantidadesValidas = false;
                    AgregarDiferencia("RECEPCION_DETALLE_INCOMPATIBLE", "ERROR", $"lineas[{linea.NumeroLinea}].recepcionDetalleId",
                        $"El RecepcionDetalleId {linea.RecepcionDetalleIdSolicitado.Value} no pertenece a las recepciones vinculadas o no corresponde al SKU '{linea.CodigoProducto}'.");
                }
            }

            var saldoProducto = candidatos.Sum(c => c.SaldoDisponible);
            var primerCandidato = candidatos.FirstOrDefault();
            var ocDetalle = ordenCompra?.Detalles.FirstOrDefault(od => prod is not null && od.ProductoId == prod.Id && (primerCandidato is null || od.Id == primerCandidato.OrdenCompraDetalleId));
            var precioOc = primerCandidato?.PrecioUnitarioOc ?? ocDetalle?.PrecioUnitario;
            var pctIgvEsperado = primerCandidato?.PorcentajeImpuestoOc ?? ocDetalle?.PorcentajeImpuesto ?? linea.PorcentajeImpuesto;

            igvEsperadoTotal += Math.Round(linea.Subtotal * (pctIgvEsperado / 100m), 2);

            if (prod is not null && candidatos.Count == 0 && recepcionesCompatibles)
            {
                cantidadesValidas = false;
                AgregarDiferencia("PRODUCTO_NO_RECEPCIONADO", "ERROR", $"lineas[{linea.NumeroLinea}].codigoProducto",
                    $"El producto '{linea.CodigoProducto}' no figura en las recepciones vinculadas.");
            }
            else if (prod is not null && Math.Round(linea.Cantidad, 4) > Math.Round(saldoProducto, 4))
            {
                cantidadesValidas = false;
                AgregarDiferencia("CANTIDAD_EXCEDE_SALDO_RECEPCION", "ERROR", $"lineas[{linea.NumeroLinea}].cantidad",
                    $"La cantidad facturada ({linea.Cantidad:0.###}) de '{linea.CodigoProducto}' excede el saldo pendiente aceptado en recepción ({saldoProducto:0.###}).",
                    saldoProducto.ToString("0.###"), linea.Cantidad.ToString("0.###"));
            }

            bool coincidePrecioLinea = precioOc.HasValue && Math.Round(linea.PrecioUnitario, 6) == Math.Round(precioOc.Value, 6);
            if (precioOc.HasValue && !coincidePrecioLinea)
            {
                preciosCoinciden = false;
                AgregarDiferencia("DIFERENCIA_PRECIO_UNITARIO", "OBSERVACION", $"lineas[{linea.NumeroLinea}].precioUnitario",
                    $"El precio unitario de '{linea.CodigoProducto}' ({linea.PrecioUnitario:0.0000}) difiere del precio de la OC ({precioOc.Value:0.0000}). La validación de tres vías quedará OBSERVADA.",
                    precioOc.Value.ToString("0.0000"), linea.PrecioUnitario.ToString("0.0000"));
            }

            // Distribuir cantidad entre recepciones participantes
            decimal porAsignar = linea.Cantidad;
            foreach (var cand in candidatos.Where(c => c.SaldoDisponible > 0m))
            {
                if (porAsignar <= 0m) break;
                var asignado = Math.Min(porAsignar, cand.SaldoDisponible);
                cand.SaldoDisponible = Math.Round(cand.SaldoDisponible - asignado, 4);
                porAsignar = Math.Round(porAsignar - asignado, 4);

                var factor = linea.Cantidad > 0m ? asignado / linea.Cantidad : 1m;
                var subSeg = Math.Round(linea.Subtotal * factor, 2);
                var impSeg = Math.Round(linea.ImporteImpuesto * factor, 2);
                var totSeg = Math.Round(subSeg + impSeg, 2);

                asignacionesPersistencia.Add(new AsignacionLineaRecepcionPlan
                {
                    ProductoId = prod!.Id,
                    CodigoProducto = linea.CodigoProducto,
                    Descripcion = linea.Descripcion,
                    OrdenCompraDetalleId = cand.OrdenCompraDetalleId,
                    RecepcionDetalleId = cand.RecepcionDetalleId,
                    Cantidad = asignado,
                    PrecioUnitario = linea.PrecioUnitario,
                    Subtotal = subSeg,
                    PorcentajeImpuesto = pctIgvEsperado,
                    ImporteImpuesto = impSeg,
                    ImporteTotal = totSeg
                });
            }

            if (porAsignar > 0m && prod is not null && ocDetalle is not null && primerCandidato is null)
            {
                // Caso sin recepción compatible (para diagnóstico de simulación; PuedeConfirmar será false)
                asignacionesPersistencia.Add(new AsignacionLineaRecepcionPlan
                {
                    ProductoId = prod.Id,
                    CodigoProducto = linea.CodigoProducto,
                    Descripcion = linea.Descripcion,
                    OrdenCompraDetalleId = ocDetalle.Id,
                    RecepcionDetalleId = null,
                    Cantidad = porAsignar,
                    PrecioUnitario = linea.PrecioUnitario,
                    Subtotal = Math.Round(linea.Subtotal, 2),
                    PorcentajeImpuesto = pctIgvEsperado,
                    ImporteImpuesto = Math.Round(linea.ImporteImpuesto, 2),
                    ImporteTotal = Math.Round(linea.ImporteTotal, 2)
                });
            }

            lineasRespuesta.Add(new SimulacionLineaValidadaDto
            {
                NumeroLinea = linea.NumeroLinea,
                CodigoProducto = linea.CodigoProducto,
                Descripcion = linea.Descripcion,
                ProductoId = prod?.Id,
                ProductoNombre = prod?.Nombre,
                OrdenCompraDetalleId = primerCandidato?.OrdenCompraDetalleId ?? ocDetalle?.Id,
                RecepcionId = primerCandidato?.RecepcionId,
                RecepcionDetalleId = primerCandidato?.RecepcionDetalleId,
                CantidadDocumento = linea.Cantidad,
                SaldoPendienteRecepcion = candidatos.Count > 0 ? saldoProducto : null,
                CantidadOrdenadaOc = primerCandidato?.CantidadOrdenada ?? ocDetalle?.CantidadOrdenada,
                PrecioDocumento = linea.PrecioUnitario,
                PrecioOrdenCompra = precioOc,
                Subtotal = Math.Round(linea.Subtotal, 2),
                PorcentajeImpuesto = linea.PorcentajeImpuesto,
                ImporteImpuesto = Math.Round(linea.ImporteImpuesto, 2),
                ImporteTotal = Math.Round(linea.ImporteTotal, 2),
                CoincideCantidadExacta = candidatos.Count > 0 && Math.Round(linea.Cantidad, 4) == Math.Round(saldoProducto, 4),
                ExcedeSaldoRecepcion = candidatos.Count > 0 && Math.Round(linea.Cantidad, 4) > Math.Round(saldoProducto, 4),
                CoincidePrecio = coincidePrecioLinea
            });
        }

        if (saldosDisponibles.Any(s => s.SaldoDisponible > 0m) && cantidadesValidas && recepcionesCompatibles)
        {
            esFacturacionParcial = true;
            AgregarDiferencia("FACTURACION_PARCIAL_RECEPCION", "ADVERTENCIA", "lineas",
                "El comprobante cubre parcialmente el saldo pendiente aceptado de la recepción.");
        }

        // 10. Validar totales e IGV
        var subtotalEsperado = Math.Round(sumaSubtotalesLineas - dto.DescuentoTotal, 2);
        bool subtotalCuadra = Math.Abs(subtotalEsperado - Math.Round(dto.Subtotal, 2)) <= 0.02m;
        bool totalCuadra = Math.Abs(Math.Round(dto.Subtotal + dto.Impuesto, 2) - Math.Round(dto.ImporteTotal, 2)) <= 0.02m;
        bool totalesCuadran = subtotalCuadra && totalCuadra;

        if (!subtotalCuadra)
        {
            AgregarDiferencia("SUBTOTAL_NO_CUADRA", "ERROR", "subtotal",
                $"El subtotal del documento ({dto.Subtotal:0.00}) no coincide con la suma de líneas menos descuentos ({subtotalEsperado:0.00}).",
                subtotalEsperado.ToString("0.00"), dto.Subtotal.ToString("0.00"));
        }

        if (!totalCuadra)
        {
            var totEsp = Math.Round(dto.Subtotal + dto.Impuesto, 2);
            AgregarDiferencia("TOTAL_NO_CUADRA", "ERROR", "importeTotal",
                $"Subtotal + IGV ({totEsp:0.00}) no coincide con ImporteTotal ({dto.ImporteTotal:0.00}).",
                totEsp.ToString("0.00"), dto.ImporteTotal.ToString("0.00"));
        }

        igvEsperadoTotal = Math.Round(igvEsperadoTotal, 2);
        bool igvValido = Math.Abs(igvEsperadoTotal - Math.Round(dto.Impuesto, 2)) <= 0.02m;
        if (!igvValido)
        {
            AgregarDiferencia("IGV_INCORRECTO", "ERROR", "impuesto",
                $"El IGV del documento ({dto.Impuesto:0.00}) no coincide con el IGV esperado ({igvEsperadoTotal:0.00}).",
                igvEsperadoTotal.ToString("0.00"), dto.Impuesto.ToString("0.00"));
        }

        // 11. CDR adjunto en simulación (si vino)
        bool cdrCompatible = true;
        if (cdrExtraido is not null)
        {
            if (!string.IsNullOrWhiteSpace(cdrExtraido.DocumentReferenceId) &&
                !string.Equals(cdrExtraido.DocumentReferenceId.Trim(), $"{dto.Serie}-{dto.Numero}", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(cdrExtraido.DocumentReferenceId.Trim(), $"{dto.Serie}-{dto.Numero.TrimStart('0')}", StringComparison.OrdinalIgnoreCase))
            {
                cdrCompatible = false;
                AgregarDiferencia("CDR_NO_CORRESPONDE_COMPROBANTE", "ERROR", "archivoCdr",
                    $"El CDR adjunto corresponde a '{cdrExtraido.DocumentReferenceId}' y no al comprobante '{dto.Serie}-{dto.Numero}'.",
                    $"{dto.Serie}-{dto.Numero}", cdrExtraido.DocumentReferenceId);
            }

            if (cdrExtraido.ResponseCode != "0")
            {
                observaciones.Add($"El CDR adjunto registra código de respuesta '{cdrExtraido.ResponseCode}' ({cdrExtraido.Description ?? "sin descripción"}).");
            }
        }

        if (dto.CanalOrigen == CanalXml)
        {
            observaciones.Add(dto.ContieneFirmaDigital
                ? "Firma digital XML detectada (PRESENTE_NO_VERIFICADA: no verificada criptográficamente)."
                : "El XML no contiene firma digital (SIN_FIRMA).");

            if (cdrExtraido is null)
                observaciones.Add("Sin evidencia CDR SUNAT adjunta (no se declara aceptación SUNAT).");
        }

        bool puedeConfirmar = proveedor is not null
            && tipoComp is not null
            && !duplicadoHash
            && !duplicadoSerieNumero
            && sucursalIdResuelta.HasValue
            && ocCompatible
            && recepcionesCompatibles
            && monedaHabilitada
            && monedaCoincide
            && tipoCambio > 0m
            && productosIdentificados
            && cantidadesValidas
            && totalesCuadran
            && igvValido
            && cdrCompatible
            && !diferencias.Any(d => d.Severidad == "ERROR");

        var resultadoTresVias = !puedeConfirmar
            ? "BLOQUEADO"
            : (!preciosCoinciden ? "OBSERVADO" : "CONFORME");

        var payloadPersistido = new PayloadSimulacionInterno
        {
            Normalizada = dto,
            TipoComprobanteCodigoResuelto = tipoCodigoResuelto,
            ProveedorId = proveedor?.ProveedorId,
            SucursalId = sucursalIdResuelta,
            OrdenCompraId = ordenCompra?.Id,
            RecepcionIds = recepcionesVinculadas.Select(r => r.Id).Distinct().ToList(),
            TipoCambioResuelto = tipoCambio,
            Asignaciones = asignacionesPersistencia
        };

        var payloadJson = JsonSerializer.Serialize(payloadPersistido, JsonOpts);
        var expiraEnUtc = DateTime.UtcNow.AddMinutes(Math.Max(1, _options.MinutosExpiracionSimulacion));
        var simulacionId = Guid.NewGuid();
        var hashIntegridad = CalcularHashIntegridad(simulacionId, usuarioId, payloadJson);

        var respuesta = new SimulacionFacturaProveedorRespuestaDto
        {
            SimulacionId = simulacionId,
            HashContenidoValidado = hashIntegridad,
            CanalOrigen = dto.CanalOrigen,
            EsDocumentoSimulado = dto.EsDocumentoSimulado,
            EstadoSimulacion = "VIGENTE",
            ExpiraEnUtc = expiraEnUtc,
            ProveedorId = proveedor?.ProveedorId,
            RucEmisor = dto.RucEmisor,
            RazonSocialProveedor = proveedor?.RazonSocial ?? dto.RazonSocialEmisor,
            ProveedorValido = proveedor is not null,
            DuplicadoPorHash = duplicadoHash,
            DuplicadoPorSerieNumero = duplicadoSerieNumero,
            TipoComprobanteCodigo = tipoCodigoResuelto,
            Serie = dto.Serie,
            Numero = dto.Numero,
            FechaEmision = dto.FechaEmision,
            FechaVencimiento = dto.FechaVencimiento,
            SucursalId = sucursalIdResuelta,
            SucursalNombre = sucursalNombre,
            OrdenCompraId = ordenCompra?.Id,
            NumeroOrdenCompra = ordenCompra?.Numero ?? dto.NumeroOrdenCompraReferencia,
            RecepcionIds = recepcionesVinculadas.Select(r => r.Id).Distinct().ToList(),
            NumerosRecepcion = recepcionesVinculadas.Select(r => r.Numero).Distinct().ToList(),
            RecepcionesPropuestas = recepcionesPropuestas,
            MonedaCodigo = dto.MonedaCodigo,
            TipoCambio = tipoCambio,
            BaseGravada = Math.Round(dto.BaseGravada, 2),
            BaseExonerada = Math.Round(dto.BaseExonerada, 2),
            BaseInafecta = Math.Round(dto.BaseInafecta, 2),
            Subtotal = Math.Round(dto.Subtotal, 2),
            DescuentoTotal = Math.Round(dto.DescuentoTotal, 2),
            Impuesto = Math.Round(dto.Impuesto, 2),
            ImporteTotal = Math.Round(dto.ImporteTotal, 2),
            ImporteTotalMonedaBase = importeTotalBase,
            IgvValido = igvValido,
            TotalesCuadran = totalesCuadran,
            CantidadesValidas = cantidadesValidas,
            PreciosCoinciden = preciosCoinciden,
            EsFacturacionParcial = esFacturacionParcial,
            ResultadoEsperadoTresVias = resultadoTresVias,
            PuedeConfirmar = puedeConfirmar,
            NombreArchivoXml = dto.NombreArchivoXml,
            TamanoBytesXml = dto.TamanoBytesXml,
            HashSha256Xml = dto.HashSha256Xml,
            ContieneFirmaDigital = dto.ContieneFirmaDigital,
            EstadoFirmaDigital = dto.EstadoFirmaDigital,
            NombreArchivoCdr = dto.NombreArchivoCdr,
            TamanoBytesCdr = dto.TamanoBytesCdr,
            HashSha256Cdr = dto.HashSha256Cdr,
            CodigoRespuestaCdr = dto.CodigoRespuestaCdr,
            DescripcionRespuestaCdr = dto.DescripcionRespuestaCdr,
            EstadoSunatCdr = dto.EstadoSunatCdr,
            Lineas = lineasRespuesta,
            Diferencias = diferencias,
            Observaciones = observaciones.Distinct().ToList()
        };

        var entidad = new SimulacionIngresoFacturaProveedor
        {
            SimulacionId = simulacionId,
            CanalOrigen = dto.CanalOrigen,
            EsDocumentoSimulado = dto.EsDocumentoSimulado,
            UsuarioId = usuarioId,
            SucursalId = sucursalIdResuelta,
            ProveedorId = proveedor?.ProveedorId,
            RucEmisor = dto.RucEmisor,
            TipoComprobanteCodigo = tipoCodigoResuelto,
            Serie = dto.Serie,
            Numero = dto.Numero,
            MonedaCodigo = dto.MonedaCodigo,
            TipoCambio = tipoCambio,
            Subtotal = Math.Round(dto.Subtotal, 2),
            DescuentoTotal = Math.Round(dto.DescuentoTotal, 2),
            Impuesto = Math.Round(dto.Impuesto, 2),
            ImporteTotal = Math.Round(dto.ImporteTotal, 2),
            OrdenCompraId = ordenCompra?.Id,
            RecepcionIdsCsv = string.Join(',', recepcionesVinculadas.Select(r => r.Id).Distinct()),
            PayloadNormalizadoJson = payloadJson,
            ResultadoSimulacionJson = JsonSerializer.Serialize(respuesta, JsonOpts),
            HashIntegridad = hashIntegridad,
            PuedeConfirmar = puedeConfirmar,
            DuplicadoPorHash = duplicadoHash,
            DuplicadoPorSerieNumero = duplicadoSerieNumero,
            NombreArchivoXml = dto.NombreArchivoXml,
            ContenidoXmlOriginal = dto.ContenidoXmlOriginal,
            TamanoBytesXml = dto.TamanoBytesXml,
            HashSha256Xml = dto.HashSha256Xml,
            ContieneFirmaDigital = dto.ContieneFirmaDigital,
            EstadoFirmaDigital = dto.EstadoFirmaDigital,
            NombreArchivoCdr = dto.NombreArchivoCdr,
            ContenidoCdrOriginal = dto.ContenidoCdrOriginal,
            TamanoBytesCdr = dto.TamanoBytesCdr,
            HashSha256Cdr = dto.HashSha256Cdr,
            CodigoRespuestaCdr = dto.CodigoRespuestaCdr,
            DescripcionRespuestaCdr = dto.DescripcionRespuestaCdr,
            EstadoSunatCdr = dto.EstadoSunatCdr,
            Estado = "VIGENTE",
            FechaCreacionUtc = DateTime.UtcNow,
            ExpiraEnUtc = expiraEnUtc
        };

        _context.SimulacionIngresoFacturaProveedor.Add(entidad);
        await _context.SaveChangesAsync(cancellationToken);

        return respuesta;
    }

    public async Task<ConfirmacionFacturaProveedorRespuestaDto> ConfirmarSimulacionAsync(
        Guid simulacionId,
        ConfirmarSimulacionFacturaDto? dto,
        int usuarioId,
        ClaimsPrincipal usuario,
        CancellationToken cancellationToken = default)
    {
        if (dto is null || string.IsNullOrWhiteSpace(dto.HashContenidoValidado))
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "HASH_VALIDACION_OBLIGATORIO", "Debe enviar HashContenidoValidado devuelto por la simulación.");

        var simulacion = await _context.SimulacionIngresoFacturaProveedor
            .FirstOrDefaultAsync(s => s.SimulacionId == simulacionId, cancellationToken);

        if (simulacion is null)
            throw new IngresoFacturaProveedorException(StatusCodes.Status404NotFound, "SIMULACION_NO_ENCONTRADA", $"No existe la simulación {simulacionId}.");

        if (simulacion.UsuarioId != usuarioId)
            throw new IngresoFacturaProveedorException(StatusCodes.Status403Forbidden, "SIMULACION_OTRO_USUARIO", "No tiene permiso para confirmar una simulación creada por otro usuario.");

        if (simulacion.CanalOrigen == CanalSimulador)
            ExigirEntornoYRolSimulador(usuario);

        if (simulacion.SucursalId.HasValue)
            await _sucursalScope.ValidarOperacionSucursalAsync(simulacion.SucursalId.Value, cancellationToken);

        if (dto.SucursalId.HasValue && simulacion.SucursalId.HasValue && dto.SucursalId.Value != simulacion.SucursalId.Value)
            throw new IngresoFacturaProveedorException(StatusCodes.Status403Forbidden, "SUCURSAL_MANIPULADA", "La sucursal indicada en la confirmación no coincide con la sucursal validada en la simulación.");

        // Verificar integridad / no manipulación
        var hashEsperado = CalcularHashIntegridad(simulacion.SimulacionId, simulacion.UsuarioId, simulacion.PayloadNormalizadoJson);
        if (!string.Equals(dto.HashContenidoValidado.Trim(), simulacion.HashIntegridad, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(simulacion.HashIntegridad, hashEsperado, StringComparison.OrdinalIgnoreCase))
        {
            throw new IngresoFacturaProveedorException(StatusCodes.Status422UnprocessableEntity, "CONTENIDO_MANIPULADO",
                "El hash de integridad no coincide con la simulación validada. Ejecute una nueva simulación antes de confirmar.");
        }

        var idempotencyKey = string.IsNullOrWhiteSpace(dto.IdempotencyKey) ? null : dto.IdempotencyKey.Trim();

        // Idempotencia sobre la misma simulación ya confirmada
        if (simulacion.Estado == "CONFIRMADA" && simulacion.ComprobanteProveedorId.HasValue)
        {
            if (idempotencyKey is null || simulacion.IdempotencyKeyConfirmacion is null ||
                string.Equals(idempotencyKey, simulacion.IdempotencyKeyConfirmacion, StringComparison.Ordinal))
            {
                var payloadPrevio = JsonSerializer.Deserialize<PayloadSimulacionInterno>(simulacion.PayloadNormalizadoJson, JsonOpts)!;
                return new ConfirmacionFacturaProveedorRespuestaDto
                {
                    SimulacionId = simulacion.SimulacionId,
                    ComprobanteProveedorId = simulacion.ComprobanteProveedorId.Value,
                    DocumentoProveedorRecibidoId = simulacion.DocumentoProveedorRecibidoId,
                    TipoComprobanteCodigo = simulacion.TipoComprobanteCodigo,
                    Serie = simulacion.Serie,
                    Numero = simulacion.Numero,
                    SerieNumero = $"{simulacion.Serie}-{simulacion.Numero}",
                    CanalOrigen = simulacion.CanalOrigen,
                    EsDocumentoSimulado = simulacion.EsDocumentoSimulado,
                    SucursalId = simulacion.SucursalId,
                    OrdenCompraId = simulacion.OrdenCompraId,
                    RecepcionPrincipalId = payloadPrevio.RecepcionIds.FirstOrDefault(),
                    RecepcionIds = payloadPrevio.RecepcionIds,
                    Estado = "PENDIENTE_VALIDACION",
                    EstadoValidacionDocumentaria = "PENDIENTE",
                    EstadoSunatCdr = simulacion.EstadoSunatCdr,
                    EstadoFirmaDigital = simulacion.EstadoFirmaDigital,
                    SiguienteAccion = "VALIDAR_TRES_VIAS",
                    RutaSiguienteAccion = $"/api/comprobantes-proveedor/{simulacion.ComprobanteProveedorId.Value}/validar",
                    EsIdempotente = true,
                    Mensaje = "La simulación ya fue confirmada previamente (respuesta idempotente)."
                };
            }

            throw new IngresoFacturaProveedorException(StatusCodes.Status409Conflict, "SIMULACION_YA_CONFIRMADA",
                "La simulación ya fue confirmada con otra clave de idempotencia.");
        }

        if (idempotencyKey is not null)
        {
            var otraMismaClave = await _context.SimulacionIngresoFacturaProveedor
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UsuarioId == usuarioId && s.IdempotencyKeyConfirmacion == idempotencyKey && s.SimulacionId != simulacionId, cancellationToken);
            if (otraMismaClave is not null)
            {
                throw new IngresoFacturaProveedorException(StatusCodes.Status409Conflict, "IDEMPOTENCY_KEY_DUPLICADA",
                    "La clave de idempotencia ya fue utilizada para confirmar otra simulación.");
            }
        }

        if (simulacion.ExpiraEnUtc <= DateTime.UtcNow || simulacion.Estado == "EXPIRADA")
        {
            simulacion.Estado = "EXPIRADA";
            await _context.SaveChangesAsync(cancellationToken);
            throw new IngresoFacturaProveedorException(StatusCodes.Status422UnprocessableEntity, "SIMULACION_EXPIRADA",
                "La simulación ha expirado. Debe volver a simular el documento antes de confirmar.");
        }

        if (simulacion.DuplicadoPorHash || simulacion.DuplicadoPorSerieNumero)
        {
            throw new IngresoFacturaProveedorException(StatusCodes.Status409Conflict, "DOCUMENTO_DUPLICADO",
                "El comprobante ya se encuentra registrado (duplicidad detectada en simulación).");
        }

        if (!simulacion.PuedeConfirmar || !simulacion.ProveedorId.HasValue || !simulacion.OrdenCompraId.HasValue)
        {
            throw new IngresoFacturaProveedorException(StatusCodes.Status422UnprocessableEntity, "SIMULACION_NO_CONFIRMABLE",
                "La simulación presenta errores bloqueantes y no puede confirmarse.");
        }

        var payload = JsonSerializer.Deserialize<PayloadSimulacionInterno>(simulacion.PayloadNormalizadoJson, JsonOpts)!;
        var dtoNorm = payload.Normalizada;
        ConfirmacionFacturaProveedorRespuestaDto? respuestaFinal = null;

        async Task EjecutarConfirmacionAsync()
        {
            var usaTransaccionPropia =
                _context.Database.CurrentTransaction is null &&
                (!_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? true);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTransaccionPropia)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // Re-verificar duplicidad en vivo
                if (simulacion.CanalOrigen == CanalXml && !string.IsNullOrWhiteSpace(simulacion.HashSha256Xml))
                {
                    if (await _context.DocumentoProveedorRecibido.AnyAsync(d => d.HashSha256 == simulacion.HashSha256Xml, cancellationToken))
                        throw new IngresoFacturaProveedorException(StatusCodes.Status409Conflict, "HASH_XML_DUPLICADO", "El XML ya fue confirmado por otra solicitud concurrente.");
                }

                if (await _context.ComprobanteProveedor.AnyAsync(c =>
                    c.Habilitado &&
                    c.ProveedorId == simulacion.ProveedorId.Value &&
                    c.TipoComprobanteCodigo == simulacion.TipoComprobanteCodigo &&
                    c.Serie == simulacion.Serie &&
                    c.Numero == simulacion.Numero, cancellationToken))
                {
                    throw new IngresoFacturaProveedorException(StatusCodes.Status409Conflict, "COMPROBANTE_DUPLICADO",
                        $"Ya existe el comprobante {simulacion.TipoComprobanteCodigo} {simulacion.Serie}-{simulacion.Numero} para el proveedor.");
                }

                // Re-verificar saldo de recepciones en vivo
                var recDetIds = payload.Asignaciones
                    .Where(a => a.RecepcionDetalleId.HasValue)
                    .Select(a => a.RecepcionDetalleId!.Value)
                    .Distinct()
                    .ToList();

                if (recDetIds.Count > 0)
                {
                    var detallesRecDb = await _context.RecepcionDetalle.AsNoTracking()
                        .Where(d => recDetIds.Contains(d.Id) && d.Habilitado)
                        .Select(d => new { d.Id, Aceptada = d.CantidadAceptada ?? 0m })
                        .ToDictionaryAsync(x => x.Id, x => x.Aceptada, cancellationToken);

                    var facturadoLive = await _context.ComprobanteProveedorDetalle.AsNoTracking()
                        .Where(d => d.RecepcionDetalleId.HasValue && recDetIds.Contains(d.RecepcionDetalleId.Value) && d.ComprobanteProveedor.Habilitado)
                        .GroupBy(d => d.RecepcionDetalleId!.Value)
                        .Select(g => new { Id = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
                        .ToDictionaryAsync(x => x.Id, x => x.Cantidad, cancellationToken);

                    foreach (var grp in payload.Asignaciones.Where(a => a.RecepcionDetalleId.HasValue).GroupBy(a => a.RecepcionDetalleId!.Value))
                    {
                        var aceptada = detallesRecDb.GetValueOrDefault(grp.Key, 0m);
                        var yaFact = facturadoLive.GetValueOrDefault(grp.Key, 0m);
                        var requerido = grp.Sum(x => x.Cantidad);
                        if (Math.Round(yaFact + requerido, 4) > Math.Round(aceptada, 4))
                        {
                            throw new IngresoFacturaProveedorException(StatusCodes.Status409Conflict, "SALDO_RECEPCION_AGOTADO",
                                "El saldo pendiente de la recepción fue consumido por otro comprobante.");
                        }
                    }
                }

                var ahoraUtc = DateTime.UtcNow;
                long? recPrincipalId = payload.RecepcionIds.Count > 0 ? payload.RecepcionIds[0] : null;

                var comprobante = new ComprobanteProveedor
                {
                    ProveedorId = simulacion.ProveedorId.Value,
                    TipoComprobanteCodigo = simulacion.TipoComprobanteCodigo,
                    Serie = simulacion.Serie,
                    Numero = simulacion.Numero,
                    FechaEmision = dtoNorm.FechaEmision,
                    FechaRecepcionDocumento = ahoraUtc,
                    MonedaCodigo = simulacion.MonedaCodigo,
                    TipoCambio = simulacion.TipoCambio,
                    DescuentoTotal = simulacion.DescuentoTotal,
                    Subtotal = simulacion.Subtotal,
                    Impuesto = simulacion.Impuesto,
                    ImporteTotal = simulacion.ImporteTotal,
                    OrdenCompraId = simulacion.OrdenCompraId,
                    RecepcionId = recPrincipalId,
                    SucursalId = simulacion.SucursalId,
                    CanalOrigen = simulacion.CanalOrigen,
                    EsDocumentoSimulado = simulacion.EsDocumentoSimulado,
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = ahoraUtc,
                    Habilitado = true
                };

                int numLinea = 1;
                foreach (var asig in payload.Asignaciones)
                {
                    comprobante.Detalles.Add(new ComprobanteProveedorDetalle
                    {
                        NumeroLinea = numLinea++,
                        ProductoId = asig.ProductoId,
                        OrdenCompraDetalleId = asig.OrdenCompraDetalleId,
                        RecepcionDetalleId = asig.RecepcionDetalleId,
                        CodigoProductoProveedor = asig.CodigoProducto,
                        Descripcion = string.IsNullOrWhiteSpace(asig.Descripcion) ? asig.CodigoProducto : asig.Descripcion[..Math.Min(300, asig.Descripcion.Length)],
                        Cantidad = asig.Cantidad,
                        PrecioUnitario = asig.PrecioUnitario,
                        Subtotal = asig.Subtotal,
                        PorcentajeImpuesto = asig.PorcentajeImpuesto,
                        ImporteImpuesto = asig.ImporteImpuesto,
                        ImporteTotal = asig.ImporteTotal
                    });
                }

                _context.ComprobanteProveedor.Add(comprobante);

                DocumentoProveedorRecibido? docRecibido = null;
                if (simulacion.CanalOrigen == CanalXml)
                {
                    docRecibido = new DocumentoProveedorRecibido
                    {
                        ProveedorId = simulacion.ProveedorId,
                        ComprobanteProveedor = comprobante,
                        FechaRecepcionUtc = ahoraUtc,
                        CanalRecepcion = CanalRecepcionDocumento.ImportacionManual,
                        NombreArchivoOriginal = simulacion.NombreArchivoXml ?? $"XML-{simulacion.Serie}-{simulacion.Numero}.xml",
                        ContenidoXml = simulacion.ContenidoXmlOriginal ?? string.Empty,
                        TipoContenido = "application/xml",
                        TamanoBytes = simulacion.TamanoBytesXml ?? 1,
                        HashSha256 = simulacion.HashSha256Xml!,
                        EstadoProcesamiento = EstadoProcesamientoDocumento.Procesado,
                        IdempotencyKey = idempotencyKey ?? $"SIM-{simulacion.SimulacionId:N}",
                        FechaInicioProcesamientoUtc = simulacion.FechaCreacionUtc,
                        FechaFinProcesamientoUtc = ahoraUtc,
                        NumeroIntentosProcesamiento = 1,
                        RecibidoPorUsuarioId = usuarioId,
                        SucursalPropuestaId = simulacion.SucursalId,
                        OrdenCompraPropuestaId = simulacion.OrdenCompraId,
                        RecepcionPropuestaId = recPrincipalId,
                        ContieneFirmaDigital = simulacion.ContieneFirmaDigital,
                        EstadoFirmaDigital = simulacion.EstadoFirmaDigital,
                        NombreArchivoCdr = simulacion.NombreArchivoCdr,
                        ContenidoCdr = simulacion.ContenidoCdrOriginal,
                        TamanoBytesCdr = simulacion.TamanoBytesCdr,
                        HashSha256Cdr = simulacion.HashSha256Cdr,
                        FechaAdjuntoCdrUtc = simulacion.ContenidoCdrOriginal is not null ? ahoraUtc : null,
                        AdjuntadoCdrPorUsuarioId = simulacion.ContenidoCdrOriginal is not null ? usuarioId : null,
                        CodigoRespuestaCdr = simulacion.CodigoRespuestaCdr,
                        DescripcionRespuestaCdr = simulacion.DescripcionRespuestaCdr,
                        EstadoSunatCdr = simulacion.EstadoSunatCdr,
                        FechaCreacion = ahoraUtc,
                        FechaModificacion = ahoraUtc
                    };
                    _context.DocumentoProveedorRecibido.Add(docRecibido);
                }

                var validacion = new ValidacionDocumentaria
                {
                    ComprobanteProveedor = comprobante,
                    FechaValidacion = DateTimeOffset.UtcNow,
                    ExpedienteCompleto = true,
                    ProveedorValido = true,
                    ComprobanteValido = true,
                    ComprobanteDuplicado = false,
                    DocumentosCoincidentes = false,
                    ResultadoCodigo = "PENDIENTE",
                    ObservacionGeneral = $"Factura ingresada vía canal {simulacion.CanalOrigen}. Pendiente de validación de tres vías.",
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = ahoraUtc,
                    Habilitado = true
                };
                _context.ValidacionDocumentaria.Add(validacion);

                var secuenciasPorRecepcion = payload.RecepcionIds.Count == 0
                    ? new Dictionary<long, int>()
                    : await _context.ControlComprobante.AsNoTracking()
                        .Where(c => payload.RecepcionIds.Contains(c.RecepcionId))
                        .GroupBy(c => c.RecepcionId)
                        .Select(g => new { g.Key, Max = g.Max(x => x.Secuencia) })
                        .ToDictionaryAsync(x => x.Key, x => x.Max, cancellationToken);

                foreach (var recId in payload.RecepcionIds)
                {
                    _context.ControlComprobante.Add(new ControlComprobante
                    {
                        RecepcionId = recId,
                        ComprobanteProveedor = comprobante,
                        Secuencia = secuenciasPorRecepcion.GetValueOrDefault(recId, 0) + 1,
                        RucCoincide = true,
                        SerieNumeroUnico = true,
                        ImporteFacturado = simulacion.ImporteTotal,
                        Resultado = ResultadoComprobante.Pendiente,
                        FechaCreacion = ahoraUtc,
                        CreadoPorUsuarioId = usuarioId,
                        Habilitado = true
                    });
                }

                await _context.SaveChangesAsync(cancellationToken);

                simulacion.Estado = "CONFIRMADA";
                simulacion.IdempotencyKeyConfirmacion = idempotencyKey;
                simulacion.ComprobanteProveedorId = comprobante.ComprobanteProveedorId;
                simulacion.DocumentoProveedorRecibidoId = docRecibido?.DocumentoProveedorRecibidoId;
                simulacion.FechaConfirmacionUtc = ahoraUtc;

                await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);

                respuestaFinal = new ConfirmacionFacturaProveedorRespuestaDto
                {
                    SimulacionId = simulacion.SimulacionId,
                    ComprobanteProveedorId = comprobante.ComprobanteProveedorId,
                    DocumentoProveedorRecibidoId = docRecibido?.DocumentoProveedorRecibidoId,
                    TipoComprobanteCodigo = comprobante.TipoComprobanteCodigo,
                    Serie = comprobante.Serie,
                    Numero = comprobante.Numero,
                    SerieNumero = $"{comprobante.Serie}-{comprobante.Numero}",
                    CanalOrigen = comprobante.CanalOrigen,
                    EsDocumentoSimulado = comprobante.EsDocumentoSimulado,
                    SucursalId = comprobante.SucursalId,
                    OrdenCompraId = comprobante.OrdenCompraId,
                    RecepcionPrincipalId = comprobante.RecepcionId,
                    RecepcionIds = payload.RecepcionIds,
                    Estado = "PENDIENTE_VALIDACION",
                    EstadoValidacionDocumentaria = "PENDIENTE",
                    EstadoSunatCdr = simulacion.EstadoSunatCdr,
                    EstadoFirmaDigital = simulacion.EstadoFirmaDigital,
                    SiguienteAccion = "VALIDAR_TRES_VIAS",
                    RutaSiguienteAccion = $"/api/comprobantes-proveedor/{comprobante.ComprobanteProveedorId}/validar",
                    EsIdempotente = false,
                    Mensaje = "Factura confirmada y registrada en estado PendienteValidacion."
                };
            }
            catch
            {
                if (tx is not null)
                    await tx.RollbackAsync(cancellationToken);
                throw;
            }
            finally
            {
                if (tx is not null)
                    await tx.DisposeAsync();
            }
        }

        if (_context.Database.CurrentTransaction is not null)
        {
            await EjecutarConfirmacionAsync();
        }
        else
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(EjecutarConfirmacionAsync);
        }

        return respuestaFinal!;
    }

    public async Task<AdjuntarCdrRespuestaDto> AdjuntarCdrAsync(
        long documentoProveedorRecibidoId,
        IFormFile? archivoCdr,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (archivoCdr is null || archivoCdr.Length <= 0)
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "ARCHIVO_CDR_OBLIGATORIO", "Debe adjuntar un archivo CDR (.xml o .zip) no vacío.");

        var documento = await _context.DocumentoProveedorRecibido
            .Include(d => d.ComprobanteProveedor).ThenInclude(c => c!.Recepcion)
            .Include(d => d.ComprobanteProveedor).ThenInclude(c => c!.OrdenCompra)
            .FirstOrDefaultAsync(d => d.DocumentoProveedorRecibidoId == documentoProveedorRecibidoId, cancellationToken);

        if (documento is null)
            throw new IngresoFacturaProveedorException(StatusCodes.Status404NotFound, "DOCUMENTO_NO_ENCONTRADO", $"No existe el documento recibido {documentoProveedorRecibidoId}.");

        var sucursalDoc = documento.ComprobanteProveedor?.SucursalId
            ?? documento.ComprobanteProveedor?.Recepcion?.SucursalId
            ?? documento.ComprobanteProveedor?.OrdenCompra?.SucursalId
            ?? documento.SucursalPropuestaId;

        if (sucursalDoc.HasValue)
            await _sucursalScope.ValidarOperacionSucursalAsync(sucursalDoc.Value, cancellationToken);
        else if (!(await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken)).AlcanceGlobalOperacion)
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, "No tiene alcance operativo sobre este documento recibido.");

        CdrXmlExtraido cdr;
        try
        {
            await using var cdrStream = archivoCdr.OpenReadStream();
            cdr = await _lectorXml.LeerCdrAsync(cdrStream, Path.GetFileName(archivoCdr.FileName ?? string.Empty), cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            throw new IngresoFacturaProveedorException(StatusCodes.Status400BadRequest, "CDR_INVALIDO", ex.Message);
        }

        if (documento.ComprobanteProveedor is not null && !string.IsNullOrWhiteSpace(cdr.DocumentReferenceId))
        {
            var expectedFull = $"{documento.ComprobanteProveedor.Serie}-{documento.ComprobanteProveedor.Numero}";
            var expectedShort = $"{documento.ComprobanteProveedor.Serie}-{documento.ComprobanteProveedor.Numero.TrimStart('0')}";
            if (!string.Equals(cdr.DocumentReferenceId.Trim(), expectedFull, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(cdr.DocumentReferenceId.Trim(), expectedShort, StringComparison.OrdinalIgnoreCase))
            {
                throw new IngresoFacturaProveedorException(StatusCodes.Status422UnprocessableEntity, "CDR_NO_CORRESPONDE_COMPROBANTE",
                    $"El CDR ({cdr.DocumentReferenceId}) no corresponde al comprobante {expectedFull}.");
            }
        }

        var ahoraUtc = DateTime.UtcNow;
        documento.NombreArchivoCdr = cdr.NombreArchivoXml;
        documento.ContenidoCdr = cdr.ContenidoXml;
        documento.TamanoBytesCdr = cdr.TamanoBytes;
        documento.HashSha256Cdr = cdr.HashSha256;
        documento.FechaAdjuntoCdrUtc = ahoraUtc;
        documento.AdjuntadoCdrPorUsuarioId = usuarioId;
        documento.CodigoRespuestaCdr = cdr.ResponseCode;
        documento.DescripcionRespuestaCdr = cdr.Description is null ? null : cdr.Description[..Math.Min(500, cdr.Description.Length)];
        documento.EstadoSunatCdr = ResolverEstadoCdr(cdr.ResponseCode);
        documento.FechaModificacion = ahoraUtc;

        await _context.SaveChangesAsync(cancellationToken);

        return new AdjuntarCdrRespuestaDto
        {
            DocumentoProveedorRecibidoId = documento.DocumentoProveedorRecibidoId,
            ComprobanteProveedorId = documento.ComprobanteProveedorId,
            NombreArchivoCdr = documento.NombreArchivoCdr,
            TamanoBytesCdr = documento.TamanoBytesCdr.Value,
            HashSha256Cdr = documento.HashSha256Cdr,
            CodigoRespuestaCdr = documento.CodigoRespuestaCdr,
            DescripcionRespuestaCdr = documento.DescripcionRespuestaCdr,
            EstadoSunatCdr = documento.EstadoSunatCdr,
            FechaAdjuntoCdrUtc = ahoraUtc,
            Mensaje = documento.EstadoSunatCdr == "CDR_ACEPTADO_CON_EVIDENCIA_DOCUMENTAL"
                ? "CDR adjuntado con respuesta 0 (evidencia documental persistida; firma del CDR no verificada criptográficamente)."
                : $"CDR adjuntado con código de respuesta {documento.CodigoRespuestaCdr}."
        };
    }

    private void ExigirEntornoYRolSimulador(ClaimsPrincipal usuario)
    {
        if (!_environment.IsDevelopment() && !_environment.IsEnvironment("Testing"))
        {
            throw new IngresoFacturaProveedorException(StatusCodes.Status403Forbidden, "SIMULADOR_BLOQUEADO_ENTORNO",
                "El canal simulador de facturas solo está habilitado en entornos Development o Testing.");
        }

        if (!usuario.IsInRole(RolesErp.AccesoGeneralPruebas))
        {
            throw new IngresoFacturaProveedorException(StatusCodes.Status403Forbidden, "ROL_NO_AUTORIZADO_SIMULADOR",
                "El canal simulador requiere el rol ACCESO_GENERAL_PRUEBAS.");
        }
    }

    private async Task<decimal> ResolverTipoCambioAsync(
        string monedaCodigo,
        DateOnly fechaEmision,
        decimal? solicitado,
        decimal? ocTipoCambio,
        CancellationToken cancellationToken)
    {
        if (string.Equals(monedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase))
            return 1m;

        if (solicitado.HasValue && solicitado.Value > 0m)
            return solicitado.Value;

        var tasaTabla = await _context.TipoCambio
            .AsNoTracking()
            .Where(tc => tc.MonedaOrigenCodigo == monedaCodigo && tc.MonedaDestinoCodigo == "PEN" && tc.Fecha <= fechaEmision)
            .OrderByDescending(tc => tc.Fecha)
            .Select(tc => tc.TasaVenta)
            .FirstOrDefaultAsync(cancellationToken);

        if (tasaTabla > 0m)
            return tasaTabla;

        return ocTipoCambio.HasValue && ocTipoCambio.Value > 0m ? ocTipoCambio.Value : 0m;
    }

    private static string ResolverEstadoCdr(string responseCode)
        => string.Equals(responseCode?.Trim(), "0", StringComparison.Ordinal)
            ? "CDR_ACEPTADO_CON_EVIDENCIA_DOCUMENTAL"
            : "CDR_OBSERVADO_O_RECHAZADO";

    private static string NormalizarNumero(string? numero)
    {
        var limpio = (numero ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(limpio)) return string.Empty;
        return int.TryParse(limpio, out var n) ? n.ToString("D8") : limpio;
    }

    private static List<long> ParsearIdsCsv(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return [];
        var list = new List<long>();
        foreach (var part in csv.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (long.TryParse(part, out var id) && id > 0)
                list.Add(id);
        }
        return list.Distinct().ToList();
    }

    private static string CalcularHashIntegridad(Guid simulacionId, int usuarioId, string payloadJson)
    {
        var raw = $"{simulacionId:N}|{usuarioId}|{payloadJson}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
    }

    private sealed class SaldoDetalleTracker
    {
        public long RecepcionId { get; set; }
        public long RecepcionDetalleId { get; set; }
        public long OrdenCompraDetalleId { get; set; }
        public int ProductoId { get; set; }
        public decimal PrecioUnitarioOc { get; set; }
        public decimal CantidadOrdenada { get; set; }
        public decimal PorcentajeImpuestoOc { get; set; }
        public decimal SaldoDisponible { get; set; }
    }

    private sealed class PayloadSimulacionInterno
    {
        public FacturaProveedorNormalizadaDto Normalizada { get; set; } = new();
        public string TipoComprobanteCodigoResuelto { get; set; } = string.Empty;
        public int? ProveedorId { get; set; }
        public int? SucursalId { get; set; }
        public long? OrdenCompraId { get; set; }
        public List<long> RecepcionIds { get; set; } = [];
        public decimal TipoCambioResuelto { get; set; } = 1m;
        public List<AsignacionLineaRecepcionPlan> Asignaciones { get; set; } = [];
    }

    private sealed class AsignacionLineaRecepcionPlan
    {
        public int ProductoId { get; set; }
        public string CodigoProducto { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public long OrdenCompraDetalleId { get; set; }
        public long? RecepcionDetalleId { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
        public decimal PorcentajeImpuesto { get; set; }
        public decimal ImporteImpuesto { get; set; }
        public decimal ImporteTotal { get; set; }
    }
}
