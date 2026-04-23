using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionInventario.Data;
using GestionInventario.Models;


namespace GestionInventario.Controllers
{
    [Authorize] // Requiere autenticación
    public class ProductosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ProductosController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Productos - LISTA (accesible para todos)
        public async Task<IActionResult> Index()
        {
            var productos = await _context.Productos
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
            return View(productos);
        }

        // GET: Productos/Create (solo admin)
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Productos/Create (solo admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("Codigo,Nombre,Descripcion,Categoria,Precio,Cantidad,CantidadMinima,FechaVencimiento")] Producto producto)
        {
            if (ModelState.IsValid)
            {
                producto.FechaCreacion = DateTime.Now;
                producto.Activo = true;

                _context.Add(producto);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Producto creado exitosamente";
                return RedirectToAction(nameof(Index));
            }
            return View(producto);
        }

        // GET: Productos/Edit/5 (solo admin)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
                return NotFound();

            return View(producto);
        }

        // POST: Productos/Edit/5 (solo admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Codigo,Nombre,Descripcion,Categoria,Precio,Cantidad,CantidadMinima,FechaVencimiento,Activo,FechaCreacion")] Producto producto)
        {
            if (id != producto.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(producto);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Producto actualizado exitosamente";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductoExists(producto.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(producto);
        }

        // POST: Productos/Delete/5 (solo admin)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto != null)
            {
                producto.Activo = false; // Borrado lógico
                await _context.SaveChangesAsync();
                TempData["Success"] = "Producto eliminado exitosamente";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Productos/AjustarStock (accesible para todos)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjustarStock(int id, int cantidad, string tipo, string observacion)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
                return NotFound();

            var usuario = await _userManager.GetUserAsync(User);

            if (tipo == "entrada")
            {
                producto.Cantidad += cantidad;
            }
            else if (tipo == "salida")
            {
                if (producto.Cantidad >= cantidad)
                {
                    producto.Cantidad -= cantidad;
                }
                else
                {
                    TempData["Error"] = "Stock insuficiente";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Registrar movimiento
            var movimiento = new MovimientoStock
            {
                ProductoId = id,
                Tipo = tipo,
                Cantidad = cantidad,
                UsuarioId = usuario.Id,
                Observacion = observacion,
                Fecha = DateTime.Now
            };

            _context.Add(movimiento);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Stock actualizado correctamente";
            return RedirectToAction(nameof(Index));
        }

        private bool ProductoExists(int id)
        {
            return _context.Productos.Any(e => e.Id == id);
        }
    }
}
