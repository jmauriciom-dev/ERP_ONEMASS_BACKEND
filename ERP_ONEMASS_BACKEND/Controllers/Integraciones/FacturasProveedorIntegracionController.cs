using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Integraciones
{
    [ApiController]
    [Route("api/integraciones/proveedores/facturas")]
    public class FacturasProveedorIntegracionController
        : ControllerBase
    {
        private const int TamanoMaximoCaracteres =
            5 * 1024 * 1024;

        private readonly ApplicationDbContext _context;

        public FacturasProveedorIntegracionController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Recibir(
            [FromBody] RecibirFacturaXmlDto dto,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(dto.ContenidoXml))
            {
                return BadRequest(new
                {
                    mensaje = "El contenido XML es obligatorio."
                });
            }

            if (dto.ContenidoXml.Length >
                TamanoMaximoCaracteres)
            {
                return BadRequest(new
                {
                    mensaje = "El XML supera el límite de 5 MB."
                });
            }

            var idempotencyKey =
                dto.IdempotencyKey.Trim();

            var existeIdempotencia =
                await _context.DocumentoProveedorRecibido
                    .AnyAsync(
                        x => x.IdempotencyKey ==
                            idempotencyKey,
                        cancellationToken
                    );

            if (existeIdempotencia)
            {
                return Conflict(new
                {
                    mensaje = "La transmisión ya fue recibida."
                });
            }

            try
            {
                ValidarXmlSeguro(dto.ContenidoXml);
            }
            catch (XmlException ex)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El contenido enviado no es un XML válido.",
                    detalle = ex.Message
                });
            }

            var hash = CalcularSha256(
                dto.ContenidoXml
            );

            var existeHash =
                await _context.DocumentoProveedorRecibido
                    .AnyAsync(
                        x => x.HashSha256 == hash,
                        cancellationToken
                    );

            if (existeHash)
            {
                return Conflict(new
                {
                    mensaje = "El mismo XML ya fue recibido."
                });
            }

            var ahoraUtc = DateTime.UtcNow;

            var documento =
                new DocumentoProveedorRecibido
                {
                    ProveedorId = null,
                    ComprobanteProveedorId = null,

                    FechaRecepcionUtc = ahoraUtc,

                    CanalRecepcion =
                        CanalRecepcionDocumento.ApiProveedor,

                    NombreArchivoOriginal =
                        Path.GetFileName(dto.NombreArchivo),

                    NombreArchivoAlmacenado = null,
                    RutaAlmacenamientoXml = null,

                    TipoContenido = "application/xml",

                    TamanoBytes =
                        Encoding.UTF8.GetByteCount(
                            dto.ContenidoXml
                        ),

                    HashSha256 = hash,

                    EstadoProcesamiento =
                        EstadoProcesamientoDocumento.Recibido,

                    MensajeError = null,

                    IdempotencyKey = idempotencyKey,

                    ContenidoXml = dto.ContenidoXml,

                    NumeroIntentosProcesamiento = 0,
                    FechaCreacion = ahoraUtc
                };

            _context.DocumentoProveedorRecibido.Add(
                documento
            );

            await _context.SaveChangesAsync(
                cancellationToken
            );

            var respuesta =
                new DocumentoProveedorRecibidoRespuestaDto(
                    documento.DocumentoProveedorRecibidoId,
                    documento.EstadoProcesamiento.ToString(),
                    documento.FechaRecepcionUtc,
                    documento.NombreArchivoOriginal,
                    documento.TamanoBytes,
                    documento.HashSha256,
                    documento.IdempotencyKey,
                    documento.CanalRecepcion.ToString(),
                    "Factura XML recibida correctamente."
                );

            return Accepted(respuesta);
        }

        private static void ValidarXmlSeguro(
            string contenidoXml)
        {
            var configuracion =
                new XmlReaderSettings
                {
                    DtdProcessing =
                        DtdProcessing.Prohibit,

                    XmlResolver = null,

                    MaxCharactersInDocument =
                        TamanoMaximoCaracteres
                };

            using var lectorTexto =
                new StringReader(contenidoXml);

            using var lectorXml =
                XmlReader.Create(
                    lectorTexto,
                    configuracion
                );

            XDocument.Load(
                lectorXml,
                LoadOptions.None
            );
        }

        private static string CalcularSha256(
            string contenido)
        {
            var bytes =
                Encoding.UTF8.GetBytes(contenido);

            var hash =
                SHA256.HashData(bytes);

            return Convert
                .ToHexString(hash)
                .ToLowerInvariant();
        }

        [HttpGet]
        public async Task<IActionResult> Listar(
    CancellationToken cancellationToken)
        {
            var documentos =
                await _context.DocumentoProveedorRecibido
                    .AsNoTracking()
                    .OrderByDescending(
                        x => x.FechaRecepcionUtc
                    )
                    .Select(x => new
                    {
                        x.DocumentoProveedorRecibidoId,
                        x.FechaRecepcionUtc,
                        x.NombreArchivoOriginal,
                        x.TamanoBytes,
                        EstadoProcesamiento =
                            x.EstadoProcesamiento.ToString(),
                        CanalRecepcion =
                            x.CanalRecepcion.ToString(),
                        x.IdempotencyKey,
                        x.MensajeError
                    })
                    .ToListAsync(cancellationToken);

            return Ok(documentos);
        }
    }
}