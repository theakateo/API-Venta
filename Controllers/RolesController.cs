using Microsoft.AspNetCore.Mvc;
using PuntoVenta.API.Models;
using PuntoVenta.API.Services;

namespace PuntoVenta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RolesController : ControllerBase
    {
        private readonly AdministracionService _service;

        public RolesController(AdministracionService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetRoles());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _service.GetRol(id);
            return item == null ? NotFound() : Ok(item);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Rol rol) => Ok(await _service.CrearRol(rol));

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Rol rol) => Ok(await _service.EditarRol(id, rol));

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                return await _service.EliminarRol(id) ? Ok() : NotFound();
            }
            catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}