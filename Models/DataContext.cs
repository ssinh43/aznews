using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using aznews.Areas.Admin.Models;
using aznews.Models;
using Microsoft.EntityFrameworkCore;

namespace aznews.Models
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }
        public DbSet<tblMenu> Menus { get; set; }
        public DbSet<viewPostMenu> viewPostMenus { get; set; }
        public DbSet<AdminMenu> AdminMenus { get; set; }
        public DbSet<tblPost> Posts { get; set; }
        public DbSet<AdminUser> AdminUsers { get; set; }
        public virtual DbSet<tblProduct> Products { get; set; }
        public virtual DbSet<tblOrder> Orders { get; set; }
        public virtual DbSet<tblOrderDetail> OrderDetails { get; set; }
        public DbSet<tblPayment> Payments { get; set; }
        public DbSet<tblPostChunk> PostChunks { get; set; }
    }
}