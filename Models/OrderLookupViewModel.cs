using System.ComponentModel.DataAnnotations;

namespace aznews.Models
{
    public class OrderLookupViewModel
    {
        [Required(ErrorMessage = "Nhập mã đơn hàng")]
        [Range(1, long.MaxValue, ErrorMessage = "Mã đơn hàng không hợp lệ")]
        public long? OrderID { get; set; }

        [Required(ErrorMessage = "Nhập số điện thoại đã dùng khi đặt hàng")]
        public string Phone { get; set; } = string.Empty;
    }
}