using Microsoft.AspNetCore.Mvc;
using PuntoVenta.API.Models;
using PuntoVenta.API.Services;

namespace PuntoVenta.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LogErroresController : ControllerBase
    {
        private readonly AdministracionService _service;

        public LogErroresController(AdministracionService service)
        {
            _service = service;
        }

        // GET: api/LogErrores (Para el reporte del Requisito 26)
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetLogs());

        // POST: api/LogErrores (Para que el Frontend guarde sus errores aquí)
        [HttpPost]
        public async Task<IActionResult> Create(LogErrore log) => Ok(await _service.RegistrarLog(log));

        // DELETE: api/LogErrores/5 (Para limpiar el historial)
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            return await _service.EliminarLog(id) ? Ok() : NotFound();
        }
    }
}