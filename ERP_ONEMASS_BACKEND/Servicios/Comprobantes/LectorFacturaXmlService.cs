using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace ERP_ONEMASS_BACKEND.Services.Comprobantes
{
    public class LectorFacturaXmlService
    {
        public async Task<FacturaXmlExtraida> LeerAsync(
            Stream archivoXml,
            CancellationToken cancellationToken = default)
        {
            var configuracion = new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true,
                MaxCharactersInDocument = 10_000_000
            };

            using var lectorXml = XmlReader.Create(
                archivoXml,
                configuracion
            );

            var documento = await XDocument.LoadAsync(
                lectorXml,
                LoadOptions.None,
                cancellationToken
            );

            var raiz = documento.Root
                ?? throw new InvalidOperationException(
                    "El archivo XML no contiene un documento válido."
                );

            XNamespace cbc =
                "urn:oasis:names:specification:ubl:schema:xsd:" +
                "CommonBasicComponents-2";

            XNamespace cac =
                "urn:oasis:names:specification:ubl:schema:xsd:" +
                "CommonAggregateComponents-2";

            var tipoComprobante =
                ObtenerValorObligatorio(
                    raiz.Element(cbc + "InvoiceTypeCode"),
                    "tipo de comprobante"
                );

            var identificador =
                ObtenerValorObligatorio(
                    raiz.Element(cbc + "ID"),
                    "serie y número"
                );

            var partesDocumento = identificador.Split(
                '-',
                2,
                StringSplitOptions.TrimEntries
            );

            if (partesDocumento.Length != 2)
            {
                throw new InvalidOperationException(
                    "El identificador del comprobante debe contener " +
                    "serie y número."
                );
            }

            var fechaTexto =
                ObtenerValorObligatorio(
                    raiz.Element(cbc + "IssueDate"),
                    "fecha de emisión"
                );

            if (!DateOnly.TryParse(
                fechaTexto,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fechaEmision))
            {
                throw new InvalidOperationException(
                    "La fecha de emisión del XML no es válida."
                );
            }

            var moneda =
                ObtenerValorObligatorio(
                    raiz.Element(cbc + "DocumentCurrencyCode"),
                    "moneda"
                );

            var proveedor = raiz
                .Element(cac + "AccountingSupplierParty");

            var rucEmisor = proveedor?
                .Descendants(cbc + "ID")
                .FirstOrDefault()?
                .Value?
                .Trim();

            if (string.IsNullOrWhiteSpace(rucEmisor))
            {
                throw new InvalidOperationException(
                    "No se encontró el RUC del emisor."
                );
            }

            var subtotal = ObtenerDecimal(
                raiz
                    .Element(cac + "LegalMonetaryTotal")?
                    .Element(cbc + "LineExtensionAmount"),
                "subtotal"
            );

            var impuesto = ObtenerDecimal(
                raiz
                    .Element(cac + "TaxTotal")?
                    .Element(cbc + "TaxAmount"),
                "impuesto"
            );

            var total = ObtenerDecimal(
                raiz
                    .Element(cac + "LegalMonetaryTotal")?
                    .Element(cbc + "PayableAmount"),
                "importe total"
            );

            var resultado = new FacturaXmlExtraida
            {
                RucEmisor = rucEmisor,
                TipoComprobanteCodigo = tipoComprobante,
                Serie = partesDocumento[0].ToUpperInvariant(),
                Numero = partesDocumento[1],
                FechaEmision = fechaEmision,
                MonedaCodigo = moneda.ToUpperInvariant(),
                Subtotal = subtotal,
                Impuesto = impuesto,
                ImporteTotal = total
            };

            var lineas = raiz.Elements(
                cac + "InvoiceLine"
            );

            foreach (var linea in lineas)
            {
                var cantidad = ObtenerDecimal(
                    linea.Element(cbc + "InvoicedQuantity"),
                    "cantidad de la línea"
                );

                var importeLinea = ObtenerDecimal(
                    linea.Element(cbc + "LineExtensionAmount"),
                    "importe de la línea"
                );

                var precioUnitario = ObtenerDecimal(
                    linea
                        .Element(cac + "Price")?
                        .Element(cbc + "PriceAmount"),
                    "precio unitario"
                );

                var item = linea.Element(cac + "Item");

                var descripcion =
                    item?
                        .Element(cbc + "Description")?
                        .Value?
                        .Trim()
                    ??
                    item?
                        .Element(cbc + "Name")?
                        .Value?
                        .Trim()
                    ??
                    string.Empty;

                var codigoProducto = item?
                    .Element(cac + "SellersItemIdentification")?
                    .Element(cbc + "ID")?
                    .Value?
                    .Trim()
                    ?? string.Empty;

                resultado.Detalles.Add(
                    new FacturaXmlDetalleExtraido
                    {
                        CodigoProducto = codigoProducto,
                        Descripcion = descripcion,
                        Cantidad = cantidad,
                        PrecioUnitario = precioUnitario,
                        ImporteTotal = importeLinea
                    }
                );
            }

            if (resultado.Detalles.Count == 0)
            {
                throw new InvalidOperationException(
                    "El XML no contiene líneas de factura."
                );
            }

            return resultado;
        }

        private static string ObtenerValorObligatorio(
            XElement? elemento,
            string nombreCampo)
        {
            var valor = elemento?.Value?.Trim();

            if (string.IsNullOrWhiteSpace(valor))
            {
                throw new InvalidOperationException(
                    $"No se encontró {nombreCampo} en el XML."
                );
            }

            return valor;
        }

        private static decimal ObtenerDecimal(
            XElement? elemento,
            string nombreCampo)
        {
            var valor = ObtenerValorObligatorio(
                elemento,
                nombreCampo
            );

            if (!decimal.TryParse(
                valor,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var resultado))
            {
                throw new InvalidOperationException(
                    $"El valor de {nombreCampo} no es válido."
                );
            }

            return resultado;
        }
    }
}