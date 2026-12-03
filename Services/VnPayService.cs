using aznews.Helpers;
using aznews.Models;
using Microsoft.Extensions.Options;

namespace aznews.Services
{
    public class VnPayReturnData
    {
        public bool SignatureValid { get; set; }
        public string TxnRef { get; set; } = string.Empty;
        public long? OrderID { get; set; }
        public long AmountRaw { get; set; }
        public string ResponseCode { get; set; } = string.Empty;
        public string TransactionStatus { get; set; } = string.Empty;
        public string TransactionNo { get; set; } = string.Empty;
        public string BankCode { get; set; } = string.Empty;
        public bool Success => SignatureValid && ResponseCode == "00" && TransactionStatus == "00";
    }

    public class VnPayService
    {
        private readonly VnPayOptions _opt;

        public VnPayService(IOptions<VnPayOptions> options)
        {
            _opt = options.Value;
        }

        public int ExpireMinutes => _opt.ExpireMinutes;

        private static DateTime VietnamNow()
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Bangkok");
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
        }

        public string CreatePaymentUrl(tblOrder order, HttpContext http, string returnUrl)
        {
            var vnNow = VietnamNow();
            var remaining = (order.PaymentExpireDate ?? DateTime.Now.AddMinutes(_opt.ExpireMinutes)) - DateTime.Now;
            if (remaining < TimeSpan.FromMinutes(1)) remaining = TimeSpan.FromMinutes(1);
            var vnExpire = vnNow + remaining;

            var lib = new VnPayLibrary();
            lib.AddRequestData("vnp_Version", _opt.Version);
            lib.AddRequestData("vnp_Command", _opt.Command);
            lib.AddRequestData("vnp_TmnCode", _opt.TmnCode);
            lib.AddRequestData("vnp_Amount", ((long)(order.TotalAmount * 100)).ToString());
            lib.AddRequestData("vnp_CreateDate", vnNow.ToString("yyyyMMddHHmmss"));
            lib.AddRequestData("vnp_ExpireDate", vnExpire.ToString("yyyyMMddHHmmss"));
            lib.AddRequestData("vnp_CurrCode", _opt.CurrCode);
            lib.AddRequestData("vnp_IpAddr", VnPayLibrary.GetIpAddress(http));
            lib.AddRequestData("vnp_Locale", _opt.Locale);
            lib.AddRequestData("vnp_OrderInfo", "Thanh toan don hang " + order.OrderID);
            lib.AddRequestData("vnp_OrderType", "other");
            lib.AddRequestData("vnp_ReturnUrl", returnUrl);
            lib.AddRequestData("vnp_TxnRef", order.OrderID.ToString("D10") + vnNow.ToString("HHmmss"));
            return lib.CreateRequestUrl(_opt.BaseUrl, _opt.HashSecret);
        }

        public VnPayReturnData Parse(IQueryCollection query)
        {
            var lib = new VnPayLibrary();
            foreach (var kv in query)
            {
                if (kv.Key.StartsWith("vnp_")) lib.AddResponseData(kv.Key, kv.Value.ToString());
            }

            var d = new VnPayReturnData
            {
                SignatureValid = lib.ValidateSignature(query["vnp_SecureHash"].ToString(), _opt.HashSecret),
                TxnRef = lib.GetResponseData("vnp_TxnRef"),
                ResponseCode = lib.GetResponseData("vnp_ResponseCode"),
                TransactionStatus = lib.GetResponseData("vnp_TransactionStatus"),
                TransactionNo = lib.GetResponseData("vnp_TransactionNo"),
                BankCode = lib.GetResponseData("vnp_BankCode")
            };
            if (long.TryParse(lib.GetResponseData("vnp_Amount"), out long amount)) d.AmountRaw = amount;
            if (d.TxnRef.Length >= 10 && long.TryParse(d.TxnRef.AsSpan(0, 10), out long id)) d.OrderID = id;
            return d;
        }

        public static string Describe(string code) => code switch
        {
            "00" => "Giao dịch thành công.",
            "07" => "Giao dịch bị nghi ngờ gian lận. Vui lòng liên hệ ngân hàng.",
            "09" => "Thẻ hoặc tài khoản chưa đăng ký dịch vụ Internet Banking.",
            "10" => "Bạn đã xác thực thông tin sai quá 3 lần.",
            "11" => "Đã hết thời gian chờ thanh toán.",
            "12" => "Thẻ hoặc tài khoản đang bị khóa.",
            "13" => "Bạn nhập sai mật khẩu xác thực (OTP).",
            "24" => "Bạn đã hủy giao dịch.",
            "51" => "Tài khoản không đủ số dư.",
            "65" => "Tài khoản vượt hạn mức giao dịch trong ngày.",
            "75" => "Ngân hàng đang bảo trì.",
            "79" => "Bạn nhập sai mật khẩu thanh toán quá số lần quy định.",
            _ => "Giao dịch không thành công (mã " + code + ")."
        };
    }
}