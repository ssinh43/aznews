using System.Collections.Generic;

namespace aznews.Models
{
    public static class OrderStatuses
    {
        public const int New = 0;
        public const int Processing = 1;
        public const int Shipping = 2;
        public const int Completed = 3;
        public const int Cancelled = 4;

        public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
        {
            { New, "Mới đặt" },
            { Processing, "Đang xử lý" },
            { Shipping, "Đang giao hàng" },
            { Completed, "Hoàn thành" },
            { Cancelled, "Đã hủy" }
        };

        public static string Name(int status) => Names.TryGetValue(status, out var n) ? n : "Không xác định";
        public static bool IsValid(int status) => Names.ContainsKey(status);
    }
}