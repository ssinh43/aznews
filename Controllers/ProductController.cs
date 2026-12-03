using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace aznews.Controllers
{
    public class ProductController : Controller
    {
        private readonly DataContext _context;
        public ProductController(DataContext context) { _context = context; }

        [Route("/shop.html")]
        public IActionResult Index()
        {
            var products = _context.Products
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.CreatedDate)
                .ToList();
            return View(products);
        }
    }
}