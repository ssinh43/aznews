using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using PagedList.Core;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PaymentController : Controller
    {
        private readonly DataContext _context;

        public PaymentController(DataContext context)
        {
            _context = context;
        }

        [Route("Admin/Payment")]
        [Route("Admin/Payment/Index")]
        [Route("Admin/payment-index{page:int}.html", Name = "PaymentIndex")]
        public IActionResult Index(int page = 1, string? source = null, string? result = null, string? q = null)
        {
            if (!Request.Path.Value!.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                return RedirectToRoute("PaymentIndex", new { page = 1, source, result, q });

            if (page < 1) page = 1;

            IQueryable<tblPayment> query = _context.Payments.AsNoTracking();

            if (source == "RETURN" || source == "IPN")
                query = query.Where(p => p.Source == source);

            query = result switch
            {
                "ok" => query.Where(p => p.SignatureValid && p.ResponseCode == "00" && p.TransactionStatus == "00"),
                "fail" => query.Where(p => p.SignatureValid && !(p.ResponseCode == "00" && p.TransactionStatus == "00")),
                "invalid" => query.Where(p => !p.SignatureValid),
                "review" => query.Where(p => p.SignatureValid && p.ResponseCode == "00" && p.TransactionStatus == "00"
                    && _context.Orders.Any(o => o.OrderID == p.OrderID && o.PaymentStatus == 2)),
                _ => query
            };

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                if (long.TryParse(q, out long id))
                    query = query.Where(p => p.OrderID == id || p.TransactionNo == q);
                else
                    query = query.Where(p => p.TxnRef.Contains(q) || p.TransactionNo == q);
            }

            var ordered = query.OrderByDescending(p => p.PaymentID);
            int pageSize = 20;
            PagedList<tblPayment> models = new(ordered, page, pageSize);

            ViewBag.Source = source;
            ViewBag.Result = result;
            ViewBag.Q = q;
            ViewBag.NeedReview = _context.Payments.AsNoTracking().Count(p =>
                p.SignatureValid && p.ResponseCode == "00" && p.TransactionStatus == "00"
                && _context.Orders.Any(o => o.OrderID == p.OrderID && o.PaymentStatus == 2));

            return View(models);
        }

        public async Task<IActionResult> Details(long? id)
        {
            if (id == null || id == 0) return NotFound();

            var payment = await _context.Payments.AsNoTracking()
                .FirstOrDefaultAsync(x => x.PaymentID == id);
            if (payment == null) return NotFound();

            ViewBag.Order = payment.OrderID == null ? null
                : await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderID == payment.OrderID);
            ViewBag.Params = QueryHelpers.ParseQuery(payment.RawQuery ?? string.Empty);

            return View(payment);
        }
    }
}