using Microsoft.AspNetCore.Mvc;
using PuntoVenta.API.Models;
using PuntoVenta.API.Services;

namespace PuntoVenta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        // Inyectamos SOLO el servicio (La DB se queda en la capa de servicio)
        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                // El servicio ya valida todo y nos devuelve Token + Rol
                var resultado = await _authService.Login(request.Correo, request.Clave);

                // Devolvemos el objeto limpio al Frontend
                return Ok(new
                {
                    token = resultado.Token,
                    rol = resultado.Rol
                });
            }
            catch (Exception ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        [HttpPost("Registrar")]
        public async Task<IActionResult> Registrar([FromBody] RegistroRequest request)
        {
            try
            {
                var nuevoUsuario = new Usuario
                {
                    NombreCompleto = request.Nombre,
                    Correo = request.Correo,
                    Clave = request.Clave
                };

                await _authService.RegistrarUsuario(nuevoUsuario);
                return Ok(new { success = true, message = "Usuario registrado correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }
    }

    // DTO para recibir datos del Login
    public class LoginRequest
    {
        public string Correo { get; set; }
        public string Clave { get; set; }
    }

    // DTO para recibir datos del Registro
    public class RegistroRequest
    {
        public string Nombre { get; set; }
        public string Correo { get; set; }
        public string Clave { get; set; }
    }
}