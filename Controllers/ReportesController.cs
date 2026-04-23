using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GestionInventario.Data;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
using Syncfusion.Drawing;

namespace GestionInventario.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var categorias = await _context.Productos
                .Where(p => p.Activo)
                .Select(p => p.Categoria)
                .Distinct()
                .Where(c => !string.IsNullOrEmpty(c))
                .OrderBy(c => c)
                .ToListAsync();

            ViewBag.Categorias = categorias;

            var productos = await _context.Productos
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            ViewBag.Productos = productos;

            return View();
        }

        public async Task<IActionResult> GenerarReporteProductos(string searchText, string categoria, string estado)
        {
            var query = _context.Productos.Where(p => p.Activo);

            if (!string.IsNullOrEmpty(searchText))
                query = query.Where(p => p.Codigo.Contains(searchText) || p.Nombre.Contains(searchText));

            if (!string.IsNullOrEmpty(categoria))
                query = query.Where(p => p.Categoria == categoria);

            if (!string.IsNullOrEmpty(estado))
            {
                switch (estado.ToLower())
                {
                    case "bajo":
                        query = query.Where(p => p.Cantidad <= p.CantidadMinima && p.Cantidad > 0);
                        break;
                    case "normal":
                        query = query.Where(p => p.Cantidad > p.CantidadMinima);
                        break;
                    case "sin":
                        query = query.Where(p => p.Cantidad == 0);
                        break;
                }
            }

            var productos = await query
                .OrderBy(p => p.Categoria)
                .ThenBy(p => p.Nombre)
                .ToListAsync();

            ViewBag.Filtros = new { SearchText = searchText, Categoria = categoria, Estado = estado };

            var totalProductos = productos.Count();
            var stockBajo = productos.Count(p => p.Cantidad <= p.CantidadMinima && p.Cantidad > 0);
            var sinStock = productos.Count(p => p.Cantidad <= 0);
            var stockNormal = totalProductos - stockBajo - sinStock;
            var valorTotalInventario = productos.Sum(p => p.Precio * p.Cantidad);

            using (PdfDocument document = new PdfDocument())
            {
                document.PageSettings.Size = PdfPageSize.A4;
                document.PageSettings.Margins.All = 20;
                PdfPage page = document.Pages.Add();
                PdfGraphics graphics = page.Graphics;

                // ==================== COLORES DEL SISTEMA ====================
                Color primaryColor = Color.FromArgb(102, 126, 234);   // #667eea
                Color secondaryColor = Color.FromArgb(118, 75, 162);  // #764ba2
                Color accentColor = Color.FromArgb(99, 102, 241);     // #6366f1
                Color darkColor = Color.FromArgb(31, 41, 55);         // #1f2937
                Color lightBg = Color.FromArgb(249, 250, 251);        // #f9fafb
                Color borderColor = Color.FromArgb(229, 231, 235);    // #e5e7eb

                // Fuentes
                PdfFont titleFont = new PdfStandardFont(PdfFontFamily.Helvetica, 22, PdfFontStyle.Bold);
                PdfFont subtitleFont = new PdfStandardFont(PdfFontFamily.Helvetica, 9);
                PdfFont headerFont = new PdfStandardFont(PdfFontFamily.Helvetica, 10, PdfFontStyle.Bold);
                PdfFont regularFont = new PdfStandardFont(PdfFontFamily.Helvetica, 9);
                PdfFont statNumberFont = new PdfStandardFont(PdfFontFamily.Helvetica, 20, PdfFontStyle.Bold);
                PdfFont statLabelFont = new PdfStandardFont(PdfFontFamily.Helvetica, 9);
                PdfFont smallFont = new PdfStandardFont(PdfFontFamily.Helvetica, 8);

                float y = 20;
                float pageWidth = page.GetClientSize().Width;

                // ==================== ENCABEZADO ====================
                // Logo o ícono decorativo
                graphics.DrawString("📊", new PdfStandardFont(PdfFontFamily.Helvetica, 28), new PdfSolidBrush(primaryColor), new PointF(pageWidth / 2 - 15, y));
                y += 30;

                // Título principal
                graphics.DrawString("REPORTE DE INVENTARIO", titleFont, new PdfSolidBrush(darkColor), new PointF(0, y));
                y += 28;

                // Línea decorativa gradiente
                graphics.DrawLine(new PdfPen(new PdfSolidBrush(primaryColor), 3), 0, y, pageWidth / 2, y);
                graphics.DrawLine(new PdfPen(new PdfSolidBrush(secondaryColor), 3), pageWidth / 2, y, pageWidth, y);
                y += 15;

                // Fecha
                graphics.DrawString(DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy, HH:mm 'hrs'"), subtitleFont, new PdfSolidBrush(Color.FromArgb(107, 114, 128)), new PointF(0, y));
                y += 25;

                // ==================== TABLA DE PRODUCTOS ====================
                float[] colWidths = { 50, 105, 75, 65, 45, 45, 65 };
                float x = 0;
                float cellH = 30;

                string[] headers = { "CÓDIGO", "PRODUCTO", "CATEGORÍA", "PRECIO", "STOCK", "MÍNIMO", "ESTADO" };

                // Encabezados con gradiente
                for (int i = 0; i < headers.Length; i++)
                {
                    RectangleF cellRect = new RectangleF(x, y, colWidths[i], cellH);
                    graphics.DrawRectangle(new PdfSolidBrush(primaryColor), cellRect);
                    graphics.DrawRectangle(new PdfPen(new PdfSolidBrush(secondaryColor), 0.5f), cellRect);
                    graphics.DrawString(headers[i], headerFont, PdfBrushes.White, cellRect, new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                    x += colWidths[i];
                }
                y += cellH;

                // Datos con filas alternadas
                int rowCount = 0;
                foreach (var item in productos)
                {
                    string estadoProducto = item.Cantidad <= 0 ? "Sin Stock" : (item.Cantidad <= item.CantidadMinima ? "Stock Bajo" : "Normal");
                    string[] rowData = { item.Codigo, item.Nombre.Length > 20 ? item.Nombre.Substring(0, 20) + "..." : item.Nombre, item.Categoria, item.Precio.ToString("C2"), item.Cantidad.ToString(), item.CantidadMinima.ToString(), estadoProducto };

                    x = 0;
                    PdfBrush rowBrush = (rowCount % 2 == 0) ? new PdfSolidBrush(Color.FromArgb(255, 255, 255)) : new PdfSolidBrush(lightBg);

                    for (int i = 0; i < rowData.Length; i++)
                    {
                        RectangleF cellRect = new RectangleF(x, y, colWidths[i], cellH);
                        graphics.DrawRectangle(rowBrush, cellRect);
                        graphics.DrawRectangle(new PdfPen(new PdfSolidBrush(borderColor), 0.5f), cellRect);

                        PdfBrush textBrush = PdfBrushes.Black;
                        if (i == 6)
                        {
                            if (estadoProducto == "Stock Bajo")
                                textBrush = new PdfSolidBrush(Color.FromArgb(245, 158, 11));
                            else if (estadoProducto == "Sin Stock")
                                textBrush = new PdfSolidBrush(Color.FromArgb(239, 68, 68));
                            else
                                textBrush = new PdfSolidBrush(Color.FromArgb(34, 197, 94));
                        }

                        graphics.DrawString(rowData[i], regularFont, textBrush, cellRect, new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                        x += colWidths[i];
                    }
                    y += cellH;
                    rowCount++;
                }

                y += 20;

                // ==================== TARJETAS DE ESTADÍSTICAS ====================
                float cardW = (pageWidth - 40) / 5;
                float cardH = 70;
                float cardX = 0;

                // Tarjeta 1 - Total Productos (Morado)
                graphics.DrawRectangle(new PdfSolidBrush(primaryColor), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(totalProductos.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 45), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("TOTAL PRODUCTOS", statLabelFont, PdfBrushes.White, new RectangleF(cardX, y + 45, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                cardX += cardW + 10;

                // Tarjeta 2 - Stock Normal (Verde)
                graphics.DrawRectangle(new PdfSolidBrush(Color.FromArgb(34, 197, 94)), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(stockNormal.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 45), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("STOCK NORMAL", statLabelFont, PdfBrushes.White, new RectangleF(cardX, y + 45, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                cardX += cardW + 10;

                // Tarjeta 3 - Stock Bajo (Naranja)
                graphics.DrawRectangle(new PdfSolidBrush(Color.FromArgb(245, 158, 11)), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(stockBajo.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 45), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("STOCK BAJO", statLabelFont, PdfBrushes.White, new RectangleF(cardX, y + 45, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                cardX += cardW + 10;

                // Tarjeta 4 - Sin Stock (Rojo)
                graphics.DrawRectangle(new PdfSolidBrush(Color.FromArgb(239, 68, 68)), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(sinStock.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 45), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("SIN STOCK", statLabelFont, PdfBrushes.White, new RectangleF(cardX, y + 45, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                cardX += cardW + 10;

                // Tarjeta 5 - Valor Total (Morado Oscuro)
                graphics.DrawRectangle(new PdfSolidBrush(secondaryColor), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(valorTotalInventario.ToString("C0"), new PdfStandardFont(PdfFontFamily.Helvetica, 12, PdfFontStyle.Bold), PdfBrushes.White, new RectangleF(cardX, y, cardW, 45), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("VALOR TOTAL", statLabelFont, PdfBrushes.White, new RectangleF(cardX, y + 45, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));

                y += cardH + 20;

                // ==================== SECCIÓN DE ANÁLISIS ====================
                // Título de sección
                graphics.DrawString("📈 ANÁLISIS DEL INVENTARIO", headerFont, new PdfSolidBrush(primaryColor), new PointF(0, y));
                y += 20;

                // Fondo de análisis
                RectangleF analysisRect = new RectangleF(0, y, pageWidth, 85);
                graphics.DrawRectangle(new PdfSolidBrush(lightBg), analysisRect);
                graphics.DrawRectangle(new PdfPen(new PdfSolidBrush(borderColor), 1), analysisRect);

                float analysisY = y + 12;
                graphics.DrawString($"• Salud del inventario: {(totalProductos > 0 ? Math.Round((double)stockNormal / totalProductos * 100, 1) : 0)}% de productos con stock normal", regularFont, PdfBrushes.Black, new PointF(15, analysisY));
                analysisY += 18;
                graphics.DrawString($"• Productos críticos: {stockBajo + sinStock} productos requieren atención inmediata", regularFont, PdfBrushes.Black, new PointF(15, analysisY));
                analysisY += 18;
                graphics.DrawString($"• Valor promedio por producto: {(totalProductos > 0 ? (valorTotalInventario / totalProductos).ToString("C2") : "0")}", regularFont, PdfBrushes.Black, new PointF(15, analysisY));
                analysisY += 18;
                graphics.DrawString($"• Rotación estimada: {(stockBajo > 0 ? "⚠️ Alta demanda - Revisar stock" : "✅ Estable - Mantener control")}", regularFont, (stockBajo > 0 ? new PdfSolidBrush(Color.FromArgb(245, 158, 11)) : new PdfSolidBrush(Color.FromArgb(34, 197, 94))), new PointF(15, analysisY));

                y = analysisRect.Bottom + 15;

                // ==================== FOOTER ====================
                graphics.DrawLine(new PdfPen(new PdfSolidBrush(borderColor), 1), 0, y, pageWidth, y);
                y += 8;
                graphics.DrawString($"GestionInventario - Reporte generado automáticamente - Página 1 de 1", smallFont, new PdfSolidBrush(Color.FromArgb(156, 163, 175)), new PointF(0, y));

                using (MemoryStream stream = new MemoryStream())
                {
                    document.Save(stream);
                    stream.Position = 0;
                    return File(stream.ToArray(), "application/pdf", $"Reporte_Inventario_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
                }
            }
        }

        public async Task<IActionResult> GenerarReporteMovimientos(DateTime? fechaDesde, DateTime? fechaHasta, int? productoId, string tipo)
        {
            var query = _context.MovimientosStock
                .Include(m => m.Producto)
                .Include(m => m.Usuario)
                .AsQueryable();

            if (fechaDesde.HasValue)
                query = query.Where(m => m.Fecha.Date >= fechaDesde.Value.Date);

            if (fechaHasta.HasValue)
                query = query.Where(m => m.Fecha.Date <= fechaHasta.Value.Date);

            if (productoId.HasValue && productoId.Value > 0)
                query = query.Where(m => m.ProductoId == productoId.Value);

            if (!string.IsNullOrEmpty(tipo))
                query = query.Where(m => m.Tipo == tipo);

            var movimientos = await query
                .OrderByDescending(m => m.Fecha)
                .ToListAsync();

            ViewBag.FiltrosMovimientos = new
            {
                FechaDesde = fechaDesde?.ToString("dd/MM/yyyy"),
                FechaHasta = fechaHasta?.ToString("dd/MM/yyyy"),
                ProductoId = productoId,
                Tipo = tipo
            };

            var totalMovimientos = movimientos.Count();
            var entradas = movimientos.Count(m => m.Tipo == "entrada");
            var salidas = movimientos.Count(m => m.Tipo == "salida");

            using (PdfDocument document = new PdfDocument())
            {
                document.PageSettings.Size = PdfPageSize.A4;
                document.PageSettings.Margins.All = 20;
                PdfPage page = document.Pages.Add();
                PdfGraphics graphics = page.Graphics;

                Color primaryColor = Color.FromArgb(102, 126, 234);
                Color secondaryColor = Color.FromArgb(118, 75, 162);
                Color darkColor = Color.FromArgb(31, 41, 55);
                Color lightBg = Color.FromArgb(249, 250, 251);
                Color borderColor = Color.FromArgb(229, 231, 235);

                PdfFont titleFont = new PdfStandardFont(PdfFontFamily.Helvetica, 22, PdfFontStyle.Bold);
                PdfFont subtitleFont = new PdfStandardFont(PdfFontFamily.Helvetica, 9);
                PdfFont headerFont = new PdfStandardFont(PdfFontFamily.Helvetica, 10, PdfFontStyle.Bold);
                PdfFont regularFont = new PdfStandardFont(PdfFontFamily.Helvetica, 8);
                PdfFont statNumberFont = new PdfStandardFont(PdfFontFamily.Helvetica, 20, PdfFontStyle.Bold);
                PdfFont smallFont = new PdfStandardFont(PdfFontFamily.Helvetica, 8);

                float y = 20;
                float pageWidth = page.GetClientSize().Width;

                // Encabezado
                graphics.DrawString("📋", new PdfStandardFont(PdfFontFamily.Helvetica, 28), new PdfSolidBrush(primaryColor), new PointF(pageWidth / 2 - 15, y));
                y += 30;
                graphics.DrawString("REPORTE DE MOVIMIENTOS", titleFont, new PdfSolidBrush(darkColor), new PointF(0, y));
                y += 28;
                graphics.DrawLine(new PdfPen(new PdfSolidBrush(primaryColor), 3), 0, y, pageWidth / 2, y);
                graphics.DrawLine(new PdfPen(new PdfSolidBrush(secondaryColor), 3), pageWidth / 2, y, pageWidth, y);
                y += 15;
                graphics.DrawString(DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy, HH:mm 'hrs'"), subtitleFont, new PdfSolidBrush(Color.FromArgb(107, 114, 128)), new PointF(0, y));
                y += 25;

                // Tabla
                float[] colWidths = { 90, 100, 55, 45, 90, 130 };
                float x = 0;
                float cellH = 28;

                string[] movHeaders = { "FECHA", "PRODUCTO", "TIPO", "CANT.", "USUARIO", "OBSERVACIÓN" };
                for (int i = 0; i < movHeaders.Length; i++)
                {
                    RectangleF cellRect = new RectangleF(x, y, colWidths[i], cellH);
                    graphics.DrawRectangle(new PdfSolidBrush(primaryColor), cellRect);
                    graphics.DrawRectangle(new PdfPen(new PdfSolidBrush(secondaryColor), 0.5f), cellRect);
                    graphics.DrawString(movHeaders[i], headerFont, PdfBrushes.White, cellRect, new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                    x += colWidths[i];
                }
                y += cellH;

                int rowCount = 0;
                foreach (var item in movimientos.Take(50))
                {
                    x = 0;
                    PdfBrush rowBrush = (rowCount % 2 == 0) ? new PdfSolidBrush(Color.FromArgb(255, 255, 255)) : new PdfSolidBrush(lightBg);

                    string[] rowData = { item.Fecha.ToString("dd/MM/yyyy HH:mm"), item.Producto?.Nombre.Length > 15 ? item.Producto.Nombre.Substring(0, 15) + "..." : (item.Producto?.Nombre ?? "N/A"), item.Tipo.ToUpper(), item.Cantidad.ToString(), item.Usuario?.UserName?.Split('@')[0] ?? "Sistema", item.Observacion?.Length > 25 ? item.Observacion.Substring(0, 25) + "..." : (item.Observacion ?? "") };

                    for (int i = 0; i < rowData.Length; i++)
                    {
                        RectangleF cellRect = new RectangleF(x, y, colWidths[i], cellH);
                        graphics.DrawRectangle(rowBrush, cellRect);
                        graphics.DrawRectangle(new PdfPen(new PdfSolidBrush(borderColor), 0.5f), cellRect);

                        PdfBrush textBrush = PdfBrushes.Black;
                        if (i == 2 && item.Tipo == "entrada")
                            textBrush = new PdfSolidBrush(Color.FromArgb(34, 197, 94));
                        else if (i == 2 && item.Tipo == "salida")
                            textBrush = new PdfSolidBrush(Color.FromArgb(239, 68, 68));

                        graphics.DrawString(rowData[i], regularFont, textBrush, cellRect, new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                        x += colWidths[i];
                    }
                    y += cellH;
                    rowCount++;
                }

                y += 15;

                // Tarjetas resumen
                float cardW = (pageWidth - 40) / 3;
                float cardH = 60;
                float cardX = 0;

                graphics.DrawRectangle(new PdfSolidBrush(primaryColor), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(totalMovimientos.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 40), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("TOTAL MOVIMIENTOS", regularFont, PdfBrushes.White, new RectangleF(cardX, y + 40, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                cardX += cardW + 10;

                graphics.DrawRectangle(new PdfSolidBrush(Color.FromArgb(34, 197, 94)), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(entradas.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 40), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("ENTRADAS", regularFont, PdfBrushes.White, new RectangleF(cardX, y + 40, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                cardX += cardW + 10;

                graphics.DrawRectangle(new PdfSolidBrush(Color.FromArgb(239, 68, 68)), new RectangleF(cardX, y, cardW, cardH));
                graphics.DrawString(salidas.ToString(), statNumberFont, PdfBrushes.White, new RectangleF(cardX, y, cardW, 40), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));
                graphics.DrawString("SALIDAS", regularFont, PdfBrushes.White, new RectangleF(cardX, y + 40, cardW, 20), new PdfStringFormat(PdfTextAlignment.Center, PdfVerticalAlignment.Middle));

                y += cardH + 15;

                // Footer
                graphics.DrawLine(new PdfPen(new PdfSolidBrush(borderColor), 1), 0, y, pageWidth, y);
                y += 8;
                graphics.DrawString($"GestionInventario - Reporte generado automáticamente - Página 1 de 1", smallFont, new PdfSolidBrush(Color.FromArgb(156, 163, 175)), new PointF(0, y));

                using (MemoryStream stream = new MemoryStream())
                {
                    document.Save(stream);
                    stream.Position = 0;
                    return File(stream.ToArray(), "application/pdf", $"Reporte_Movimientos_{DateTime.Now:yyyyMMdd_HHmm}.pdf");
                }
            }
        }
    }
}