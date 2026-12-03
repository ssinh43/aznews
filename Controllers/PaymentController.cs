using aznews.Helpers;
using aznews.Models;
using aznews.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Controllers
{
    public class PaymentController : Controller
    {
        private readonly DataContext _db;
        private readonly VnPayService _vnpay;
        private readonly PaymentResultService _result;

        public PaymentController(DataContext db, VnPayService vnpay, PaymentResultService result)
        {
            _db = db;
            _vnpay = vnpay;
            _result = result;
        }

        [HttpPost("/payment/pay")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(long orderId, string phone)
        {
            string normalized = PhoneHelper.Normalize(phone);
            var order = await _db.Orders.FirstOrDefaultAsync(o =>
                o.OrderID == orderId && o.Phone == normalized && o.PaymentMethod == "VNPAY");
            if (order == null) return NotFound();

            bool expired = order.PaymentExpireDate != null && order.PaymentExpireDate < DateTime.Now;
            if (order.PaymentStatus != 0 || order.OrderStatus == OrderStatuses.Cancelled || expired)
            {
                TempData["PayMessage"] = "Đơn hàng không còn ở trạng thái chờ thanh toán.";
                return Redirect("/order-lookup.html?id=" + orderId);
            }

            string returnUrl = Url.Action(nameof(VnPayReturn), "Payment", null, Request.Scheme)!;
            return Redirect(_vnpay.CreatePaymentUrl(order, HttpContext, returnUrl));
        }

        [HttpGet("/payment/vnpay-return")]
        public async Task<IActionResult> VnPayReturn()
        {
            var data = _vnpay.Parse(Request.Query);
            await _result.LogAsync("RETURN", data, Request.QueryString.Value ?? string.Empty);
            var outcome = await _result.ApplyAsync(data);

            var order = data.OrderID == null ? null
                : await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderID == data.OrderID);

            bool paid = outcome == PaymentOutcome.Paid
                || (outcome == PaymentOutcome.AlreadyProcessed && order?.PaymentStatus == 1);

            if (paid && order != null)
            {
                HttpContext.Session.Remove("Cart");
                return View("~/Views/Cart/Success.cshtml", order);
            }

            ViewBag.Message = outcome switch
            {
                PaymentOutcome.InvalidSignature => "Chữ ký không hợp lệ, giao dịch bị từ chối.",
                PaymentOutcome.OrderNotFound => "Không tìm thấy đơn hàng.",
                PaymentOutcome.AmountMismatch => "Số tiền không khớp với đơn hàng.",
                PaymentOutcome.PaidButOrderCancelled =>
                    "Giao dịch đã thành công nhưng đơn hàng đã hết hạn. Vui lòng liên hệ cửa hàng, mã đơn #" + order?.OrderID + ".",
                _ => VnPayService.Describe(data.ResponseCode)
            };
            return View("Failed");
        }

        [HttpGet("/payment/vnpay-ipn")]
        public async Task<IActionResult> VnPayIpn()
        {
            var data = _vnpay.Parse(Request.Query);
            await _result.LogAsync("IPN", data, Request.QueryString.Value ?? string.Empty);
            var outcome = await _result.ApplyAsync(data);

            return outcome switch
            {
                PaymentOutcome.InvalidSignature => IpnResponse("97", "Invalid signature"),
                PaymentOutcome.OrderNotFound => IpnResponse("01", "Order not found"),
                PaymentOutcome.AmountMismatch => IpnResponse("04", "Invalid amount"),
                PaymentOutcome.AlreadyProcessed => IpnResponse("02", "Order already confirmed"),
                _ => IpnResponse("00", "Confirm Success")
            };
        }

        private ContentResult IpnResponse(string code, string message) =>
            Content($"{{\"RspCode\":\"{code}\",\"Message\":\"{message}\"}}", "application/json");
    }
}