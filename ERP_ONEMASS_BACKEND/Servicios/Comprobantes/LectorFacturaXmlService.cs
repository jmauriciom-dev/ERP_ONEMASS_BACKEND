using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using Microsoft.Extensions.Options;

namespace ERP_ONEMASS_BACKEND.Services.Comprobantes
{
    public class LectorFacturaXmlService
    {
        private const int ProfundidadMaximaXml = 64;
        private readonly IngresoFacturaProveedorOptions _options;

        public LectorFacturaXmlService(IOptions<IngresoFacturaProveedorOptions>? options = null)
        {
            _options = options?.Value ?? new IngresoFacturaProveedorOptions();
        }

        public long TamanoMaximoXmlBytes =>
            _options.TamanoMaximoXmlBytes > 0 ? _options.TamanoMaximoXmlBytes : 5L * 1024L * 1024L;

        public long TamanoMaximoCdrBytes =>
            _options.TamanoMaximoCdrBytes > 0 ? _options.TamanoMaximoCdrBytes : 5L * 1024L * 1024L;

        public Task<FacturaXmlExtraida> LeerAsync(
            Stream archivoXml,
            CancellationToken cancellationToken = default)
            => LeerAsync(archivoXml, validarCuadreAritmeticoEstricto: true, cancellationToken);

        public async Task<FacturaXmlExtraida> LeerAsync(
            Stream archivoXml,
            bool validarCuadreAritmeticoEstricto,
            CancellationToken cancellationToken = default)
        {
            if (archivoXml is null)
            {
                throw new ArgumentNullException(
                    nameof(archivoXml),
                    "El archivo XML es obligatorio."
                );
            }

            if (!archivoXml.CanRead)
            {
                throw new InvalidOperationException(
                    "El archivo XML no puede ser leído."
                );
            }

            var bytes = await LeerStreamAcotadoAsync(
                archivoXml,
                TamanoMaximoXmlBytes,
                "El archivo XML está vacío.",
                $"El archivo XML supera el límite máximo permitido de {TamanoMaximoXmlBytes} bytes.",
                cancellationToken);

            var documento = await CargarDocumentoSeguroAsync(bytes, TamanoMaximoXmlBytes, cancellationToken);
            var raiz = documento.Root
                ?? throw new InvalidOperationException(
                    "El archivo XML no contiene un elemento raíz válido.");

            if (string.Equals(raiz.Name.LocalName, "FacturaPrueba", StringComparison.OrdinalIgnoreCase))
            {
                return LeerFacturaPrueba(raiz, validarCuadreAritmeticoEstricto);
            }

            if (string.Equals(raiz.Name.LocalName, "Invoice", StringComparison.OrdinalIgnoreCase))
            {
                return LeerFacturaUbl(raiz, validarCuadreAritmeticoEstricto);
            }

            throw new InvalidOperationException(
                $"El tipo de XML '{raiz.Name.LocalName}' no es compatible con OneMASS.");
        }

