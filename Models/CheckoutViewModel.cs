using System.ComponentModel.DataAnnotations;

namespace aznews.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Nhập họ tên")]
        [StringLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nhập số điện thoại")]
        [RegularExpression(@"^(0|\+84)\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Nhập địa chỉ")]
        [StringLength(250)]
        public string Address { get; set; } = string.Empty;

        [Required]
        public string PaymentMethod { get; set; } = "COD";
    }
}