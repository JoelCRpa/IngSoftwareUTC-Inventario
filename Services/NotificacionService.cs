using GestionInventario.Data;
using Microsoft.EntityFrameworkCore;

namespace GestionInventario.Services
{
    public class NotificacionService
    {
        private readonly ApplicationDbContext _context;

        public NotificacionService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Notificacion>> ObtenerNotificaciones()
        {
            var notificaciones = new List<Notificacion>();

            // Productos próximos a caducar (menos de 30 días)
            var fechaLimite = DateTime.Now.AddDays(30);
            var productosPorCaducar = await _context.Productos
                .Where(p => p.Activo && p.FechaVencimiento != null && p.FechaVencimiento <= fechaLimite)
                .OrderBy(p => p.FechaVencimiento)
                .ToListAsync();

            foreach (var producto in productosPorCaducar)
            {
                var diasRestantes = (producto.FechaVencimiento.Value - DateTime.Now).Days;
                notificaciones.Add(new Notificacion
                {
                    Tipo = "Caducidad",
                    Mensaje = $"El producto '{producto.Nombre}' vence en {diasRestantes} días",
                    Fecha = DateTime.Now,
                    ProductoId = producto.Id,
                    Gravedad = diasRestantes <= 7 ? "Alta" : "Media",
                    Leida = false
                });
            }

            // Productos con stock bajo
            var productosStockBajo = await _context.Productos
                .Where(p => p.Activo && p.Cantidad <= p.CantidadMinima)
                .ToListAsync();

            foreach (var producto in productosStockBajo)
            {
                notificaciones.Add(new Notificacion
                {
                    Tipo = "Stock Bajo",
                    Mensaje = $"El producto '{producto.Nombre}' tiene stock bajo ({producto.Cantidad} unidades)",
                    Fecha = DateTime.Now,
                    ProductoId = producto.Id,
                    Gravedad = producto.Cantidad == 0 ? "Alta" : "Media",
                    Leida = false
                });
            }

            return notificaciones.OrderByDescending(n => n.Gravedad).ThenBy(n => n.Fecha).ToList();
        }
    }

    public class Notificacion
    {
        public string Tipo { get; set; }
        public string Mensaje { get; set; }
        public DateTime Fecha { get; set; }
        public int? ProductoId { get; set; }
        public string Gravedad { get; set; }
        public bool Leida { get; set; }
    }
}