using Microsoft.AspNetCore.Mvc;
using PuntoVenta.API.Models;
using PuntoVenta.API.Services;

namespace PuntoVenta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuariosController : ControllerBase
    {
        private readonly AdministracionService _service;

        public UsuariosController(AdministracionService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetUsuarios());

        // CAMBIO: Try-Catch para capturar validaciones (correo duplicado, etc.)
        [HttpPost]
        public async Task<IActionResult> Create(Usuario usuario)
        {
            try
            {
                var nuevo = await _service.CrearUsuario(usuario);
                return Ok(nuevo);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Usuario usuario)
        {
            try
            {
                var actualizado = await _service.EditarUsuario(id, usuario);
                if (actualizado == null) return NotFound(new { message = "Usuario no encontrado" });
                return Ok(actualizado);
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
                // Si devuelve false es que no existe, si lanza excepción es validación de negocio
                return await _service.EliminarUsuario(id) ? Ok(new { message = "Eliminado" }) : NotFound();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Nuevo endpoint para que el administrador desbloquee
        [HttpPut("Desbloquear/{id}")]
        public async Task<IActionResult> Desbloquear(int id)
        {
            try
            {
                var ok = await _service.DesbloquearUsuario(id);
                if (!ok) return NotFound(new { message = "Usuario no encontrado" });
                return Ok(new { message = "Usuario desbloqueado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}