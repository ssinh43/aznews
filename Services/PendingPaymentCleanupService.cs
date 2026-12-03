using aznews.Models;
using Microsoft.EntityFrameworkCore;

namespace aznews.Services
{
    public class PendingPaymentCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<PendingPaymentCleanupService> _log;

        public PendingPaymentCleanupService(IServiceScopeFactory scopes, ILogger<PendingPaymentCleanupService> log)
        {
            _scopes = scopes;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<DataContext>();
                    var result = scope.ServiceProvider.GetRequiredService<PaymentResultService>();

                    var limit = DateTime.Now.AddMinutes(-2);
                    var ids = await db.Orders.AsNoTracking()
                        .Where(o => o.PaymentMethod == "VNPAY"
                            && o.PaymentStatus == 0
                            && o.PaymentExpireDate != null
                            && o.PaymentExpireDate < limit)
                        .Select(o => o.OrderID)
                        .Take(50)
                        .ToListAsync(stoppingToken);

                    foreach (var id in ids)
                    {
                        if (await result.MarkFailedAsync(id))
                            _log.LogInformation("Đã hủy đơn {OrderId} quá hạn thanh toán", id);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError(ex, "Lỗi khi dọn đơn quá hạn thanh toán");
                }

                try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
                catch (OperationCanceledException) { }
            }
        }
    }
}