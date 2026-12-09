using aznews.Helpers;
using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PagedList.Core;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrderController : Controller
    {
        private readonly DataContext _context;
        public OrderController(DataContext context)
        {
            _context = context;
        }

        [Route("Admin/Order")]
        [Route("Admin/Order/Index")]
        [Route("Admin/order-index{page:int}.html", Name = "OrderIndex")]
        public IActionResult Index(int page = 1, int? status = null, string? q = null)
        {
            if (!Request.Path.Value!.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                return RedirectToRoute("OrderIndex", new { page = 1, status, q });

            if (page < 1) page = 1;
            IQueryable<tblOrder> query = _context.Orders.AsNoTracking();

            if (status != null) query = query.Where(o => o.OrderStatus == status);
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                string phone = PhoneHelper.Normalize(q);
                if (long.TryParse(q, out long id))
                    query = query.Where(o => o.OrderID == id || o.Phone == phone);
                else
                    query = query.Where(o => o.CustomerName.Contains(q) || o.Phone == phone);
            }

            var ordered = query.OrderByDescending(o => o.OrderID);
            int pageSize = 10;
            PagedList<tblOrder> models = new(ordered, page, pageSize);

            ViewBag.Status = status;
            ViewBag.Q = q;
            return View(models);
        }

        public async Task<IActionResult> Details(long? id)
        {
            if (id == null || id == 0) return NotFound();
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Details).ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null) return NotFound();
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(long id, int status)
        {
            if (!OrderStatuses.IsValid(status)) return BadRequest();
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            if (order.OrderStatus is OrderStatuses.Completed or OrderStatuses.Cancelled)
            {
                TempData["Message"] = "Đơn hàng đã kết thúc, không thể đổi trạng thái.";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.OrderStatus = status;

            if (status == OrderStatuses.Cancelled && order.PaymentStatus != 2)
                StockHelper.Restore(_context, order.OrderID);

            if (status == OrderStatuses.Completed && order.PaymentMethod == "COD")
                order.PaymentStatus = 1;

            await _context.SaveChangesAsync();
            TempData["Message"] = "Đã cập nhật trạng thái đơn hàng.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}