using Microsoft.EntityFrameworkCore;
using PuntoVenta.API.Data;
using PuntoVenta.API.Models;

namespace PuntoVenta.API.Services
{
    public class VentaService
    {
        private readonly PuntoVentaContext _context;

        public VentaService(PuntoVentaContext context)
        {
            _context = context;
        }

        // ========================== MÉTODOS DE BÚSQUEDA (MODALES) ==========================

        public async Task<List<Cliente>> BuscarClientes(string busqueda)
        {
            // Si la búsqueda es vacía o nula, devolver todos los clientes (para que el cliente pueda paginar)
            if (string.IsNullOrEmpty(busqueda))
            {
                return await _context.Clientes.OrderBy(c => c.Nombre).ToListAsync();
            }

            // Si hay texto -> filtra por nombre o cédula
            return await _context.Clientes
                .Where(c => c.Nombre.Contains(busqueda) || c.Cedula.Contains(busqueda))
                .OrderBy(c => c.Nombre)
                .ToListAsync();
        }

        public async Task<List<Producto>> BuscarProductos(string busqueda)
        {
            var query = _context.Productos.AsQueryable().Where(p => p.Stock > 0);

            // Si hay texto -> filtra por nombre o código
            if (!string.IsNullOrEmpty(busqueda))
            {
                query = query.Where(p => p.Nombre.Contains(busqueda) || p.Codigo.Contains(busqueda));
            }

            // Devolver todos los productos con stock > 0 (el cliente hará la paginación)
            return await query.OrderBy(p => p.Nombre).ToListAsync();
        }

        // ========================== LÓGICA DE FACTURACIÓN ==========================

        // 1. Generar número de factura consecutivo
        public async Task<string> ObtenerProximoNumeroFactura()
        {
            int proximoId = 1;
            if (await _context.Venta.AnyAsync())
            {
                proximoId = await _context.Venta.MaxAsync(v => v.IdVenta) + 1;
            }
            return proximoId.ToString("D5");
        }

        // 2. Guardar Venta (Transacción ACID con Validaciones Estrictas)
        public async Task<int> GuardarVentaTransaccion(Ventum venta, List<DetalleVentum> detalles)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // VALIDACIÓN A: El Cliente debe existir
                var clienteExiste = await _context.Clientes.FindAsync(venta.IdCliente);
                if (clienteExiste == null)
                {
                    throw new Exception($"El cliente seleccionado (ID: {venta.IdCliente}) fue eliminado o no existe.");
                }

                // VALIDACIÓN B: No se puede guardar sin productos
                if (detalles == null || !detalles.Any())
                {
                    throw new Exception("No se puede guardar una factura sin productos.");
                }

                // A) Guardar Encabezado
                venta.FechaVenta = DateTime.Now;
                venta.NumeroFactura = await ObtenerProximoNumeroFactura();

                _context.Venta.Add(venta);
                await _context.SaveChangesAsync();

                // B) Procesar Detalles
                foreach (var d in detalles)
                {
                    var productoEnBd = await _context.Productos.FindAsync(d.IdProducto);

                    // VALIDACIÓN C: El producto debe existir
                    if (productoEnBd == null)
                    {
                        throw new Exception($"El producto con código '{d.IdProducto}' fue eliminado del sistema antes de facturar.");
                    }

                    // VALIDACIÓN D: Stock suficiente
                    if (productoEnBd.Stock < d.Cantidad)
                    {
                        throw new Exception($"Stock insuficiente para '{productoEnBd.Nombre}'. Solo quedan {productoEnBd.Stock} unidades.");
                    }

                    // VALIDACIÓN E: Precios válidos
                    if (d.PrecioUnitario < 0 || d.TotalLinea < 0)
                    {
                        throw new Exception($"Error en precios: El producto '{productoEnBd.Nombre}' tiene valores negativos.");
                    }

                    // Asignación de datos
                    d.IdVenta = venta.IdVenta;
                    d.PrecioUnitario = productoEnBd.PrecioUnitario; // Usamos precio de BD por seguridad

                    _context.DetalleVenta.Add(d);

                    // Restar Stock (Inventario)
                    productoEnBd.Stock -= d.Cantidad;
                    _context.Productos.Update(productoEnBd);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync(); // Confirmar transacción
                return venta.IdVenta;
            }
            catch
            {
                await transaction.RollbackAsync(); // Deshacer todo si algo falla
                throw;
            }
        }

        // 3. Ver Factura por ID (Para la vista de impresión)
        public async Task<Ventum?> ObtenerVentaPorId(int id)
        {
            return await _context.Venta
                .Include(v => v.IdClienteNavigation)
                .Include(v => v.IdUsuarioNavigation)
                .Include(v => v.DetalleVenta)
                .ThenInclude(d => d.IdProductoNavigation)
                .FirstOrDefaultAsync(v => v.IdVenta == id);
        }

        // 4. Buscar Facturas (Historial con Filtro por nombre o número)
        public async Task<List<Ventum>> BuscarFacturas(string termino)
        {
            var query = _context.Venta
                .Include(v => v.IdClienteNavigation)
                .OrderByDescending(v => v.FechaVenta)
                .AsQueryable();

            if (!string.IsNullOrEmpty(termino))
            {
                query = query.Where(v => v.NumeroFactura.Contains(termino) ||
                                         v.IdClienteNavigation.Nombre.Contains(termino));
            }
            return await query.Take(20).ToListAsync();
        }

        // 5. Historial Completo (Para tabla general)
        public async Task<List<Ventum>> GetHistorialCompleto()
        {
            return await _context.Venta
                .Include(v => v.IdClienteNavigation)
                .OrderByDescending(v => v.FechaVenta)
                .ToListAsync();
        }

        // 6. Anular Venta (Devuelve Stock al inventario)
        public async Task<bool> AnularVenta(int idVenta)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var venta = await _context.Venta
                    .Include(v => v.DetalleVenta)
                    .FirstOrDefaultAsync(v => v.IdVenta == idVenta);

                if (venta == null) return false;

                // Devolver Stock producto por producto
                foreach (var detalle in venta.DetalleVenta)
                {
                    var producto = await _context.Productos.FindAsync(detalle.IdProducto);
                    if (producto != null)
                    {
                        producto.Stock += detalle.Cantidad;
                        _context.Productos.Update(producto);
                    }
                }

                // Eliminar la venta físicamente
                _context.DetalleVenta.RemoveRange(venta.DetalleVenta);
                _context.Venta.Remove(venta);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // 7. Historial Resumido (Para tabla con menos información)
        public async Task<List<VentaResumenEntity>> GetHistorialResumen(int maxRegistros = 200)
        {
            return await _context.Venta
                .AsNoTracking()
                .Include(v => v.IdClienteNavigation)
                .OrderByDescending(v => v.FechaVenta)
                .Take(maxRegistros) // <- EVITA DEVOLVER LOS 100.000+
                .Select(v => new VentaResumenEntity
                {
                    IdVenta = v.IdVenta,
                    NumeroFactura = v.NumeroFactura,
                    FechaVenta = v.FechaVenta,
                    Total = v.Total,
                    IdClienteNavigation = new ClienteResumenDto
                    {
                        Nombre = v.IdClienteNavigation != null ? v.IdClienteNavigation.Nombre : string.Empty,
                        Apellido = v.IdClienteNavigation != null ? v.IdClienteNavigation.Apellido : string.Empty
                    }
                })
                .ToListAsync();
        }

    }
}