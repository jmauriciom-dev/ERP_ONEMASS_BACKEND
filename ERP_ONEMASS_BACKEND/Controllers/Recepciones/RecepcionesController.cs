using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[Route("api/recepciones")]
public class RecepcionesController : ControllerBase
{
    private const string Pruebas = RolesErp.AccesoGeneralPruebas;

    // PO.02.01 y PO.02.02: llegada, guía, descarga y conteo.
    private const string RolesOperacion = "OPERADOR_RECEPCION," + Pruebas;

    // PO.02.03: inspección y clasificación de lotes.
    private const string RolesCalidad = "INSPECTOR_CALIDAD," + Pruebas;

    // PO.02.04: factura.
    private const string RolesComprobante = "OPERADOR_RECEPCION,ANALISTA_CXP," + Pruebas;

    // PO.02.05: registro de discrepancias.
    private const string RolesDiscrepancias = "OPERADOR_RECEPCION,INSPECTOR_CALIDAD," + Pruebas;

    private readonly DARecepcion _da;
    private readonly DARecepcionDocumental _documental;
    private readonly DAConteoRecepcion _conteo;
    private readonly DAInspeccionCalidad _calidad;
    private readonly DAComprobanteRecepcion _comprobante;
    private readonly DACierreRecepcion _cierre;
    private readonly DASimulacionFacturaProveedor _simulacion;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<RecepcionesController> _logger;

    public RecepcionesController(
        DARecepcion da,
        DARecepcionDocumental documental,
        DAConteoRecepcion conteo,
        DAInspeccionCalidad calidad,
        DAComprobanteRecepcion comprobante,
        DACierreRecepcion cierre,
        DASimulacionFacturaProveedor simulacion,
        IHostEnvironment environment,
        ILogger<RecepcionesController> logger)
    {
        _da = da;
        _documental = documental;
        _conteo = conteo;
        _calidad = calidad;
        _comprobante = comprobante;
        _cierre = cierre;
        _simulacion = simulacion;
        _environment = environment;
        _logger = logger;
    }

    private int? UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;

    private string NombreUsuarioActual =>
        User.FindFirstValue(ClaimTypes.Name) ?? "";

    private async Task ExigirNoEsCreadorAsync(long recepcionId)
    {
        if (User.IsInRole(RolesErp.AccesoGeneralPruebas))
            return;

        var recepcion = await _da.CargarAsync(recepcionId);

        if (recepcion.CreadoPorUsuarioId is int creador
            && creador == UsuarioActualId)
        {
            throw new UnauthorizedAccessException(
                "Separación de funciones: no puedes inspeccionar una recepción que tú mismo registraste.");
        }
    }

    [HttpGet]
    public Task<IActionResult> Listar([FromQuery] string? estado, [FromQuery] int? sucursalId = null)
        => Ejecutar(() => _da.ListarAsync(estado, sucursalId));

    [HttpGet("bandeja")]
    public Task<IActionResult> ListarBandeja(
        [FromQuery] string? estado,
        [FromQuery] string? buscarTexto,
        [FromQuery] int pagina = 1,
        [FromQuery] int? sucursalId = null)
        => Ejecutar(() => _da.ListarBandejaAsync(
            estado,
            buscarTexto,
            pagina,
            registrosPorPagina: 15,
            sucursalId));

    [HttpGet("{id:long}")]
    public Task<IActionResult> Obtener(long id)
        => Ejecutar<RecepcionDto?>(
            () => _da.ObtenerAsync(id),
            recepcion => recepcion is null
                ? NotFound(new { mensaje = "Recepción no encontrada." })
                : Ok(recepcion));

    [HttpGet("almacenes")]
    public Task<IActionResult> Almacenes([FromQuery] int? sucursalId = null)
        => Ejecutar(() => _cierre.ListarAlmacenesAsync(sucursalId));

    [HttpGet("{id:long}/bitacora")]
    public Task<IActionResult> Bitacora(long id)
        => Ejecutar(() => _cierre.ListarBitacoraAsync(id));

    [HttpGet("{id:long}/discrepancias")]
    public Task<IActionResult> ResumenDiscrepancias(long id)
        => Ejecutar(() => _cierre.ObtenerResumenAsync(id));

    [HttpGet("ordenes-pendientes")]
    public Task<IActionResult> OrdenesPendientes([FromQuery] int? sucursalId = null)
        => Ejecutar(() => _documental.ListarOrdenesPendientesAsync(sucursalId));

