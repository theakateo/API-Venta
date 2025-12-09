using Microsoft.AspNetCore.Mvc;
using PuntoVenta.API.Models;
using PuntoVenta.API.Services;

namespace PuntoVenta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClientesController : ControllerBase
    {
        private readonly AdministracionService _service;

        public ClientesController(AdministracionService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetClientes());

        [HttpPost]
        public async Task<IActionResult> Create(Cliente cliente)
        {
            try
            {
                var creado = await _service.CrearCliente(cliente);
                return Ok(creado);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Cliente cliente)
        {
            try
            {
                var actualizado = await _service.EditarCliente(id, cliente);
                return actualizado == null ? NotFound() : Ok(actualizado);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                return await _service.EliminarCliente(id) ? Ok() : NotFound();
            }
            catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}