        public async Task<CdrXmlExtraido> LeerCdrAsync(
            Stream archivoStream,
            string nombreArchivo,
            CancellationToken cancellationToken = default)
        {
            if (archivoStream is null)
                throw new ArgumentNullException(nameof(archivoStream), "El archivo CDR es obligatorio.");

            var ext = Path.GetExtension(nombreArchivo ?? string.Empty);
            if (!string.Equals(ext, ".xml", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("El CDR debe enviarse en formato .xml o .zip.");
            }

            var bytesEntrada = await LeerStreamAcotadoAsync(
                archivoStream,
                TamanoMaximoCdrBytes,
                "El archivo CDR está vacío.",
                $"El archivo CDR supera el límite máximo permitido de {TamanoMaximoCdrBytes} bytes.",
                cancellationToken);

            byte[] bytesXml;
            string nombreXml;

            if (string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using var zipStream = new MemoryStream(bytesEntrada, writable: false);
                    using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: false);
                    var xmlEntry = archive.Entries
                        .Where(e => !string.IsNullOrEmpty(e.Name)
                            && e.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(e => e.Name.StartsWith("R-", StringComparison.OrdinalIgnoreCase))
                        .FirstOrDefault()
                        ?? throw new InvalidOperationException("El archivo ZIP del CDR no contiene ningún archivo XML.");

                    if (xmlEntry.Length > TamanoMaximoCdrBytes)
                        throw new InvalidOperationException($"El XML extraído del CDR supera el límite máximo de {TamanoMaximoCdrBytes} bytes.");

                    nombreXml = Path.GetFileName(xmlEntry.Name);
                    await using var entryStream = xmlEntry.Open();
                    bytesXml = await LeerStreamAcotadoAsync(
                        entryStream,
                        TamanoMaximoCdrBytes,
                        "El XML dentro del CDR ZIP está vacío.",
                        $"El XML extraído del CDR supera el límite máximo de {TamanoMaximoCdrBytes} bytes.",
                        cancellationToken);
                }
                catch (InvalidDataException ex)
                {
                    throw new InvalidOperationException("El archivo ZIP del CDR está dañado o no es válido.", ex);
                }
            }
            else
            {
                bytesXml = bytesEntrada;
                nombreXml = Path.GetFileName(nombreArchivo!);
            }

            var doc = await CargarDocumentoSeguroAsync(bytesXml, TamanoMaximoCdrBytes, cancellationToken);
            var raiz = doc.Root
                ?? throw new InvalidOperationException("El archivo CDR no contiene un elemento raíz válido.");

            if (!string.Equals(raiz.Name.LocalName, "ApplicationResponse", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"El XML CDR '{raiz.Name.LocalName}' no corresponde a un ApplicationResponse de SUNAT.");
            }

            XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
            XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

            var docResponse = raiz.Element(cac + "DocumentResponse");
            var response = docResponse?.Element(cac + "Response");
            var responseCode = response?.Element(cbc + "ResponseCode")?.Value?.Trim();

            if (string.IsNullOrWhiteSpace(responseCode))
            {
                throw new InvalidOperationException("El CDR no contiene ResponseCode en DocumentResponse/Response.");
            }

            var description = response?.Element(cbc + "Description")?.Value?.Trim();
            var docRefId = docResponse?
                .Element(cac + "DocumentReference")?
                .Element(cbc + "ID")?
                .Value?
                .Trim();

            var rucReceptor = raiz
                .Element(cac + "ReceiverParty")?
                .Element(cac + "PartyIdentification")?
                .Element(cbc + "ID")?
                .Value?
                .Trim();

            var rucEmisor = raiz
                .Element(cac + "SenderParty")?
                .Element(cac + "PartyIdentification")?
                .Element(cbc + "ID")?
                .Value?
                .Trim();

            var contenidoXml = Encoding.UTF8.GetString(bytesXml).TrimStart('\uFEFF').Trim();
            var hash = Convert.ToHexString(SHA256.HashData(bytesXml)).ToLowerInvariant();

            return new CdrXmlExtraido
            {
                NombreArchivoXml = nombreXml,
                ContenidoXml = contenidoXml,
                TamanoBytes = bytesXml.LongLength,
                HashSha256 = hash,
                RucEmisor = rucEmisor,
                RucReceptor = rucReceptor,
                DocumentReferenceId = docRefId,
                ResponseCode = responseCode,
                Description = description,
                ContieneFirmaDigital = DetectarFirmaDigital(raiz)
            };
        }

