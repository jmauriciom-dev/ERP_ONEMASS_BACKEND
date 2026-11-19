using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/sucursales")]
    public class SucursalBackController : ControllerBase
    {
        private const string RolesLectura =
            "GESTOR_MAESTROS,ANALISTA_COMPRAS,OPERADOR_RECEPCION,CONTROL_INVENTARIO," +
            "COORDINADOR_DISTRIBUCION,ANALISTA_PLANEAMIENTO," +
            RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas;

        private const string RolesEscritura =
            "GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas;

        private readonly DASucursal _daSucursal;
        private readonly ILogger<SucursalBackController> _logger;

        public SucursalBackController(
            DASucursal daSucursal,
            ILogger<SucursalBackController> logger)
        {
            _daSucursal = daSucursal;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(typeof(List<SucursalListaDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Listar(
            [FromQuery] string? tipoSucursal = null,
            [FromQuery] bool soloActivas = false,
            [FromQuery] bool incluirDeshabilitadas = false,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var sucursales = await _daSucursal.ListarAsync(
                    tipoSucursal,
                    soloActivas,
                    incluirDeshabilitadas,
                    cancellationToken);

                return Ok(sucursales);
            }
            catch (SucursalException ex)
            {
                return MapearError(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al listar sucursales.");
                return ErrorInterno("No fue posible consultar las sucursales.");
            }
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(typeof(SucursalDetalleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerPorId(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return BadRequest(new { mensaje = "El identificador de la sucursal no es válido." });
            }

            try
            {
                var sucursal = await _daSucursal.ObtenerPorIdAsync(id, cancellationToken);
                if (sucursal is null)
                {
                    return NotFound(new { mensaje = $"No existe la sucursal {id}." });
                }

                return Ok(sucursal);
            }
            catch (SucursalException ex)
            {
                return MapearError(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al consultar la sucursal {SucursalId}.", id);
                return ErrorInterno("No fue posible consultar la sucursal.");
            }
        }

        [HttpGet("{id:int}/almacenes")]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(typeof(List<SucursalAlmacenDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ListarAlmacenes(
            int id,
            [FromQuery] bool soloActivos = false,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return BadRequest(new { mensaje = "El identificador de la sucursal no es válido." });
            }

            try
            {
                var almacenes = await _daSucursal.ListarAlmacenesAsync(id, soloActivos, cancellationToken);
                return Ok(almacenes);
            }
            catch (SucursalException ex)
            {
                return MapearError(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al listar los almacenes de la sucursal {SucursalId}.", id);
                return ErrorInterno("No fue posible consultar los almacenes de la sucursal.");
            }
        }

        [HttpPost]
        [Authorize(Roles = RolesEscritura)]
        [ProducesResponseType(typeof(SucursalDetalleDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Crear(
            [FromBody] CrearSucursalDto dto,
            CancellationToken cancellationToken = default)
        {
            if (!TryObtenerUsuarioId(out var usuarioId))
            {
                return Forbid();
            }

            try
            {
                var creada = await _daSucursal.CrearAsync(dto, usuarioId, cancellationToken);
                return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.Id }, creada);
            }
            catch (SucursalException ex)
            {
                return MapearError(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear sucursal por Usuario {UsuarioId}.", usuarioId);
                return ErrorInterno("No fue posible registrar la sucursal.");
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = RolesEscritura)]
        [ProducesResponseType(typeof(SucursalDetalleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarSucursalDto dto,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return BadRequest(new { mensaje = "El identificador de la sucursal no es válido." });
            }

            if (!TryObtenerUsuarioId(out var usuarioId))
            {
                return Forbid();
            }

            try
            {
                var actualizada = await _daSucursal.ActualizarAsync(id, dto, usuarioId, cancellationToken);
                return Ok(actualizada);
            }
            catch (SucursalException ex)
            {
                return MapearError(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al actualizar sucursal {SucursalId} por Usuario {UsuarioId}.", id, usuarioId);
                return ErrorInterno("No fue posible actualizar la sucursal.");
            }
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = RolesEscritura)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Deshabilitar(
            int id,
            [FromQuery] string? rowVersion = null,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                return BadRequest(new { mensaje = "El identificador de la sucursal no es válido." });
            }

            if (!TryObtenerUsuarioId(out var usuarioId))
            {
                return Forbid();
            }

            try
            {
                await _daSucursal.DeshabilitarAsync(id, rowVersion, usuarioId, cancellationToken);
                return Ok(new { mensaje = "Sucursal deshabilitada correctamente." });
            }
            catch (SucursalException ex)
            {
                return MapearError(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al deshabilitar sucursal {SucursalId} por Usuario {UsuarioId}.", id, usuarioId);
                return ErrorInterno("No fue posible deshabilitar la sucursal.");
            }
        }

        private bool TryObtenerUsuarioId(out int usuarioId)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out usuarioId) && usuarioId > 0;
        }

        private IActionResult MapearError(SucursalException ex)
        {
            var cuerpo = new { mensaje = ex.Message };
            return ex.Tipo switch
            {
                TipoErrorSucursal.NoEncontrado => NotFound(cuerpo),
                TipoErrorSucursal.Conflicto => Conflict(cuerpo),
                TipoErrorSucursal.NoProcesable => UnprocessableEntity(cuerpo),
                _ => BadRequest(cuerpo)
            };
        }

        private ObjectResult ErrorInterno(string mensaje)
            => StatusCode(StatusCodes.Status500InternalServerError, new { mensaje });
    }
}
