using aznews.Models;
using Microsoft.EntityFrameworkCore;

namespace aznews.Services
{
    public enum PaymentOutcome
    {
        Paid,                   // vừa ghi nhận thanh toán thành công
        Failed,                 // vừa ghi nhận thất bại và đã hoàn hàng về kho
        AlreadyProcessed,       // đơn đã được xử lý trước đó (gọi lặp)
        InvalidSignature,
        OrderNotFound,
        AmountMismatch,
        PaidButOrderCancelled   // khách đã trả tiền nhưng đơn đã bị hủy do quá hạn: cần xử lý thủ công
    }

    public class PaymentResultService
    {
        private readonly DataContext _db;

        public PaymentResultService(DataContext db)
        {
            _db = db;
        }

        public async Task LogAsync(string source, VnPayReturnData d, string rawQuery)
        {
            long? orderId = null;
            if (d.OrderID != null && await _db.Orders.AnyAsync(o => o.OrderID == d.OrderID))
                orderId = d.OrderID;

            _db.Payments.Add(new tblPayment
            {
                OrderID = orderId,
                Source = source,
                TxnRef = d.TxnRef.Length > 50 ? d.TxnRef.Substring(0, 50) : d.TxnRef,
                Amount = d.AmountRaw / 100m,
                ResponseCode = d.ResponseCode,
                TransactionStatus = d.TransactionStatus,
                TransactionNo = d.TransactionNo,
                BankCode = d.BankCode,
                SignatureValid = d.SignatureValid,
                RawQuery = rawQuery.Length > 2000 ? rawQuery.Substring(0, 2000) : rawQuery
            });
            await _db.SaveChangesAsync();
        }

        public async Task<PaymentOutcome> ApplyAsync(VnPayReturnData d)
        {
            if (!d.SignatureValid) return PaymentOutcome.InvalidSignature;
            if (d.OrderID == null) return PaymentOutcome.OrderNotFound;

            var order = await _db.Orders.AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderID == d.OrderID && o.PaymentMethod == "VNPAY");
            if (order == null) return PaymentOutcome.OrderNotFound;

            if (d.AmountRaw != (long)(order.TotalAmount * 100)) return PaymentOutcome.AmountMismatch;

            if (d.Success)
            {
                int rows = await _db.Orders
                    .Where(o => o.OrderID == order.OrderID && o.PaymentStatus == 0)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(o => o.PaymentStatus, 1)
                        .SetProperty(o => o.TransactionNo, d.TransactionNo));

                if (rows == 1) return PaymentOutcome.Paid;

                int status = await _db.Orders.Where(o => o.OrderID == order.OrderID)
                    .Select(o => o.PaymentStatus).FirstAsync();
                return status == 1 ? PaymentOutcome.AlreadyProcessed : PaymentOutcome.PaidButOrderCancelled;
            }

            return await MarkFailedAsync(order.OrderID)
                ? PaymentOutcome.Failed
                : PaymentOutcome.AlreadyProcessed;
        }

        public async Task<bool> MarkFailedAsync(long orderId)
        {
            await using var tran = await _db.Database.BeginTransactionAsync();

            int rows = await _db.Orders
                .Where(o => o.OrderID == orderId && o.PaymentStatus == 0)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.PaymentStatus, 2)
                    .SetProperty(o => o.OrderStatus, OrderStatuses.Cancelled));

            if (rows == 0)
            {
                await tran.RollbackAsync();
                return false;
            }

            var lines = await _db.OrderDetails.AsNoTracking()
                .Where(d => d.OrderID == orderId)
                .Select(d => new { d.ProductID, d.Quantity })
                .ToListAsync();

            foreach (var l in lines)
            {
                await _db.Products
                    .Where(p => p.ProductID == l.ProductID)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + l.Quantity));
            }

            await tran.CommitAsync();
            return true;
        }
    }
}