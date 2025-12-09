using Microsoft.EntityFrameworkCore;
using PuntoVenta.API.Data;
using PuntoVenta.API.Models;

namespace PuntoVenta.API.Services
{
    public class AdministracionService
    {
        private readonly PuntoVentaContext _context;

        public AdministracionService(PuntoVentaContext context)
        {
            _context = context;
        }

        // ========================== PRODUCTOS ==========================
        public async Task<List<Producto>> GetProductos() => await _context.Productos.ToListAsync();

        public async Task<Producto?> GetProducto(int id) => await _context.Productos.FindAsync(id);

        public async Task<Producto> CrearProducto(Producto producto)
        {
            var codigoNorm = (producto.Codigo ?? string.Empty).Trim().ToLower();
            // Validar código único (case-insensitive, trimmed)
            if (await _context.Productos.AnyAsync(p => ((p.Codigo ?? string.Empty).ToLower()) == codigoNorm))
                throw new Exception("El código ya está registrado.");

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();
            return producto;
        }

        public async Task<Producto?> EditarProducto(int id, Producto producto)
        {
            var existente = await _context.Productos.FindAsync(id);
            if (existente == null) return null;

            var codigoNorm = (producto.Codigo ?? string.Empty).Trim().ToLower();
            // Validar código único (excluyendo el producto actual)
            if (await _context.Productos.AnyAsync(p => ((p.Codigo ?? string.Empty).ToLower()) == codigoNorm && p.IdProducto != id))
                throw new Exception("El código ya está registrado por otro producto.");

            existente.Codigo = producto.Codigo;
            existente.Nombre = producto.Nombre;
            existente.PrecioUnitario = producto.PrecioUnitario;
            existente.Stock = producto.Stock;

            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<bool> EliminarProducto(int id)
        {
            var item = await _context.Productos.FindAsync(id);
            if (item == null) return false;

            // Validación: No borrar si tiene ventas (Integridad Referencial)
            // IMPORTANTE: Usamos DetalleVentums (plural) si así lo generó tu BD
            if (await _context.DetalleVenta.AnyAsync(d => d.IdProducto == id))
                throw new Exception("No se puede eliminar: El producto tiene ventas asociadas.");

            _context.Productos.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================== CLIENTES ==========================
        public async Task<List<Cliente>> GetClientes() => await _context.Clientes.ToListAsync();

        public async Task<Cliente?> GetCliente(int id) => await _context.Clientes.FindAsync(id);

        public async Task<Cliente> CrearCliente(Cliente cliente)
        {
            var cedulaNorm = (cliente.Cedula ?? string.Empty).Trim();
            var correoNorm = (cliente.Correo ?? string.Empty).Trim().ToLower();

            // Validar cédula única
            if (!string.IsNullOrEmpty(cedulaNorm) && await _context.Clientes.AnyAsync(c => ((c.Cedula ?? string.Empty).Trim()) == cedulaNorm))
                throw new Exception("La cédula ya está registrada.");

            // Validar correo único
            if (!string.IsNullOrEmpty(correoNorm) && await _context.Clientes.AnyAsync(c => ((c.Correo ?? string.Empty).ToLower()) == correoNorm))
                throw new Exception("El correo ya está registrado.");

            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();
            return cliente;
        }

        public async Task<Cliente?> EditarCliente(int id, Cliente cliente)
        {
            var existente = await _context.Clientes.FindAsync(id);
            if (existente == null) return null;

            var cedulaNorm = (cliente.Cedula ?? string.Empty).Trim();
            var correoNorm = (cliente.Correo ?? string.Empty).Trim().ToLower();

            // Validar cédula única (excluyendo el cliente actual)
            if (!string.IsNullOrEmpty(cedulaNorm) && await _context.Clientes.AnyAsync(c => ((c.Cedula ?? string.Empty).Trim()) == cedulaNorm && c.IdCliente != id))
                throw new Exception("La cédula ya está registrada por otro cliente.");

            // Validar correo único (excluyendo el cliente actual)
            if (!string.IsNullOrEmpty(correoNorm) && await _context.Clientes.AnyAsync(c => ((c.Correo ?? string.Empty).ToLower()) == correoNorm && c.IdCliente != id))
                throw new Exception("El correo ya está registrado por otro cliente.");

            existente.Cedula = cliente.Cedula;
            existente.Nombre = cliente.Nombre;
            existente.Apellido = cliente.Apellido;
            existente.Correo = cliente.Correo;
            existente.Telefono = cliente.Telefono;

            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<bool> EliminarCliente(int id)
        {
            var item = await _context.Clientes.FindAsync(id);
            if (item == null) return false;

            // Validación Ventas
            if (await _context.Venta.AnyAsync(v => v.IdCliente == id))
                throw new Exception("No se puede eliminar: El cliente tiene facturas registradas.");

            _context.Clientes.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================== USUARIOS ==========================
        public async Task<List<Usuario>> GetUsuarios() =>
            await _context.Usuarios.Include(u => u.IdRolNavigation).ToListAsync();

        public async Task<Usuario> CrearUsuario(Usuario usuario)
        {
            // Validar correo único
            if (await _context.Usuarios.AnyAsync(u => u.Correo == usuario.Correo))
                throw new Exception("El correo ya está registrado.");

            // Valores por defecto
            usuario.IntentosFallidos = 0;
            usuario.Bloqueado = false;

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
            return usuario;
        }

        public async Task<Usuario?> EditarUsuario(int id, Usuario usuario)
        {
            var existente = await _context.Usuarios.FindAsync(id);
            if (existente == null) return null;

            // Validar correo único (excluyendo al usuario actual)
            if (await _context.Usuarios.AnyAsync(u => u.Correo == usuario.Correo && u.IdUsuario != id))
                throw new Exception("El correo ya está registrado por otro usuario.");

            existente.NombreCompleto = usuario.NombreCompleto;
            existente.Correo = usuario.Correo;
            existente.IdRol = usuario.IdRol;
            existente.Activo = usuario.Activo;

            // IMPORTANTE: Solo actualizamos clave si viene una nueva (no vacía)
            if (!string.IsNullOrEmpty(usuario.Clave))
            {
                existente.Clave = usuario.Clave;
            }

            // Si lo reactivan, quitamos el bloqueo
            if (usuario.Activo == true && usuario.Bloqueado == true)
            {
                existente.Bloqueado = false;
                existente.IntentosFallidos = 0;
            }

            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<bool> EliminarUsuario(int id)
        {
            var item = await _context.Usuarios.FindAsync(id);
            if (item == null) return false;

            // Validación: Si el usuario ya hizo ventas, NO se puede borrar físicamente
            if (await _context.Venta.AnyAsync(v => v.IdUsuario == id))
            {
                throw new Exception("No se puede eliminar: El usuario tiene ventas registradas. Desactívalo en su lugar.");
            }

            _context.Usuarios.Remove(item); // Borrado físico real
            await _context.SaveChangesAsync();
            return true;
        }

        // Añadido: Desbloquear usuario manualmente
        public async Task<bool> DesbloquearUsuario(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario == null) return false;

            usuario.Bloqueado = false;
            usuario.IntentosFallidos = 0;
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================== ROLES ==========================
        public async Task<List<Rol>> GetRoles() => await _context.Rols.ToListAsync();

        public async Task<Rol?> GetRol(int id) => await _context.Rols.FindAsync(id);

        public async Task<Rol> CrearRol(Rol rol)
        {
            _context.Rols.Add(rol);
            await _context.SaveChangesAsync();
            return rol;
        }

        public async Task<Rol?> EditarRol(int id, Rol rol)
        {
            var existente = await _context.Rols.FindAsync(id);
            if (existente == null) return null;

            existente.NombreRol = rol.NombreRol;
            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<bool> EliminarRol(int id)
        {
            var item = await _context.Rols.FindAsync(id);
            if (item == null) return false;

            if (await _context.Usuarios.AnyAsync(u => u.IdRol == id))
                throw new Exception("No se puede eliminar: Hay usuarios con este rol.");

            _context.Rols.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========================== LOG DE ERRORES ==========================
        public async Task<List<LogErrore>> GetLogs()
        {
            return await _context.LogErrores
                .OrderByDescending(l => l.Fecha)
                .ToListAsync();
        }

        public async Task<LogErrore> RegistrarLog(LogErrore log)
        {
            log.Fecha = DateTime.Now;
            _context.LogErrores.Add(log);
            await _context.SaveChangesAsync();
            return log;
        }

        public async Task<bool> EliminarLog(int id)
        {
            var item = await _context.LogErrores.FindAsync(id);
            if (item == null) return false;

            _context.LogErrores.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}