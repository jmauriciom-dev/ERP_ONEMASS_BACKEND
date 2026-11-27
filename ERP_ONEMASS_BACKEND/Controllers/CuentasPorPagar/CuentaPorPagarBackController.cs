using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar
{
    [ApiController]
    [Route("api/cuentas-por-pagar")]
    public class CuentaPorPagarBackController : ControllerBase
    {
        private const string RolesLectura =
            "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL," +
            RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

        private readonly DACuentaPorPagar _daCuentaPorPagar;

        public CuentaPorPagarBackController(
            DACuentaPorPagar daCuentaPorPagar)
        {
            _daCuentaPorPagar = daCuentaPorPagar;
        }

        [HttpGet]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(
            typeof(List<CuentaPorPagarListaDto>),
            StatusCodes.Status200OK
        )]
        public async Task<IActionResult> Listar(
            CancellationToken cancellationToken)
        {
            var cuentas = await _daCuentaPorPagar.ListarAsync(
                cancellationToken
            );

            return Ok(cuentas);
        }

        [HttpGet("{id:long}")]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(
            typeof(CuentaPorPagarDetalleDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(
            long id,
            CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador no es válido."
                });
            }

            var cuenta = await _daCuentaPorPagar.ObtenerPorIdAsync(
                id,
                cancellationToken
            );

            if (cuenta is null)
            {
                return NotFound(new
                {
                    mensaje = "Cuenta por pagar no encontrada."
                });
            }

            return Ok(cuenta);
        }
    }
}
