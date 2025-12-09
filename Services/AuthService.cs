using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PuntoVenta.API.Data;
using PuntoVenta.API.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PuntoVenta.API.Services
{
    // Clase auxiliar para devolver Token y Rol juntos
    public class LoginResult
    {
        public string Token { get; set; }
        public string Rol { get; set; }
    }

    public class AuthService
    {
        private readonly PuntoVentaContext _context;
        private readonly IConfiguration _config;

        public AuthService(PuntoVentaContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        // ======================== LOGIN ========================
        public async Task<LoginResult> Login(string correo, string clave)
        {
            // Buscamos usuario incluyendo su Rol
            var usuario = await _context.Usuarios
                                .Include(u => u.IdRolNavigation)
                                .FirstOrDefaultAsync(u => u.Correo == correo);

            // 1. Validar si existe
            if (usuario == null) throw new Exception("Usuario no encontrado.");

            // 1b. Validar si está activo
            if (usuario.Activo == false) throw new Exception("Tu cuenta está inactiva. Contacta al administrador.");

            // 2. Validar si está bloqueado (Requisito 25)
            if (usuario.Bloqueado == true) throw new Exception("Tu cuenta está bloqueada. Contacta al administrador.");

            // 3. Validar Clave (Comparación directa para este proyecto académico)
            if (usuario.Clave != clave)
            {
                // Manejo de intentos fallidos
                usuario.IntentosFallidos = (usuario.IntentosFallidos ?? 0) + 1;

                if (usuario.IntentosFallidos >= 3)
                {
                    usuario.Bloqueado = true;
                    await _context.SaveChangesAsync();
                    throw new Exception("Has excedido los 3 intentos. Tu cuenta ha sido bloqueada.");
                }

                await _context.SaveChangesAsync();
                throw new Exception($"Clave incorrecta. Intento {usuario.IntentosFallidos}/3.");
            }

            // 4. Si entra, reseteamos intentos (éxito)
            usuario.IntentosFallidos = 0;
            await _context.SaveChangesAsync();

            // 5. Generar Token y devolver resultado
            var tokenGenerado = GenerarToken(usuario);

            return new LoginResult
            {
                Token = tokenGenerado,
                Rol = usuario.IdRolNavigation.NombreRol // Devolvemos el rol para que el Frontend sepa qué menú mostrar
            };
        }

        private string GenerarToken(Usuario usuario)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                new Claim(ClaimTypes.Name, usuario.NombreCompleto),
                new Claim(ClaimTypes.Email, usuario.Correo),
                new Claim(ClaimTypes.Role, usuario.IdRolNavigation.NombreRol)
            };

            var token = new JwtSecurityToken(_config["Jwt:Issuer"],
              _config["Jwt:Audience"],
              claims,
              expires: DateTime.Now.AddMinutes(60),
              signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // ======================== REGISTRO ========================
        public async Task<bool> RegistrarUsuario(Usuario usuario)
        {
            // 1. Validar que el correo no exista
            if (await _context.Usuarios.AnyAsync(u => u.Correo == usuario.Correo))
            {
                throw new Exception("El correo ingresado ya está registrado.");
            }

            // 2. Asignar Rol por defecto (Vendedor)
            var rolDefecto = await _context.Rols.FirstOrDefaultAsync(r => r.NombreRol == "Vendedor");

            if (rolDefecto == null)
            {
                // Si no existe el rol 'Vendedor', intentamos asignar el ID 2
                // (Asegúrate de tener roles creados en tu BD)
                usuario.IdRol = 2;
            }
            else
            {
                usuario.IdRol = rolDefecto.IdRol;
            }

            // 3. Inicializar campos de seguridad
            usuario.Activo = true;
            usuario.Bloqueado = false;
            usuario.IntentosFallidos = 0;

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}