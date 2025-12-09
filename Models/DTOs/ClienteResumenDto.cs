namespace PuntoVenta.API.Models.DTOs
{
    public class ClienteResumenDto
    {
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
    }

    public class VentaResumenDto
    {
        public int IdVenta { get; set; }
        public string? NumeroFactura { get; set; }
        public DateTime? FechaVenta { get; set; }
        public decimal Total { get; set; }
        public ClienteResumenDto? IdClienteNavigation { get; set; }
    }
}

