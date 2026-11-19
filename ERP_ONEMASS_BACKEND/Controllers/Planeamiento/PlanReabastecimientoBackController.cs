using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.04.02 - Emisión y programación de órdenes de compra / transferencia
    [ApiController]
    [Authorize(Roles = RolesElaboracion)]
    [Route("api/planeamiento/reabastecimiento")]
    public class PlanReabastecimientoBackController : ControllerBase
    {
        private const string RolesElaboracion = "ANALISTA_PLANEAMIENTO," + RolesErp.AccesoGeneralPruebas;

        // Igual que en políticas de stock: aún no existe el rol "Jefatura / Comité de Compras".
        // El DA impide que decida quien elaboró el plan. Cuando exista el rol, cámbielo aquí.
        private const string RolesDecision = "ANALISTA_PLANEAMIENTO," + RolesErp.AccesoGeneralPruebas;

        private readonly DAPlanReabastecimiento _daPlan;

        private int? UsuarioActualId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        public PlanReabastecimientoBackController(DAPlanReabastecimiento daPlan)
        {
            _daPlan = daPlan;
        }

        // GET api/planeamiento/reabastecimiento/ciclo/3
        [HttpGet("ciclo/{cicloId:int}")]
        public async Task<IActionResult> ListarPorCiclo(int cicloId)
        {
            var planes = await _daPlan.ListarPorCicloAsync(cicloId);

            if (planes is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(planes);
        }

        // GET api/planeamiento/reabastecimiento/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var plan = await _daPlan.ObtenerAsync(id);

            if (plan is null)
            {
                return NotFound(new { mensaje = "Plan de reabastecimiento no encontrado." });
            }

            return Ok(plan);
        }

        // GET api/planeamiento/reabastecimiento/5/ordenes
        [HttpGet("{id:int}/ordenes")]
        public async Task<IActionResult> ListarOrdenes(int id)
        {
            var ordenes = await _daPlan.ListarOrdenesAsync(id);

            if (ordenes is null)
            {
                return NotFound(new { mensaje = "Plan de reabastecimiento no encontrado." });
            }

            return Ok(ordenes);
        }

        // GET api/planeamiento/reabastecimiento/ordenes/8/detalles
        [HttpGet("ordenes/{ordenId:int}/detalles")]
        public async Task<IActionResult> ListarDetalles(int ordenId)
        {
            var detalles = await _daPlan.ListarDetallesAsync(ordenId);

            if (detalles is null)
            {
                return NotFound(new { mensaje = "Orden de reposición no encontrada." });
            }

            return Ok(detalles);
        }

        // POST api/planeamiento/reabastecimiento/generar
        [HttpPost("generar")]
        public async Task<IActionResult> Generar([FromBody] GenerarPlanReabastecimientoDto dto)
        {
            try
            {
                var resultado = await _daPlan.GenerarAsync(dto, UsuarioActualId);
                return CreatedAtAction(nameof(Obtener), new { id = resultado.Plan.Id }, resultado);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // POST api/planeamiento/reabastecimiento/5/enviar-autorizacion
        [HttpPost("{id:int}/enviar-autorizacion")]
        public Task<IActionResult> EnviarAAutorizacion(int id)
        {
            return EjecutarPlanAsync(id, () => _daPlan.EnviarAAutorizacionAsync(id, UsuarioActualId));
        }

        // POST api/planeamiento/reabastecimiento/5/autorizar
        [HttpPost("{id:int}/autorizar")]
        [Authorize(Roles = RolesDecision)]
        public Task<IActionResult> Autorizar(int id, [FromBody] DecisionPlanReabastecimientoDto dto)
        {
            return EjecutarPlanAsync(id, () => _daPlan.AutorizarAsync(id, UsuarioActualId, dto.Comentario));
        }

        // POST api/planeamiento/reabastecimiento/5/devolver
        [HttpPost("{id:int}/devolver")]
        [Authorize(Roles = RolesDecision)]
        public Task<IActionResult> Devolver(int id, [FromBody] DecisionPlanReabastecimientoDto dto)
        {
            return EjecutarPlanAsync(id, () => _daPlan.DevolverAsync(id, UsuarioActualId, dto.Comentario));
        }

        // POST api/planeamiento/reabastecimiento/5/enviar-po01
        [HttpPost("{id:int}/enviar-po01")]
        public Task<IActionResult> EnviarAPO01(int id)
        {
            return EjecutarPlanAsync(id, () => _daPlan.EnviarAPO01Async(id, UsuarioActualId));
        }

        // PUT api/planeamiento/reabastecimiento/ordenes/8/programacion
        [HttpPut("ordenes/{ordenId:int}/programacion")]
        public Task<IActionResult> Programar(int ordenId, [FromBody] ProgramarOrdenReposicionDto dto)
        {
            return EjecutarOrdenAsync(() => _daPlan.ProgramarOrdenAsync(ordenId, dto, UsuarioActualId));
        }

        // POST api/planeamiento/reabastecimiento/ordenes/8/anular
        [HttpPost("ordenes/{ordenId:int}/anular")]
        public Task<IActionResult> AnularOrden(int ordenId)
        {
            return EjecutarOrdenAsync(() => _daPlan.AnularOrdenAsync(ordenId, UsuarioActualId));
        }

        // PUT api/planeamiento/reabastecimiento/detalles/20/cantidad-aprobada
        [HttpPut("detalles/{detalleId:long}/cantidad-aprobada")]
        [Authorize(Roles = RolesDecision)]
        public Task<IActionResult> CantidadAprobada(long detalleId, [FromBody] CantidadAprobadaDto dto)
        {
            return EjecutarOrdenAsync(
                () => _daPlan.AprobarCantidadAsync(detalleId, dto.CantidadAprobada, UsuarioActualId));
        }

        // Ejecuta una acción sobre el plan y devuelve el plan actualizado
        private async Task<IActionResult> EjecutarPlanAsync(int id, Func<Task<bool>> accion)
        {
            try
            {
                if (!await accion())
                {
                    return NotFound(new { mensaje = "Plan de reabastecimiento no encontrado." });
                }

                return Ok(await _daPlan.ObtenerAsync(id));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // Acciones sobre una orden o una línea: el frontend vuelve a consultar el plan
        private async Task<IActionResult> EjecutarOrdenAsync(Func<Task<bool>> accion)
        {
            try
            {
                if (!await accion())
                {
                    return NotFound(new { mensaje = "Orden de reposición o línea no encontrada." });
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}