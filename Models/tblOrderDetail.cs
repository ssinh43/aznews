using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblOrderDetail")]
    public class tblOrderDetail
    {
        [Key]
        public long OrderDetailID { get; set; }
        public long OrderID { get; set; }
        public long ProductID { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }

        [ForeignKey("OrderID")]
        public virtual tblOrder? Order { get; set; }

        [ForeignKey("ProductID")]
        public virtual tblProduct? Product { get; set; }
    }
}