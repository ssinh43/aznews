using aznews.Models;
using System.Linq;

namespace aznews.Helpers
{
    public static class StockHelper
    {
        public static void Restore(DataContext ctx, long orderId)
        {
            var lines = ctx.OrderDetails.Where(d => d.OrderID == orderId).ToList();
            foreach (var l in lines)
            {
                var product = ctx.Products.Find(l.ProductID);
                if (product != null) product.Stock += l.Quantity;
            }
        }
    }
}