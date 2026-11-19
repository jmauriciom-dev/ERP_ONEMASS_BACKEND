using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar
{
    [ApiController]
    [Route("api/cuentas-por-pagar")]
    public class CuentaPorPagarBackController : ControllerBase
    {
        private readonly DACuentaPorPagar _daCuentaPorPagar;

        public CuentaPorPagarBackController(
            DACuentaPorPagar daCuentaPorPagar)
        {
            _daCuentaPorPagar = daCuentaPorPagar;
        }

        [HttpGet]
        [Authorize(Roles = "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,AUDITOR,GERENCIA,ACCESO_GENERAL_PRUEBAS")]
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
        [Authorize(Roles = "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,AUDITOR,GERENCIA,ACCESO_GENERAL_PRUEBAS")]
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
