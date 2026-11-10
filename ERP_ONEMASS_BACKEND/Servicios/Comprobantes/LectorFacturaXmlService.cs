using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace ERP_ONEMASS_BACKEND.Services.Comprobantes
{
    public class LectorFacturaXmlService
    {
        private const long MaximoCaracteresXml =
            10_000_000;

        public async Task<FacturaXmlExtraida> LeerAsync(
            Stream archivoXml,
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

            if (archivoXml.CanSeek)
            {
                archivoXml.Position = 0;
            }

            var configuracion = new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true,
                MaxCharactersInDocument = MaximoCaracteresXml
            };

            try
            {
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
                        "El archivo XML no contiene " +
                        "un elemento raíz válido."
                    );

                /*
                 * Formato simplificado para la demostración.
                 */
                if (string.Equals(
                    raiz.Name.LocalName,
                    "FacturaPrueba",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return LeerFacturaPrueba(raiz);
                }

                /*
                 * Formato UBL para facturas electrónicas.
                 */
                if (string.Equals(
                    raiz.Name.LocalName,
                    "Invoice",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return LeerFacturaUbl(raiz);
                }

                throw new InvalidOperationException(
                    $"El tipo de XML '{raiz.Name.LocalName}' " +
                    "no es compatible con OneMASS."
                );
            }
            catch (XmlException ex)
            {
                throw new InvalidOperationException(
                    "El contenido enviado no es un XML válido.",
                    ex
                );
            }
        }

        // =====================================================
        // FACTURA SIMPLIFICADA PARA DEMOSTRACIÓN
        // =====================================================

        private static FacturaXmlExtraida LeerFacturaPrueba(
            XElement raiz)
        {
            var fechaEmision = ObtenerFechaObligatoria(
                raiz,
                "FechaEmision"
            );

            var resultado = new FacturaXmlExtraida
            {
                RucEmisor = ObtenerTextoObligatorio(
                    raiz,
                    "RucEmisor"
                ),

                RazonSocialEmisor = ObtenerTextoOpcional(
                    raiz,
                    "RazonSocial"
                ),

                TipoComprobanteCodigo =
                    ObtenerTextoObligatorio(
                        raiz,
                        "TipoComprobante"
                    ),

                Serie = ObtenerTextoObligatorio(
                    raiz,
                    "Serie"
                ).ToUpperInvariant(),

                Numero = ObtenerTextoObligatorio(
                    raiz,
                    "Numero"
                ),

                FechaEmision = fechaEmision,

                MonedaCodigo = ObtenerTextoObligatorio(
                    raiz,
                    "Moneda"
                ).ToUpperInvariant(),

                NumeroOrdenCompra = ObtenerTextoOpcional(
                    raiz,
                    "OrdenCompra"
                ),

                NumeroRecepcion = ObtenerTextoOpcional(
                    raiz,
                    "Recepcion"
                ),

                Subtotal = ObtenerDecimalObligatorio(
                    raiz,
                    "Subtotal"
                ),

                Impuesto = ObtenerDecimalObligatorio(
                    raiz,
                    "Impuesto"
                ),

                ImporteTotal = ObtenerDecimalObligatorio(
                    raiz,
                    "ImporteTotal"
                )
            };

            foreach (var elementoDetalle
                     in raiz.Elements("Detalle"))
            {
                var detalle =
                    new FacturaXmlDetalleExtraido
                    {
                        CodigoProducto =
                            ObtenerTextoObligatorio(
                                elementoDetalle,
                                "CodigoProducto"
                            ),

                        Descripcion =
                            ObtenerTextoObligatorio(
                                elementoDetalle,
                                "Descripcion"
                            ),

                        Cantidad =
                            ObtenerDecimalObligatorio(
                                elementoDetalle,
                                "Cantidad"
                            ),

                        PrecioUnitario =
                            ObtenerDecimalObligatorio(
                                elementoDetalle,
                                "PrecioUnitario"
                            ),

                        ImporteTotal =
                            ObtenerDecimalObligatorio(
                                elementoDetalle,
                                "Importe"
                            )
                    };

                resultado.Detalles.Add(detalle);
            }

            ValidarFacturaExtraida(resultado);

            return resultado;
        }

        // =====================================================
        // FACTURA ELECTRÓNICA UBL
        // =====================================================

        private static FacturaXmlExtraida LeerFacturaUbl(
            XElement raiz)
        {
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
                StringSplitOptions.TrimEntries |
                StringSplitOptions.RemoveEmptyEntries
            );

            if (partesDocumento.Length != 2)
            {
                throw new InvalidOperationException(
                    "El identificador de la factura debe " +
                    "contener la serie y el número."
                );
            }

            var fechaTexto =
                ObtenerValorObligatorio(
                    raiz.Element(cbc + "IssueDate"),
                    "fecha de emisión"
                );

            if (!DateOnly.TryParseExact(
                fechaTexto,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fechaEmision))
            {
                throw new InvalidOperationException(
                    "La fecha de emisión del XML UBL " +
                    "no tiene el formato yyyy-MM-dd."
                );
            }

            var moneda =
                ObtenerValorObligatorio(
                    raiz.Element(
                        cbc + "DocumentCurrencyCode"
                    ),
                    "moneda"
                );

            var proveedor = raiz.Element(
                cac + "AccountingSupplierParty"
            );

            if (proveedor is null)
            {
                throw new InvalidOperationException(
                    "El XML no contiene los datos " +
                    "del proveedor emisor."
                );
            }

            var rucEmisor = ObtenerRucEmisorUbl(
                proveedor,
                cac,
                cbc
            );

            var razonSocial = ObtenerRazonSocialUbl(
                proveedor,
                cac,
                cbc
            );

            var ordenCompra = raiz
                .Element(cac + "OrderReference")?
                .Element(cbc + "ID")?
                .Value?
                .Trim();

            var subtotal = ObtenerDecimal(
                raiz
                    .Element(
                        cac + "LegalMonetaryTotal"
                    )?
                    .Element(
                        cbc + "LineExtensionAmount"
                    ),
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
                    .Element(
                        cac + "LegalMonetaryTotal"
                    )?
                    .Element(cbc + "PayableAmount"),
                "importe total"
            );

            var resultado = new FacturaXmlExtraida
            {
                RucEmisor = rucEmisor,
                RazonSocialEmisor = razonSocial,
                TipoComprobanteCodigo =
                    tipoComprobante,
                Serie = partesDocumento[0]
                    .ToUpperInvariant(),
                Numero = partesDocumento[1],
                FechaEmision = fechaEmision,
                MonedaCodigo = moneda
                    .ToUpperInvariant(),
                NumeroOrdenCompra = ordenCompra,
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
                    linea.Element(
                        cbc + "InvoicedQuantity"
                    ),
                    "cantidad de la línea"
                );

                var importeLinea = ObtenerDecimal(
                    linea.Element(
                        cbc + "LineExtensionAmount"
                    ),
                    "importe de la línea"
                );

                var precioUnitario = ObtenerDecimal(
                    linea
                        .Element(cac + "Price")?
                        .Element(cbc + "PriceAmount"),
                    "precio unitario"
                );

                var item = linea.Element(
                    cac + "Item"
                );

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
                    .Element(
                        cac +
                        "SellersItemIdentification"
                    )?
                    .Element(cbc + "ID")?
                    .Value?
                    .Trim()
                    ?? string.Empty;

                resultado.Detalles.Add(
                    new FacturaXmlDetalleExtraido
                    {
                        CodigoProducto =
                            codigoProducto,

                        Descripcion =
                            descripcion,

                        Cantidad =
                            cantidad,

                        PrecioUnitario =
                            precioUnitario,

                        ImporteTotal =
                            importeLinea
                    }
                );
            }

            ValidarFacturaExtraida(resultado);

            return resultado;
        }

        // =====================================================
        // VALIDACIONES
        // =====================================================

        private static void ValidarFacturaExtraida(
            FacturaXmlExtraida factura)
        {
            if (string.IsNullOrWhiteSpace(
                factura.RucEmisor))
            {
                throw new InvalidOperationException(
                    "El RUC del emisor es obligatorio."
                );
            }

            if (factura.RucEmisor.Length != 11 ||
                !factura.RucEmisor.All(char.IsDigit))
            {
                throw new InvalidOperationException(
                    "El RUC del emisor debe contener " +
                    "exactamente 11 dígitos."
                );
            }

            if (string.IsNullOrWhiteSpace(
                factura.TipoComprobanteCodigo))
            {
                throw new InvalidOperationException(
                    "El tipo de comprobante es obligatorio."
                );
            }

            if (string.IsNullOrWhiteSpace(
                factura.Serie))
            {
                throw new InvalidOperationException(
                    "La serie del comprobante es obligatoria."
                );
            }

            if (string.IsNullOrWhiteSpace(
                factura.Numero))
            {
                throw new InvalidOperationException(
                    "El número del comprobante es obligatorio."
                );
            }

            if (string.IsNullOrWhiteSpace(
                factura.MonedaCodigo))
            {
                throw new InvalidOperationException(
                    "La moneda de la factura es obligatoria."
                );
            }

            if (factura.Detalles.Count == 0)
            {
                throw new InvalidOperationException(
                    "La factura no contiene productos."
                );
            }

            if (factura.Detalles.Any(
                x => x.Cantidad <= 0))
            {
                throw new InvalidOperationException(
                    "Las cantidades deben ser " +
                    "mayores que cero."
                );
            }

            if (factura.Detalles.Any(
                x => x.PrecioUnitario < 0))
            {
                throw new InvalidOperationException(
                    "Los precios unitarios no pueden " +
                    "ser negativos."
                );
            }

            if (factura.Detalles.Any(
                x => x.ImporteTotal < 0))
            {
                throw new InvalidOperationException(
                    "Los importes de las líneas no pueden " +
                    "ser negativos."
                );
            }

            if (factura.Subtotal < 0)
            {
                throw new InvalidOperationException(
                    "El subtotal no puede ser negativo."
                );
            }

            if (factura.Impuesto < 0)
            {
                throw new InvalidOperationException(
                    "El impuesto no puede ser negativo."
                );
            }

            if (factura.ImporteTotal <= 0)
            {
                throw new InvalidOperationException(
                    "El importe total debe ser mayor " +
                    "que cero."
                );
            }

            var subtotalDetalles = Math.Round(
                factura.Detalles.Sum(
                    x => x.ImporteTotal
                ),
                2
            );

            var subtotalCabecera = Math.Round(
                factura.Subtotal,
                2
            );

            if (subtotalDetalles != subtotalCabecera)
            {
                throw new InvalidOperationException(
                    "La suma de los productos no coincide " +
                    "con el subtotal de la factura."
                );
            }

            var totalCalculado = Math.Round(
                factura.Subtotal +
                factura.Impuesto,
                2
            );

            var totalDocumento = Math.Round(
                factura.ImporteTotal,
                2
            );

            if (totalCalculado != totalDocumento)
            {
                throw new InvalidOperationException(
                    "El subtotal más el impuesto no " +
                    "coincide con el importe total."
                );
            }

            foreach (var detalle in factura.Detalles)
            {
                var importeCalculado = Math.Round(
                    detalle.Cantidad *
                    detalle.PrecioUnitario,
                    2
                );

                var importeDocumento = Math.Round(
                    detalle.ImporteTotal,
                    2
                );

                if (importeCalculado != importeDocumento)
                {
                    throw new InvalidOperationException(
                        $"El importe del producto " +
                        $"{detalle.CodigoProducto} no coincide " +
                        "con cantidad por precio unitario."
                    );
                }
            }
        }

        // =====================================================
        // FUNCIONES AUXILIARES PARA FACTURA PRUEBA
        // =====================================================

        private static string ObtenerTextoObligatorio(
            XElement elemento,
            string nombre)
        {
            var valor = elemento
                .Element(nombre)?
                .Value
                .Trim();

            if (string.IsNullOrWhiteSpace(valor))
            {
                throw new InvalidOperationException(
                    $"El XML no contiene el campo {nombre}."
                );
            }

            return valor;
        }

        private static string? ObtenerTextoOpcional(
            XElement elemento,
            string nombre)
        {
            var valor = elemento
                .Element(nombre)?
                .Value
                .Trim();

            return string.IsNullOrWhiteSpace(valor)
                ? null
                : valor;
        }

        private static decimal ObtenerDecimalObligatorio(
            XElement elemento,
            string nombre)
        {
            var valor = ObtenerTextoObligatorio(
                elemento,
                nombre
            );

            if (!decimal.TryParse(
                valor,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var resultado))
            {
                throw new InvalidOperationException(
                    $"El valor de {nombre} no es válido."
                );
            }

            return resultado;
        }

        private static DateOnly ObtenerFechaObligatoria(
            XElement elemento,
            string nombre)
        {
            var valor = ObtenerTextoObligatorio(
                elemento,
                nombre
            );

            if (!DateOnly.TryParseExact(
                valor,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fecha))
            {
                throw new InvalidOperationException(
                    $"El campo {nombre} debe usar " +
                    "el formato yyyy-MM-dd."
                );
            }

            return fecha;
        }

        // =====================================================
        // FUNCIONES AUXILIARES PARA UBL
        // =====================================================

        private static string ObtenerRucEmisorUbl(
            XElement proveedor,
            XNamespace cac,
            XNamespace cbc)
        {
            var ruc = proveedor
                .Element(cac + "Party")?
                .Element(
                    cac + "PartyIdentification"
                )?
                .Element(cbc + "ID")?
                .Value?
                .Trim();

            if (string.IsNullOrWhiteSpace(ruc))
            {
                ruc = proveedor
                    .Descendants(cbc + "ID")
                    .FirstOrDefault(
                        x =>
                            x.Value.Trim().Length == 11 &&
                            x.Value.Trim()
                                .All(char.IsDigit)
                    )?
                    .Value
                    .Trim();
            }

            if (string.IsNullOrWhiteSpace(ruc))
            {
                throw new InvalidOperationException(
                    "No se encontró el RUC del emisor."
                );
            }

            return ruc;
        }

        private static string? ObtenerRazonSocialUbl(
            XElement proveedor,
            XNamespace cac,
            XNamespace cbc)
        {
            return proveedor
                .Element(cac + "Party")?
                .Element(
                    cac + "PartyLegalEntity"
                )?
                .Element(
                    cbc + "RegistrationName"
                )?
                .Value?
                .Trim();
        }

        private static string ObtenerValorObligatorio(
            XElement? elemento,
            string nombreCampo)
        {
            var valor = elemento?.Value?.Trim();

            if (string.IsNullOrWhiteSpace(valor))
            {
                throw new InvalidOperationException(
                    $"No se encontró {nombreCampo} " +
                    "en el XML."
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
                    $"El valor de {nombreCampo} " +
                    "no es válido."
                );
            }

            return resultado;
        }
    }
}