    [HttpGet("pendientes-facturacion")]
    [Authorize(Roles = "OPERADOR_RECEPCION,INSPECTOR_CALIDAD,CONTROL_INVENTARIO,CONTROL_PATRIMONIAL,ANALISTA_CXP,CONTADOR,CONTADOR_GENERAL," + RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> PendientesFacturacion(
        [FromQuery] int? sucursalId = null,
        [FromQuery] int? proveedorId = null,
        [FromQuery] long? ordenCompraId = null,
        [FromQuery] string? monedaCodigo = null,
        CancellationToken cancellationToken = default)
        => Ejecutar(() => _da.ListarPendientesFacturacionAsync(
            sucursalId,
            proveedorId,
            ordenCompraId,
            monedaCodigo,
            cancellationToken));

    [HttpGet("dashboard-kpis")]
    public Task<IActionResult> ObtenerDashboardKpis([FromQuery] int? sucursalId = null)
        => Ejecutar(() => _da.ObtenerDashboardKpisAsync(sucursalId));

    [HttpPost]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> RegistrarLlegada(
        [FromBody] RegistrarLlegadaDto dto)
        => Ejecutar(
            () => _documental.RegistrarLlegadaAsync(dto, UsuarioActualId),
            recepcion => CreatedAtAction(
                nameof(Obtener),
                new { id = recepcion.Id },
                recepcion));

    [HttpPost("{id:long}/guia")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> VerificarGuia(
        long id,
        [FromBody] VerificarGuiaDto dto)
        => Ejecutar(() =>
            _documental.VerificarGuiaAsync(id, dto, UsuarioActualId));

    [HttpPost("{id:long}/descarga")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> RegistrarDescarga(
        long id,
        [FromBody] RegistrarDescargaDto dto)
        => Ejecutar(() =>
            _conteo.RegistrarDescargaAsync(id, dto, UsuarioActualId));

    [HttpPost("{id:long}/conteo")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> RegistrarConteo(
        long id,
        [FromBody] RegistrarConteoDto dto)
        => Ejecutar(() =>
            _conteo.RegistrarConteoAsync(id, dto, UsuarioActualId));

    [HttpPost("{id:long}/inspeccion")]
    [Authorize(Roles = RolesCalidad)]
    public Task<IActionResult> RegistrarInspeccion(
        long id,
        [FromBody] RegistrarInspeccionDto dto)
        => Ejecutar(async () =>
        {
            await ExigirNoEsCreadorAsync(id);
            return await _calidad.RegistrarInspeccionAsync(
                id,
                dto,
                UsuarioActualId);
        });

    [HttpPost("{id:long}/clasificacion")]
    [Authorize(Roles = RolesCalidad)]
    public Task<IActionResult> ClasificarLotes(long id)
        => Ejecutar(async () =>
        {
            await ExigirNoEsCreadorAsync(id);
            return await _calidad.ClasificarLotesAsync(id, UsuarioActualId);
        });

    [HttpPost("{id:long}/comprobante")]
    [Authorize(Roles = RolesComprobante)]
    public Task<IActionResult> RegistrarComprobante(
        long id,
        [FromBody] RegistrarComprobanteDto dto)
        => Ejecutar(() =>
            _comprobante.RegistrarComprobanteAsync(id, dto, UsuarioActualId));

    [HttpPost("{id:long}/comprobante/validar")]
    [Authorize(Roles = RolesComprobante)]
    public Task<IActionResult> ValidarComprobante(long id)
        => Ejecutar(() =>
            _comprobante.ValidarComprobanteAsync(id, UsuarioActualId));

    [HttpPost("{id:long}/simular-factura-proveedor")]
    [Authorize(Roles = "OPERADOR_RECEPCION," + RolesErp.AccesoGeneralPruebas)]
    public async Task<IActionResult> SimularFacturaProveedor(
        long id,
        [FromBody] SimularFacturaProveedorDto dto,
        CancellationToken cancellationToken)
    {
        if (_environment.IsProduction())
        {
            return NotFound(new { mensaje = "El simulador de facturas no está disponible en este entorno." });
        }

        try
        {
            var resultado = await _simulacion.SimularFacturaAsync(
                id,
                dto,
                UsuarioActualId,
                cancellationToken);

            if (resultado.TipoResultado == "EXISTENTE")
            {
                return Ok(resultado);
            }

            return StatusCode(StatusCodes.Status201Created, resultado);
        }
        catch (SimulacionFacturaException ex)
        {
            return StatusCode(ex.StatusCode, new { mensaje = ex.Message });
        }
        catch (AlcanceSucursalException ex)
        {
            return ex.Tipo switch
            {
                TipoErrorAlcanceSucursal.DatosInvalidos =>
                    BadRequest(new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.NoAutenticado =>
                    Unauthorized(new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.AccesoDenegado =>
                    StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.NoEncontrado =>
                    NotFound(new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.NoProcesable =>
                    StatusCode(StatusCodes.Status422UnprocessableEntity, new { mensaje = ex.Message }),
                _ => StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Ocurrió un error al validar el acceso a la sucursal." })
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message });
        }
    }

    [HttpPost("{id:long}/discrepancias")]
    [Authorize(Roles = RolesDiscrepancias)]
    public Task<IActionResult> RegistrarDiscrepancias(
        long id,
        [FromBody] RegistrarDiscrepanciasDto dto)
        => Ejecutar(() =>
            _cierre.RegistrarDiscrepanciasAsync(id, dto, UsuarioActualId));

    [HttpPost("{id:long}/orden-ingreso")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> EmitirOrdenIngreso(
        long id,
        [FromBody] EmitirOrdenIngresoDto dto)
    {
        // El nombre se obtiene de la sesión autenticada, no del texto enviado por el cliente.
        var nombre = NombreUsuarioActual;

        if (!string.IsNullOrWhiteSpace(nombre))
            dto.AutorizadoPor = nombre;

        return Ejecutar(() =>
            _cierre.EmitirOrdenIngresoAsync(id, dto, UsuarioActualId));
    }

    private async Task<IActionResult> Ejecutar<T>(
        Func<Task<T>> accion,
        Func<T, IActionResult>? exito = null)
    {
        try
        {
            var resultado = await accion();
            return exito is null ? Ok(resultado) : exito(resultado);
        }
        catch (AlcanceSucursalException ex)
        {
            return ex.Tipo switch
            {
                TipoErrorAlcanceSucursal.DatosInvalidos =>
                    BadRequest(new { mensaje = ex.Message }),

                TipoErrorAlcanceSucursal.NoAutenticado =>
                    Unauthorized(new { mensaje = ex.Message }),

                TipoErrorAlcanceSucursal.AccesoDenegado =>
                    StatusCode(
                        StatusCodes.Status403Forbidden,
                        new { mensaje = ex.Message }),

                TipoErrorAlcanceSucursal.NoEncontrado =>
                    NotFound(new { mensaje = ex.Message }),

                TipoErrorAlcanceSucursal.NoProcesable =>
                    Conflict(new { mensaje = ex.Message }),

                _ => StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "Ocurrió un error al validar el acceso a la sucursal." })
            };
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains(
                "no encontrada",
                StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(new { mensaje = ex.Message });
            }

            return BadRequest(new { mensaje = ex.Message });
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(
                ex,
                "Conflicto de concurrencia en recepciones.");

            return Conflict(new
            {
                mensaje = "Otro usuario modificó esta recepción al mismo tiempo. Recargue los datos e intente de nuevo."
            });
        }
        catch (DbUpdateException ex)
        {
            var sqlEx = ex.InnerException as SqlException;

            _logger.LogError(
                ex,
                "Error SQL ({SqlNumber}) al guardar en recepciones: {Detalle}",
                sqlEx?.Number,
                sqlEx?.Message ?? ex.InnerException?.Message);

            if (sqlEx is { Number: 2601 or 2627 })
            {
                return Conflict(new
                {
                    mensaje = "Ya existe un registro con la misma serie, número o clave única.",
                    detalle = sqlEx.Message
                });
            }

            if (sqlEx is { Number: 547 })
            {
                return BadRequest(new
                {
                    mensaje = "Error de integridad referencial: un código o ID relacionado no existe en los maestros.",
                    detalle = sqlEx.Message
                });
            }

            return BadRequest(new
            {
                mensaje = "No se pudo guardar el registro en base de datos por validación de esquema.",
                detalle = sqlEx?.Message
                    ?? ex.InnerException?.Message
                    ?? ex.Message
            });
        }
    }
}