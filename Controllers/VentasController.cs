using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PuntoVenta.API.Models;
using PuntoVenta.API.Models.DTOs;
using PuntoVenta.API.Services;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PuntoVenta.API.Controllers
{
    [ApiController]
    [Route("Ventas")]
    public class VentasController : ControllerBase
    {
        private readonly VentaService _ventaService;
        private readonly ILogger<VentasController> _logger;

        public VentasController(VentaService ventaService, ILogger<VentasController> logger)
        {
            _ventaService = ventaService;
            _logger = logger;
        }

        // GET /Ventas/BuscarFacturasHistorial
        [HttpGet("BuscarFacturasHistorial")]
        public async Task<IActionResult> BuscarFacturasHistorial()
        {
            try
            {
                // Ejemplo: devolver solo los últimos 200 registros resumidos
                var ventas = await _ventaService.GetHistorialResumen(100000);


                if (ventas == null)
                {
                    _logger.LogWarning("GetHistorialResumen devolvió null. Se retornará lista vacía.");
                    ventas = new List<VentaResumenEntity>();
                }

                _logger.LogInformation("BuscarFacturasHistorial: devuelve {count} registros.", ventas.Count);
                return Ok(ventas);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener historial de facturas.");
                return StatusCode(500, new { message = "Error al obtener historial", detail = ex.Message });
            }
        }

        [HttpGet("BuscarProductos")]
        public async Task<IActionResult> BuscarProductos(string? busqueda) => Ok(await _ventaService.BuscarProductos(busqueda));

        [HttpGet("BuscarClientes")]
        public async Task<IActionResult> BuscarClientes(string? busqueda) => Ok(await _ventaService.BuscarClientes(busqueda));

        [HttpGet("ObtenerNumeroFactura")]
        public async Task<IActionResult> ObtenerNumeroFactura() => Ok(await _ventaService.ObtenerProximoNumeroFactura());

        [HttpPost("Guardar")]
        public async Task<IActionResult> GuardarVenta([FromBody] VentaRequest request)
        {
            try
            {
                var detallesEntidad = request.Detalles.Select(d => new DetalleVentum
                {
                    IdProducto = d.IdProducto,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    TotalLinea = d.Total
                }).ToList();

                var venta = new Ventum
                {
                    IdCliente = request.IdCliente,
                    IdUsuario = 1,
                    SubTotal = detallesEntidad.Sum(d => d.TotalLinea),
                    ImpuestoTotal = detallesEntidad.Sum(d => d.TotalLinea) * 0.12m,
                    Total = detallesEntidad.Sum(d => d.TotalLinea) * 1.12m
                };

                int id = await _ventaService.GuardarVentaTransaccion(venta, detallesEntidad);
                return Ok(new { success = true, idVenta = id });
            }
            catch (Exception ex) { return BadRequest(new { success = false, message = ex.Message }); }
        }

        [HttpGet("ObtenerVenta")]
        public async Task<IActionResult> ObtenerVenta(int id)
        {
            var venta = await _ventaService.ObtenerVentaPorId(id);
            if (venta == null) return NotFound(new { message = "No encontrado" });
            return Ok(venta);
        }

    }

    public class VentaRequest
    {
        public int IdCliente { get; set; }
        public int IdUsuario { get; set; }
        public List<DetalleRequest> Detalles { get; set; }
    }

    public class DetalleRequest
    {
        public int IdProducto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Total { get; set; }
    }
}