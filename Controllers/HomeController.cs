using System.Diagnostics;
using GestionInventario.Models;
using GestionInventario.Data;
using GestionInventario.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace GestionInventario.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        // Constructor con dependencias necesarias
        public HomeController(
            ILogger<HomeController> logger,
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                // ==================== ESTADÍSTICAS DEL DASHBOARD ====================

                // 1. Total productos activos
                ViewBag.TotalProductos = await _context.Productos.CountAsync(p => p.Activo);

                // 2. Productos con stock bajo (cantidad <= cantidad mínima Y cantidad > 0)
                ViewBag.StockBajo = await _context.Productos.CountAsync(p => p.Activo && p.Cantidad <= p.CantidadMinima && p.Cantidad > 0);

                // 3. Productos sin stock
                ViewBag.SinStock = await _context.Productos.CountAsync(p => p.Activo && p.Cantidad == 0);

                // 4. Productos por vencer (próximos 30 días)
                var fechaLimite = DateTime.Now.AddDays(30);
                ViewBag.PorVencer = await _context.Productos.CountAsync(p => p.Activo && p.FechaVencimiento.HasValue && p.FechaVencimiento <= fechaLimite);

                // 5. Total usuarios registrados
                ViewBag.TotalUsuarios = await _userManager.Users.CountAsync();

                // 6. Últimos 5 movimientos de stock
                var ultimosMovimientos = await _context.MovimientosStock
                    .Include(m => m.Producto)
                    .Include(m => m.Usuario)
                    .OrderByDescending(m => m.Fecha)
                    .Take(5)
                    .Select(m => new
                    {
                        ProductoNombre = m.Producto != null ? m.Producto.Nombre : "Producto eliminado",
                        Tipo = m.Tipo,
                        Cantidad = m.Cantidad,
                        Fecha = m.Fecha,
                        UsuarioNombre = m.Usuario != null ? m.Usuario.UserName : "Sistema"
                    })
                    .ToListAsync();

                ViewBag.UltimosMovimientos = ultimosMovimientos;

                // 7. Notificaciones recientes (usando tu servicio existente)
                var notificacionService = new NotificacionService(_context);
                var notificaciones = await notificacionService.ObtenerNotificaciones();
                ViewBag.NotificacionesRecientes = notificaciones.Take(5).ToList();

                // 8. Valor total del inventario (suma de precio * cantidad)
                var valorTotalInventario = await _context.Productos
                    .Where(p => p.Activo)
                    .SumAsync(p => p.Precio * p.Cantidad);
                ViewBag.ValorTotalInventario = valorTotalInventario;

                // 9. Movimientos del día de hoy
                var hoy = DateTime.Today;
                var movimientosHoy = await _context.MovimientosStock
                    .CountAsync(m => m.Fecha.Date == hoy);
                ViewBag.MovimientosHoy = movimientosHoy;

                // 10. Productos para el modal de acciones rápidas
                var productosList = await _context.Productos
                    .Where(p => p.Activo)
                    .OrderBy(p => p.Nombre)
                    .ToListAsync();

                ViewBag.Productos = productosList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar el dashboard");
                // Valores por defecto si hay error
                ViewBag.TotalProductos = 0;
                ViewBag.StockBajo = 0;
                ViewBag.SinStock = 0;
                ViewBag.PorVencer = 0;
                ViewBag.TotalUsuarios = 0;
                ViewBag.UltimosMovimientos = new List<object>();
                ViewBag.NotificacionesRecientes = new List<Notificacion>();
                ViewBag.ValorTotalInventario = 0;
                ViewBag.MovimientosHoy = 0;
                ViewBag.Productos = new List<Producto>();
            }

            return View();
        }

        // API endpoint para refrescar datos del dashboard (opcional)
        [HttpGet]
        public async Task<IActionResult> GetDashboardData()
        {
            try
            {
                var data = new
                {
                    TotalProductos = await _context.Productos.CountAsync(p => p.Activo),
                    StockBajo = await _context.Productos.CountAsync(p => p.Activo && p.Cantidad <= p.CantidadMinima && p.Cantidad > 0),
                    SinStock = await _context.Productos.CountAsync(p => p.Activo && p.Cantidad == 0),
                    PorVencer = await _context.Productos.CountAsync(p => p.Activo && p.FechaVencimiento.HasValue && p.FechaVencimiento <= DateTime.Now.AddDays(30)),
                    TotalUsuarios = await _userManager.Users.CountAsync(),
                    ValorTotalInventario = await _context.Productos.Where(p => p.Activo).SumAsync(p => p.Precio * p.Cantidad)
                };
                return Json(data);
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        // API endpoint para obtener productos (para acciones rápidas)
        [HttpGet]
        public async Task<IActionResult> GetProductos()
        {
            var productos = await _context.Productos
                .Where(p => p.Activo)
                .Select(p => new { Id = p.Id, Nombre = p.Nombre, Stock = p.Cantidad })
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            return Json(productos);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}