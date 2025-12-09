using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PuntoVenta.API.Models;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(20, ErrorMessage = "El nombre no debe superar 20 caracteres.")]
    [RegularExpression(@"^[A-Za-zÁÉÍÓÚáéíóúÑñ\s]+$", ErrorMessage = "El nombre solo puede contener letras y espacios.")]
    public string NombreCompleto { get; set; } = null!;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(30, ErrorMessage = "El correo no debe superar 30 caracteres.")]
    public string Correo { get; set; } = null!;

    [StringLength(100, ErrorMessage = "La contraseña no debe superar 100 caracteres.")]
    public string? Clave { get; set; }

    public int IdRol { get; set; }

    public bool? Activo { get; set; }

    public int? IntentosFallidos { get; set; }

    public bool? Bloqueado { get; set; }

    public virtual Rol? IdRolNavigation { get; set; }

    public virtual ICollection<Ventum> Venta { get; set; } = new List<Ventum>();
}
