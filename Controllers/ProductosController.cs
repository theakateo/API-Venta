using Microsoft.AspNetCore.Mvc;
using PuntoVenta.API.Models;
using PuntoVenta.API.Services;

namespace PuntoVenta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductosController : ControllerBase
    {
        private readonly AdministracionService _service;

        public ProductosController(AdministracionService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetProductos());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _service.GetProducto(id);
            return item == null ? NotFound() : Ok(item);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Producto producto)
        {
            try
            {
                var nuevo = await _service.CrearProducto(producto);
                return Ok(nuevo);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Producto producto)
        {
            try
            {
                var actualizado = await _service.EditarProducto(id, producto);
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
                var resultado = await _service.EliminarProducto(id);
                return resultado ? Ok(new { message = "Eliminado" }) : NotFound();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}