        private static async Task<byte[]> LeerStreamAcotadoAsync(
            Stream stream,
            long maxBytes,
            string mensajeVacio,
            string mensajeExcedido,
            CancellationToken cancellationToken)
        {
            if (stream.CanSeek)
                stream.Position = 0;

            using var ms = new MemoryStream();
            var buffer = new byte[16 * 1024];
            long total = 0;
            int leidos;

            while ((leidos = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                total += leidos;
                if (total > maxBytes)
                    throw new InvalidOperationException(mensajeExcedido);

                ms.Write(buffer, 0, leidos);
            }

            if (total == 0)
                throw new InvalidOperationException(mensajeVacio);

            var bytes = ms.ToArray();
            var textoTrim = Encoding.UTF8.GetString(bytes).Trim('\uFEFF', ' ', '\t', '\r', '\n');
            if (string.IsNullOrWhiteSpace(textoTrim))
                throw new InvalidOperationException(mensajeVacio);

            return bytes;
        }

        private static async Task<XDocument> CargarDocumentoSeguroAsync(
            byte[] bytesXml,
            long maxBytes,
            CancellationToken cancellationToken)
        {
            var configuracion = new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true,
                MaxCharactersFromEntities = 0,
                MaxCharactersInDocument = Math.Max(maxBytes * 2L, 1_000_000L)
            };

            try
            {
                using var mem = new MemoryStream(bytesXml, writable: false);
                using var lectorCheck = XmlReader.Create(mem, configuracion);
                while (await lectorCheck.ReadAsync())
                {
                    if (lectorCheck.Depth > ProfundidadMaximaXml)
                    {
                        throw new InvalidOperationException(
                            $"El XML excede la profundidad máxima permitida ({ProfundidadMaximaXml} niveles).");
                    }
                }

                mem.Position = 0;
                using var lectorXml = XmlReader.Create(mem, configuracion);
                return await XDocument.LoadAsync(lectorXml, LoadOptions.None, cancellationToken);
            }
            catch (XmlException ex)
            {
                if (ex.Message.Contains("DTD", StringComparison.OrdinalIgnoreCase) ||
                    ex.Message.Contains("DOCTYPE", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "El XML contiene declaraciones DTD o entidades externas prohibidas (protección XXE).",
                        ex);
                }

                throw new InvalidOperationException(
                    "El contenido enviado no es un XML válido o está malformado.",
                    ex);
            }
        }

        private static bool DetectarFirmaDigital(XElement raiz)
        {
            XNamespace ds = "http://www.w3.org/2000/09/xmldsig#";
            var firma = raiz.Descendants(ds + "Signature").FirstOrDefault()
                ?? raiz.Descendants().FirstOrDefault(x => string.Equals(x.Name.LocalName, "Signature", StringComparison.OrdinalIgnoreCase));

            if (firma is null)
                return false;

            var signatureValue = firma.Descendants().FirstOrDefault(x =>
                string.Equals(x.Name.LocalName, "SignatureValue", StringComparison.OrdinalIgnoreCase))?.Value?.Trim();

            return !string.IsNullOrWhiteSpace(signatureValue);
        }

        // =====================================================
        // FACTURA SIMPLIFICADA PARA DEMOSTRACIÓN / PRUEBAS XML
        // =====================================================

