using System.ComponentModel;
using System.Text;
using aznews.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace aznews.Plugins
{
    public class ShopPlugin
    {
        private readonly DataContext _db;
        private readonly ILogger<ShopPlugin> _log;

        public ShopPlugin(DataContext db, ILogger<ShopPlugin> log)
        {
            _db = db;
            _log = log;
        }

        [KernelFunction("search_products")]
        [Description("CHỈ tìm kiếm các ấn phẩm/sản phẩm đang bán trong cửa hàng AZ News (tạp chí, ấn phẩm xuân, gói đọc...). KHÔNG dùng để tra giá vé lễ hội hay sự kiện trong tin tức.")]
        public async Task<string> SearchProductsAsync(
            [Description("Từ khóa tên sản phẩm cần tìm (ví dụ: 'tạp chí', 'gói đọc', 'xuân'). Có thể để trống nếu muốn xem toàn bộ cửa hàng.")]
            string? keyword = null,
            [Description("Mức giá tối đa bằng VNĐ (ví dụ: 100000). Để null nếu không giới hạn giá.")]
            decimal? maxPrice = null,
            [Description("Chỉ lấy sản phẩm còn hàng trong kho (true/false).")]
            bool onlyInStock = false,
            CancellationToken ct = default)
        {
            _log.LogInformation("Tool Shop.search_products: keyword='{Keyword}', maxPrice={MaxPrice}, onlyInStock={InStock}",
                keyword, maxPrice, onlyInStock);

            var query = _db.Products.AsNoTracking().Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim();
                query = query.Where(p =>
                    p.ProductName.Contains(kw) ||
                    (p.Description != null && p.Description.Contains(kw)));
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
                query = query.Where(p => p.Price <= maxPrice.Value);

            if (onlyInStock)
                query = query.Where(p => p.Stock > 0);

            var list = await query
                .OrderBy(p => p.Price)
                .Take(10)
                .Select(p => new { p.ProductID, p.ProductName, p.Description, p.Price, p.Stock })
                .ToListAsync(ct);

            if (list.Count == 0)
                return "Không tìm thấy sản phẩm này trong cửa hàng ấn phẩm AZ News. " +
                       "Nếu người dùng đang hỏi về sự kiện, lễ hội, giá vé hoặc thông tin tin tức, hãy gọi công cụ Article.search_articles để tra cứu trong các bài viết.";

            var sb = new StringBuilder();
            sb.AppendLine($"Tìm thấy {list.Count} sản phẩm (đặt mua tại trang /shop.html):");
            foreach (var p in list)
            {
                string stockText = p.Stock > 0 ? $"Còn {p.Stock} sản phẩm" : "Hết hàng";
                sb.AppendLine($"- [{p.ProductID}] {p.ProductName} | Giá: {p.Price:N0} đ | Tình trạng: {stockText} | Mô tả: {p.Description ?? "Không có"}");
            }
            return sb.ToString();
        }
    }
}
