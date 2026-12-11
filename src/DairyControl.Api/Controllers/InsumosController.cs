using DairyControl.Api.Authorization;
using DairyControl.Application.DTOs;
using DairyControl.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DairyControl.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InsumosController : ControllerBase
    {
        private readonly InsumoAppService _service;

        public InsumosController(InsumoAppService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = Politicas.Lectura)]
        public async Task<ActionResult<IEnumerable<InsumoDto>>> GetAllAsync()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpGet("{id}", Name = "GetInsumoById")]
        [Authorize(Policy = Politicas.Lectura)]
        public async Task<ActionResult<InsumoDto>> GetByIdAsync(Guid id)
        {
            var insumo = await _service.GetByIdAsync(id);
            return insumo is null ? NotFound() : Ok(insumo);
        }

        [HttpPost]
        [Authorize(Policy = Politicas.Administracion)]
        public async Task<ActionResult<InsumoDto>> CrearAsync([FromBody] CrearInsumoDto dto)
        {
            var insumo = await _service.CrearAsync(dto);
            return CreatedAtRoute("GetInsumoById", new { id = insumo.Id }, insumo);
        }

        // Correct the name, with a reason (the old name stays in the history)
        [HttpPut("{id}")]
        [Authorize(Policy = Politicas.Administracion)]
        public async Task<ActionResult<InsumoDto>> RenombrarAsync(Guid id, [FromBody] RenombrarInsumoDto dto)
        {
            var insumo = await _service.RenombrarAsync(id, dto);
            return insumo is null ? NotFound() : Ok(insumo);
        }

        // An insumo is never deleted: it is deactivated (not offered for new purchases, stock and history kept) and can be reactivated
        [HttpPost("{id}/desactivar")]
        [Authorize(Policy = Politicas.Administracion)]
        public async Task<IActionResult> DesactivarAsync(Guid id, [FromBody] MotivoCambioDto dto)
        {
            return await _service.DesactivarAsync(id, dto) ? NoContent() : NotFound();
        }

        [HttpPost("{id}/reactivar")]
        [Authorize(Policy = Politicas.Administracion)]
        public async Task<IActionResult> ReactivarAsync(Guid id, [FromBody] MotivoCambioDto dto)
        {
            return await _service.ReactivarAsync(id, dto) ? NoContent() : NotFound();
        }

        [HttpGet("{id}/historial")]
        [Authorize(Policy = Politicas.Lectura)]
        public async Task<ActionResult<IEnumerable<CorreccionDto>>> GetHistorialAsync(Guid id)
        {
            var historial = await _service.GetHistorialAsync(id);
            return historial is null ? NotFound() : Ok(historial);
        }
    }
}
