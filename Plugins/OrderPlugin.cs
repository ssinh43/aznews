using System.ComponentModel;
using System.Text;
using aznews.Helpers;
using aznews.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace aznews.Plugins
{
    public class OrderPlugin
    {
        private readonly DataContext _db;
        private readonly ILogger<OrderPlugin> _log;

        public OrderPlugin(DataContext db, ILogger<OrderPlugin> log)
        {
            _db = db;
            _log = log;
        }

        [KernelFunction("lookup_order")]
        [Description("Tra cứu thông tin và trạng thái một đơn hàng bằng mã đơn hàng và số điện thoại đặt hàng. Bắt buộc phải có đủ cả hai thông tin; nếu khách chưa cung cấp đủ, KHÔNG gọi hàm này mà hãy hỏi khách.")]
        public async Task<string> LookupOrderAsync(
            [Description("Mã đơn hàng (số nguyên dương, ví dụ: 30004).")]
            long orderId,
            [Description("Số điện thoại khách đã dùng khi đặt hàng.")]
            string phone,
            CancellationToken ct = default)
        {
            string normalizedPhone = PhoneHelper.Normalize(phone);
            _log.LogInformation("Tool Order.lookup_order: orderId={OrderId}, phone={Phone}", orderId, normalizedPhone);

            if (orderId <= 0 || string.IsNullOrWhiteSpace(normalizedPhone))
                return "Thiếu mã đơn hàng hoặc số điện thoại hợp lệ.";

            var order = await _db.Orders
                .AsNoTracking()
                .Include(o => o.Details)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(o => o.OrderID == orderId && o.Phone == normalizedPhone, ct);

            if (order == null)
                return "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn hàng và số điện thoại đã dùng khi đặt.";

            string paymentText = order.PaymentMethod == "COD"
                ? (order.PaymentStatus == 1 ? "COD - Đã thanh toán" : "COD - Thanh toán khi nhận hàng")
                : order.PaymentStatus switch
                {
                    1 => "VNPay - Đã thanh toán",
                    2 => "VNPay - Thanh toán thất bại / Đã hủy",
                    _ => order.PaymentExpireDate != null
                        ? $"VNPay - Chờ thanh toán (hạn đến {order.PaymentExpireDate:HH:mm dd/MM/yyyy})"
                        : "VNPay - Chờ thanh toán"
                };

            var sb = new StringBuilder();
            sb.AppendLine($"Đơn hàng #{order.OrderID}:");
            sb.AppendLine($"- Ngày đặt: {order.CreatedDate:dd/MM/yyyy HH:mm}");
            sb.AppendLine($"- Người nhận: {order.CustomerName}");
            sb.AppendLine($"- Trạng thái đơn hàng: {OrderStatuses.Name(order.OrderStatus)}");
            sb.AppendLine($"- Thanh toán: {paymentText}");
            sb.AppendLine($"- Tổng tiền: {order.TotalAmount:N0} đ");
            sb.AppendLine("- Chi tiết sản phẩm:");
            foreach (var d in order.Details)
            {
                string name = d.Product?.ProductName ?? $"Sản phẩm #{d.ProductID}";
                sb.AppendLine($"  + {name} x {d.Quantity} ({d.Price:N0} đ/sp)");
            }

            if (order.PaymentMethod == "VNPAY" && order.PaymentStatus == 0 && order.OrderStatus != OrderStatuses.Cancelled)
                sb.AppendLine($"- Lưu ý: Khách có thể vào /orderlookup.html?id={order.OrderID} để thanh toán lại qua VNPay trước hạn.");

            return sb.ToString();
        }
    }
}
