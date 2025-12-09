using System;
using System.Collections.Generic;

namespace PuntoVenta.API.Models;

public partial class Ventum
{
    public int IdVenta { get; set; }

    public string? NumeroFactura { get; set; }

    public int IdCliente { get; set; }

    public int IdUsuario { get; set; }

    public DateTime? FechaVenta { get; set; }

    public decimal SubTotal { get; set; }

    public decimal ImpuestoTotal { get; set; }

    public decimal Total { get; set; }

    public virtual ICollection<DetalleVentum> DetalleVenta { get; set; } = new List<DetalleVentum>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
