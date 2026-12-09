using aznews.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PagedList.Core;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ProductController : Controller
    {
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long MaxFileSize = 2 * 1024 * 1024; // 2 MB
        private readonly DataContext _context;

        public ProductController(DataContext context)
        {
            _context = context;
        }

        [Route("Admin/Product")]
        [Route("Admin/Product/Index")]
        [Route("Admin/product-index{page:int}.html", Name = "ProductIndex")]
        public IActionResult Index(int page = 1)
        {
            if (!Request.Path.Value!.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                return RedirectToRoute("ProductIndex", new { page = 1 });

            if (page < 1) page = 1;
            var query = _context.Products.AsNoTracking().OrderByDescending(p => p.ProductID);
            int pageSize = 10;
            PagedList<tblProduct> models = new(query, page, pageSize);
            return View(models);
        }

        public IActionResult Create()
        {
            return View(new tblProduct());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ProductName, Description, Price, Stock, IsActive")] tblProduct product, IFormFile? imageFile)
        {
            if (!ModelState.IsValid) return View(product);

            if (imageFile != null && imageFile.Length > 0)
            {
                var url = await SaveImage(imageFile);
                if (url == null)
                {
                    ModelState.AddModelError("", "Ảnh không hợp lệ (chỉ nhận jpg, png, gif, webp; tối đa 2 MB).");
                    return View(product);
                }
                product.Image = url;
            }

            product.CreatedDate = DateTime.Now;
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null || id == 0) return NotFound();
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("ProductID, ProductName, Description, Price, Stock, IsActive")] tblProduct product, IFormFile? imageFile)
        {
            var entity = await _context.Products.FindAsync(product.ProductID);
            if (entity == null) return NotFound();

            if (!ModelState.IsValid)
            {
                product.Image = entity.Image;
                return View(product);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                var url = await SaveImage(imageFile);
                if (url == null)
                {
                    ModelState.AddModelError("", "Ảnh không hợp lệ (chỉ nhận jpg, png, gif, webp; tối đa 2 MB).");
                    product.Image = entity.Image;
                    return View(product);
                }
                entity.Image = url;
            }

            entity.ProductName = product.ProductName;
            entity.Description = product.Description;
            entity.Price = product.Price;
            entity.Stock = product.Stock;
            entity.IsActive = product.IsActive;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null || id == 0) return NotFound();
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            bool inOrders = await _context.OrderDetails.AnyAsync(d => d.ProductID == id);
            if (inOrders)
            {
                product.IsActive = false;
                TempData["Message"] = "Sản phẩm đã có trong đơn hàng nên được chuyển sang trạng thái ẩn.";
            }
            else
            {
                _context.Products.Remove(product);
                TempData["Message"] = "Đã xóa sản phẩm.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task<string?> SaveImage(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExt.Contains(ext) || file.Length > MaxFileSize) return null;

            var folder = Path.Combine(Directory.GetCurrentDirectory(), "uploads", "products");
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + ext;
            using (var fs = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await file.CopyToAsync(fs);
            }
            return "/files/products/" + fileName;
        }
    }
}