        private static FacturaXmlExtraida LeerFacturaPrueba(
            XElement raiz,
            bool validarCuadreAritmeticoEstricto)
        {
            var fechaEmision = ObtenerFechaObligatoria(raiz, "FechaEmision");
            var fechaVencTexto = ObtenerTextoOpcional(raiz, "FechaVencimiento");
            DateOnly? fechaVencimiento = null;
            if (!string.IsNullOrWhiteSpace(fechaVencTexto))
            {
                if (!DateOnly.TryParseExact(fechaVencTexto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fv))
                    throw new InvalidOperationException("El campo FechaVencimiento debe usar el formato yyyy-MM-dd.");
                fechaVencimiento = fv;
            }

            var refRecepcionUnica = ObtenerTextoOpcional(raiz, "Recepcion");
            var refs = raiz.Elements("Recepcion")
                .Select(x => x.Value.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var descuentoTotal = ObtenerDecimalOpcional(raiz, "DescuentoTotal") ?? 0m;
            var subtotal = ObtenerDecimalObligatorio(raiz, "Subtotal");
            var impuesto = ObtenerDecimalObligatorio(raiz, "Impuesto");
            var importeTotal = ObtenerDecimalObligatorio(raiz, "ImporteTotal");

            var baseGravada = ObtenerDecimalOpcional(raiz, "BaseGravada") ?? (impuesto > 0m ? subtotal : 0m);
            var baseExonerada = ObtenerDecimalOpcional(raiz, "BaseExonerada") ?? (impuesto == 0m ? subtotal : 0m);
            var baseInafecta = ObtenerDecimalOpcional(raiz, "BaseInafecta") ?? 0m;

            var tieneFirma = DetectarFirmaDigital(raiz);

            var resultado = new FacturaXmlExtraida
            {
                RucEmisor = ObtenerTextoObligatorio(raiz, "RucEmisor"),
                RazonSocialEmisor = ObtenerTextoOpcional(raiz, "RazonSocial"),
                TipoComprobanteCodigo = ObtenerTextoObligatorio(raiz, "TipoComprobante"),
                Serie = ObtenerTextoObligatorio(raiz, "Serie").ToUpperInvariant(),
                Numero = ObtenerTextoObligatorio(raiz, "Numero"),
                FechaEmision = fechaEmision,
                FechaVencimiento = fechaVencimiento,
                MonedaCodigo = ObtenerTextoObligatorio(raiz, "Moneda").ToUpperInvariant(),
                NumeroOrdenCompra = ObtenerTextoOpcional(raiz, "OrdenCompra"),
                NumeroRecepcion = refRecepcionUnica ?? refs.FirstOrDefault(),
                ReferenciasRecepcion = refs,
                BaseGravada = baseGravada,
                BaseExonerada = baseExonerada,
                BaseInafecta = baseInafecta,
                DescuentoTotal = descuentoTotal,
                Subtotal = subtotal,
                Impuesto = impuesto,
                ImporteTotal = importeTotal,
                ContieneFirmaDigital = tieneFirma,
                EstadoFirmaDigital = tieneFirma ? "PRESENTE_NO_VERIFICADA" : "SIN_FIRMA"
            };

            foreach (var elementoDetalle in raiz.Elements("Detalle"))
            {
                var cantidad = ObtenerDecimalObligatorio(elementoDetalle, "Cantidad");
                var precio = ObtenerDecimalObligatorio(elementoDetalle, "PrecioUnitario");
                var importe = ObtenerDecimalObligatorio(elementoDetalle, "Importe");
                var pctImp = ObtenerDecimalOpcional(elementoDetalle, "PorcentajeImpuesto") ?? (impuesto > 0m ? 18m : 0m);
                var impImpuesto = ObtenerDecimalOpcional(elementoDetalle, "Impuesto") ?? Math.Round(importe * pctImp / 100m, 2);

                resultado.Detalles.Add(new FacturaXmlDetalleExtraido
                {
                    CodigoProducto = ObtenerTextoObligatorio(elementoDetalle, "CodigoProducto"),
                    Descripcion = ObtenerTextoObligatorio(elementoDetalle, "Descripcion"),
                    Cantidad = cantidad,
                    PrecioUnitario = precio,
                    DescuentoLinea = ObtenerDecimalOpcional(elementoDetalle, "Descuento") ?? 0m,
                    PorcentajeImpuesto = pctImp,
                    ImporteImpuesto = impImpuesto,
                    ImporteTotal = importe
                });
            }

            ValidarFacturaExtraida(resultado, validarCuadreAritmeticoEstricto);
            return resultado;
        }

        // =====================================================
        // FACTURA ELECTRÓNICA UBL 2.1
        // =====================================================

        private static FacturaXmlExtraida LeerFacturaUbl(
            XElement raiz,
            bool validarCuadreAritmeticoEstricto)
        {
            XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
            XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

            var tipoComprobante = ObtenerValorObligatorio(raiz.Element(cbc + "InvoiceTypeCode"), "tipo de comprobante");
            var identificador = ObtenerValorObligatorio(raiz.Element(cbc + "ID"), "serie y número");

            var partesDocumento = identificador.Split('-', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (partesDocumento.Length != 2)
                throw new InvalidOperationException("El identificador de la factura debe contener la serie y el número.");

            var fechaTexto = ObtenerValorObligatorio(raiz.Element(cbc + "IssueDate"), "fecha de emisión");
            if (!DateOnly.TryParseExact(fechaTexto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaEmision))
                throw new InvalidOperationException("La fecha de emisión del XML UBL no tiene el formato yyyy-MM-dd.");

            DateOnly? fechaVencimiento = null;
            var dueDateTexto = raiz.Element(cbc + "DueDate")?.Value?.Trim()
                ?? raiz.Element(cac + "PaymentTerms")?.Element(cbc + "PaymentDueDate")?.Value?.Trim();
            if (!string.IsNullOrWhiteSpace(dueDateTexto) &&
                DateOnly.TryParseExact(dueDateTexto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fv))
            {
                fechaVencimiento = fv;
            }

            var moneda = ObtenerValorObligatorio(raiz.Element(cbc + "DocumentCurrencyCode"), "moneda");
            var proveedor = raiz.Element(cac + "AccountingSupplierParty")
                ?? throw new InvalidOperationException("El XML no contiene los datos del proveedor emisor.");

            var rucEmisor = ObtenerRucEmisorUbl(proveedor, cac, cbc);
            var razonSocial = ObtenerRazonSocialUbl(proveedor, cac, cbc);

            var ordenCompra = raiz.Element(cac + "OrderReference")?.Element(cbc + "ID")?.Value?.Trim();
            var refsRecepcion = raiz.Elements(cac + "DespatchDocumentReference")
                .Select(x => x.Element(cbc + "ID")?.Value?.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var legalTotal = raiz.Element(cac + "LegalMonetaryTotal");
            var subtotal = ObtenerDecimal(legalTotal?.Element(cbc + "LineExtensionAmount"), "subtotal");
            var descuentoTotal = TryObtenerDecimalOpcional(legalTotal?.Element(cbc + "AllowanceTotalAmount")) ?? 0m;
            var impuesto = ObtenerDecimal(raiz.Element(cac + "TaxTotal")?.Element(cbc + "TaxAmount"), "impuesto");
            var total = ObtenerDecimal(legalTotal?.Element(cbc + "PayableAmount"), "importe total");

            decimal baseGravada = 0m, baseExonerada = 0m, baseInafecta = 0m;
            var taxSubtotals = raiz.Element(cac + "TaxTotal")?.Elements(cac + "TaxSubtotal").ToList() ?? [];
            foreach (var ts in taxSubtotals)
            {
                var taxable = TryObtenerDecimalOpcional(ts.Element(cbc + "TaxableAmount")) ?? 0m;
                var taxSchemeId = ts.Element(cac + "TaxCategory")?.Element(cac + "TaxScheme")?.Element(cbc + "ID")?.Value?.Trim();
                var taxCatId = ts.Element(cac + "TaxCategory")?.Element(cbc + "ID")?.Value?.Trim();
                if (taxSchemeId == "1000" || string.Equals(taxCatId, "S", StringComparison.OrdinalIgnoreCase))
                    baseGravada += taxable;
                else if (taxSchemeId == "9997" || string.Equals(taxCatId, "E", StringComparison.OrdinalIgnoreCase))
                    baseExonerada += taxable;
                else if (taxSchemeId == "9998" || string.Equals(taxCatId, "O", StringComparison.OrdinalIgnoreCase))
                    baseInafecta += taxable;
            }

            if (taxSubtotals.Count == 0)
            {
                if (impuesto > 0m) baseGravada = subtotal;
                else baseExonerada = subtotal;
            }

            var tieneFirma = DetectarFirmaDigital(raiz);

            var resultado = new FacturaXmlExtraida
            {
                RucEmisor = rucEmisor,
                RazonSocialEmisor = razonSocial,
                TipoComprobanteCodigo = tipoComprobante,
                Serie = partesDocumento[0].ToUpperInvariant(),
                Numero = partesDocumento[1],
                FechaEmision = fechaEmision,
                FechaVencimiento = fechaVencimiento,
                MonedaCodigo = moneda.ToUpperInvariant(),
                NumeroOrdenCompra = ordenCompra,
                NumeroRecepcion = refsRecepcion.FirstOrDefault(),
                ReferenciasRecepcion = refsRecepcion,
                BaseGravada = baseGravada,
                BaseExonerada = baseExonerada,
                BaseInafecta = baseInafecta,
                DescuentoTotal = descuentoTotal,
                Subtotal = subtotal,
                Impuesto = impuesto,
                ImporteTotal = total,
                ContieneFirmaDigital = tieneFirma,
                EstadoFirmaDigital = tieneFirma ? "PRESENTE_NO_VERIFICADA" : "SIN_FIRMA"
            };

            foreach (var linea in raiz.Elements(cac + "InvoiceLine"))
            {
                var cantidad = ObtenerDecimal(linea.Element(cbc + "InvoicedQuantity"), "cantidad de la línea");
                var importeLinea = ObtenerDecimal(linea.Element(cbc + "LineExtensionAmount"), "importe de la línea");
                var precioUnitario = ObtenerDecimal(linea.Element(cac + "Price")?.Element(cbc + "PriceAmount"), "precio unitario");

                var taxLinea = linea.Element(cac + "TaxTotal");
                var impLinea = TryObtenerDecimalOpcional(taxLinea?.Element(cbc + "TaxAmount"))
                    ?? Math.Round(importeLinea * (impuesto > 0m ? 0.18m : 0m), 2);
                var pctLinea = TryObtenerDecimalOpcional(taxLinea?.Element(cac + "TaxSubtotal")?.Element(cac + "TaxCategory")?.Element(cbc + "Percent"))
                    ?? (impLinea > 0m && importeLinea > 0m ? Math.Round(impLinea / importeLinea * 100m, 2) : (impuesto > 0m ? 18m : 0m));

                var descLinea = linea.Elements(cac + "AllowanceCharge")
                    .Where(a => string.Equals(a.Element(cbc + "ChargeIndicator")?.Value?.Trim(), "false", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => TryObtenerDecimalOpcional(a.Element(cbc + "Amount")) ?? 0m);

                var item = linea.Element(cac + "Item");
                var descripcion = item?.Element(cbc + "Description")?.Value?.Trim()
                    ?? item?.Element(cbc + "Name")?.Value?.Trim()
                    ?? string.Empty;

                var codigoProducto = item?.Element(cac + "SellersItemIdentification")?.Element(cbc + "ID")?.Value?.Trim()
                    ?? string.Empty;

                resultado.Detalles.Add(new FacturaXmlDetalleExtraido
                {
                    CodigoProducto = codigoProducto,
                    Descripcion = descripcion,
                    Cantidad = cantidad,
                    PrecioUnitario = precioUnitario,
                    DescuentoLinea = descLinea,
                    PorcentajeImpuesto = pctLinea,
                    ImporteImpuesto = impLinea,
                    ImporteTotal = importeLinea
                });
            }

            ValidarFacturaExtraida(resultado, validarCuadreAritmeticoEstricto);
            return resultado;
        }

        // =====================================================
        // VALIDACIONES
        // =====================================================

        private static void ValidarFacturaExtraida(
            FacturaXmlExtraida factura,
            bool validarCuadreAritmeticoEstricto)
        {
            if (string.IsNullOrWhiteSpace(factura.RucEmisor))
                throw new InvalidOperationException("El RUC del emisor es obligatorio.");

            if (factura.RucEmisor.Length != 11 || !factura.RucEmisor.All(char.IsDigit))
                throw new InvalidOperationException("El RUC del emisor debe contener exactamente 11 dígitos.");

            if (string.IsNullOrWhiteSpace(factura.TipoComprobanteCodigo))
                throw new InvalidOperationException("El tipo de comprobante es obligatorio.");

            if (string.IsNullOrWhiteSpace(factura.Serie))
                throw new InvalidOperationException("La serie del comprobante es obligatoria.");

            if (string.IsNullOrWhiteSpace(factura.Numero))
                throw new InvalidOperationException("El número del comprobante es obligatorio.");

            if (string.IsNullOrWhiteSpace(factura.MonedaCodigo))
                throw new InvalidOperationException("La moneda de la factura es obligatoria.");

            if (factura.Detalles.Count == 0)
                throw new InvalidOperationException("La factura no contiene productos.");

            if (factura.Detalles.Any(x => x.Cantidad <= 0))
                throw new InvalidOperationException("Las cantidades deben ser mayores que cero.");

            if (factura.Detalles.Any(x => x.PrecioUnitario < 0))
                throw new InvalidOperationException("Los precios unitarios no pueden ser negativos.");

            if (factura.Detalles.Any(x => x.ImporteTotal < 0))
                throw new InvalidOperationException("Los importes de las líneas no pueden ser negativos.");

            if (factura.Subtotal < 0)
                throw new InvalidOperationException("El subtotal no puede ser negativo.");

            if (factura.Impuesto < 0)
                throw new InvalidOperationException("El impuesto no puede ser negativo.");

            if (factura.ImporteTotal <= 0)
                throw new InvalidOperationException("El importe total debe ser mayor que cero.");

            if (!validarCuadreAritmeticoEstricto)
                return;

            var subtotalDetalles = Math.Round(factura.Detalles.Sum(x => x.ImporteTotal), 2);
            var subtotalCabecera = Math.Round(factura.Subtotal, 2);

            if (subtotalDetalles != subtotalCabecera)
                throw new InvalidOperationException("La suma de los productos no coincide con el subtotal de la factura.");

            var totalCalculado = Math.Round(factura.Subtotal + factura.Impuesto, 2);
            var totalDocumento = Math.Round(factura.ImporteTotal, 2);

            if (totalCalculado != totalDocumento)
                throw new InvalidOperationException("El subtotal más el impuesto no coincide con el importe total.");

            foreach (var detalle in factura.Detalles)
            {
                var importeCalculado = Math.Round(detalle.Cantidad * detalle.PrecioUnitario - detalle.DescuentoLinea, 2);
                var importeDocumento = Math.Round(detalle.ImporteTotal, 2);

                if (importeCalculado != importeDocumento)
                {
                    throw new InvalidOperationException(
                        $"El importe del producto {detalle.CodigoProducto} no coincide con cantidad por precio unitario.");
                }
            }
        }

        private static string ObtenerTextoObligatorio(XElement elemento, string nombre)
        {
            var valor = elemento.Element(nombre)?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(valor))
                throw new InvalidOperationException($"El XML no contiene el campo {nombre}.");
            return valor;
        }

        private static string? ObtenerTextoOpcional(XElement elemento, string nombre)
        {
            var valor = elemento.Element(nombre)?.Value?.Trim();
            return string.IsNullOrWhiteSpace(valor) ? null : valor;
        }

        private static decimal ObtenerDecimalObligatorio(XElement elemento, string nombre)
        {
            var valor = ObtenerTextoObligatorio(elemento, nombre);
            if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var resultado))
                throw new InvalidOperationException($"El valor de {nombre} no es válido.");
            return resultado;
        }

        private static decimal? ObtenerDecimalOpcional(XElement elemento, string nombre)
        {
            var valor = ObtenerTextoOpcional(elemento, nombre);
            if (valor is null) return null;
            if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var resultado))
                throw new InvalidOperationException($"El valor de {nombre} no es válido.");
            return resultado;
        }

