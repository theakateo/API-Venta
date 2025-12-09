using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.API.Models;

public partial class Producto
{
    public int IdProducto { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(30, ErrorMessage = "El código no debe superar 30 caracteres.")]
    public string Codigo { get; set; } = null!;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(30, ErrorMessage = "El nombre no debe superar 30 caracteres.")]
    public string Nombre { get; set; } = null!;

    [Range(0.01, 99999, ErrorMessage = "El precio debe ser mayor a 0 y como máximo 5 dígitos en la parte entera.")]
    public decimal PrecioUnitario { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; }

    public virtual ICollection<DetalleVentum> DetalleVenta { get; set; } = new List<DetalleVentum>();
}
