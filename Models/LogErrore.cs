using System;
using System.Collections.Generic;

namespace PuntoVenta.API.Models;

public partial class LogErrore
{
    public int IdLog { get; set; }

    public string? MensajeError { get; set; }

    public string? StackTrace { get; set; }

    public DateTime? Fecha { get; set; }

    public string? PantallaOdetalle { get; set; }

    public int? IdUsuario { get; set; }
}