        private static DateOnly ObtenerFechaObligatoria(XElement elemento, string nombre)
        {
            var valor = ObtenerTextoObligatorio(elemento, nombre);
            if (!DateOnly.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                throw new InvalidOperationException($"El campo {nombre} debe usar el formato yyyy-MM-dd.");
            return fecha;
        }

        private static string ObtenerRucEmisorUbl(XElement proveedor, XNamespace cac, XNamespace cbc)
        {
            var ruc = proveedor.Element(cac + "Party")?.Element(cac + "PartyIdentification")?.Element(cbc + "ID")?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(ruc))
            {
                ruc = proveedor.Descendants(cbc + "ID")
                    .FirstOrDefault(x => x.Value.Trim().Length == 11 && x.Value.Trim().All(char.IsDigit))
                    ?.Value.Trim();
            }
            return string.IsNullOrWhiteSpace(ruc)
                ? throw new InvalidOperationException("No se encontró el RUC del emisor.")
                : ruc;
        }

        private static string? ObtenerRazonSocialUbl(XElement proveedor, XNamespace cac, XNamespace cbc)
            => proveedor.Element(cac + "Party")?.Element(cac + "PartyLegalEntity")?.Element(cbc + "RegistrationName")?.Value?.Trim();

        private static string ObtenerValorObligatorio(XElement? elemento, string nombreCampo)
        {
            var valor = elemento?.Value?.Trim();
            return string.IsNullOrWhiteSpace(valor)
                ? throw new InvalidOperationException($"No se encontró {nombreCampo} en el XML.")
                : valor;
        }

        private static decimal ObtenerDecimal(XElement? elemento, string nombreCampo)
        {
            var valor = ObtenerValorObligatorio(elemento, nombreCampo);
            return !decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var resultado)
                ? throw new InvalidOperationException($"El valor de {nombreCampo} no es válido.")
                : resultado;
        }

        private static decimal? TryObtenerDecimalOpcional(XElement? elemento)
        {
            var valor = elemento?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(valor)) return null;
            return decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var resultado)
                ? resultado
                : null;
        }
    }
}
