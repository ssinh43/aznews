using aznews.Helpers;
using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace aznews.Controllers
{
    public class OrderController : Controller
    {
        private readonly DataContext _context;
        public OrderController(DataContext context)
        {
            _context = context;
        }

        [HttpGet("/order-lookup.html")]
        public IActionResult Lookup(long? id)
        {
            return View(new OrderLookupViewModel { OrderID = id });
        }

        [HttpPost("/order-lookup.html")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lookup(OrderLookupViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            string phone = PhoneHelper.Normalize(model.Phone);
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Details).ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o => o.OrderID == model.OrderID && o.Phone == phone);

            if (order == null)
            {
                ModelState.AddModelError("", "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại.");
                return View(model);
            }

            return View("Detail", order);
        }
    }
}