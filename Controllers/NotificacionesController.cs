using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GestionInventario.Services;

namespace GestionInventario.Controllers
{
    [Authorize]
    public class NotificacionesController : Controller
    {
        private readonly NotificacionService _notificacionService;

        public NotificacionesController(NotificacionService notificacionService)
        {
            _notificacionService = notificacionService;
        }

        public async Task<IActionResult> Index()
        {
            var notificaciones = await _notificacionService.ObtenerNotificaciones();
            return View(notificaciones);
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerContador()
        {
            var notificaciones = await _notificacionService.ObtenerNotificaciones();
            return Json(new { count = notificaciones.Count });
        }
    }
}