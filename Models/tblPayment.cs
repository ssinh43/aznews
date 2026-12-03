using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblPayment")]
    public class tblPayment
    {
        [Key]
        public long PaymentID { get; set; }
        public long? OrderID { get; set; }
        public string Provider { get; set; } = "VNPAY";
        public string Source { get; set; } = string.Empty;
        public string TxnRef { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? ResponseCode { get; set; }
        public string? TransactionStatus { get; set; }
        public string? TransactionNo { get; set; }
        public string? BankCode { get; set; }
        public bool SignatureValid { get; set; }
        public string? RawQuery { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}