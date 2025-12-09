namespace PuntoVenta.API.Models
{
    public class ClienteResumenDto
    {
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
    }

    public class VentaResumenEntity
    {
        public int IdVenta { get; set; }
        public string? NumeroFactura { get; set; }
        public DateTime? FechaVenta { get; set; }
        public decimal Total { get; set; }
        public ClienteResumenDto? IdClienteNavigation { get; set; }
    }
}       