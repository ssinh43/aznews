using aznews.Helpers;
using aznews.Models;
using aznews.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace aznews.Controllers
{
    public class CartController : Controller
    {
        private const string CartKey = "Cart";
        private readonly DataContext _context;
        private readonly VnPayService _vnpay;

        public CartController(DataContext context, VnPayService vnpay)
        {
            _context = context;
            _vnpay = vnpay;
        }

        private List<CartItem> GetCart() => HttpContext.Session.Get<List<CartItem>>(CartKey) ?? new List<CartItem>();
        private void SaveCart(List<CartItem> cart) => HttpContext.Session.Set(CartKey, cart);

        [Route("/cart.html")]
        public IActionResult Index()
        {
            return View(GetCart());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddToCart(long id, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;
            var product = _context.Products.FirstOrDefault(p => p.ProductID == id && p.IsActive);
            if (product == null) return NotFound();

            if (product.Stock < 1)
            {
                TempData["CartError"] = $"\"{product.ProductName}\" đã hết hàng.";
                return RedirectToAction(nameof(Index));
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == id);
            int newQty = (item?.Quantity ?? 0) + quantity;

            if (newQty > product.Stock)
            {
                TempData["CartError"] = $"\"{product.ProductName}\" chỉ còn {product.Stock} sản phẩm.";
                newQty = product.Stock;
            }

            if (item != null)
            {
                item.Quantity = newQty;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Image = product.Image,
                    Price = product.Price,
                    Quantity = newQty
                });
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Update(long id, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == id);
            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    int stock = _context.Products.Where(p => p.ProductID == id).Select(p => p.Stock).FirstOrDefault();
                    if (stock <= 0)
                    {
                        cart.Remove(item);
                        TempData["CartError"] = $"\"{item.ProductName}\" đã hết hàng nên được bỏ khỏi giỏ.";
                    }
                    else
                    {
                        if (quantity > stock) TempData["CartError"] = $"\"{item.ProductName}\" chỉ còn {stock} sản phẩm.";
                        item.Quantity = Math.Min(Math.Min(quantity, stock), 99);
                    }
                }
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(long id)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductID == id);
            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Clear()
        {
            HttpContext.Session.Remove(CartKey);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public ActionResult Checkout()
        {
            if (!GetCart().Any()) return RedirectToAction(nameof(Index));
            return View(new CheckoutViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(CheckoutViewModel model)
        {
            var cart = GetCart();
            if (!cart.Any()) return RedirectToAction(nameof(Index));
            if (!ModelState.IsValid) return View(model);

            bool isVnPay = model.PaymentMethod == "VNPAY";
            var order = CreateOrderFromCart(model, cart, isVnPay ? "VNPAY" : "COD");
            if (order == null) return View(model);

            if (isVnPay)
            {
                // SỬA: PaymentExpireDate đã được đặt trong CreateOrderFromCart,
                // không cần SaveChanges() lần nữa. Giỏ hàng chưa xóa để khách đặt lại nếu thanh toán lỗi.
                string returnUrl = Url.Action("VnPayReturn", "Payment", null, Request.Scheme)!;
                return Redirect(_vnpay.CreatePaymentUrl(order, HttpContext, returnUrl));
            }

            HttpContext.Session.Remove(CartKey);
            return RedirectToAction(nameof(Success), new { id = order.OrderID });
        }

        public IActionResult Success(long id)
        {
            var order = _context.Orders.Find(id);
            if (order == null) return NotFound();
            return View(order);
        }

        private tblOrder? CreateOrderFromCart(CheckoutViewModel model, List<CartItem> cart, string paymentMethod)
        {
            var ids = cart.Select(c => c.ProductID).ToList();
            var products = _context.Products
                .Where(p => ids.Contains(p.ProductID) && p.IsActive)
                .ToDictionary(p => p.ProductID);

            if (products.Count != ids.Count)
            {
                ModelState.AddModelError("", "Một số sản phẩm không còn bán. Vui lòng kiểm tra lại giỏ hàng.");
                return null;
            }

            using var tran = _context.Database.BeginTransaction();
            try
            {
                var order = new tblOrder
                {
                    CustomerName = model.CustomerName.Trim(),
                    Phone = PhoneHelper.Normalize(model.Phone),
                    Email = model.Email?.Trim(),
                    Address = model.Address.Trim(),
                    PaymentMethod = paymentMethod,
                    PaymentStatus = 0,
                    OrderStatus = 0,
                    CreatedDate = DateTime.Now,
                    // SỬA: đặt hạn thanh toán ngay khi tạo đơn VNPay
                    PaymentExpireDate = paymentMethod == "VNPAY"
                        ? DateTime.Now.AddMinutes(_vnpay.ExpireMinutes)
                        : null,
                    TotalAmount = cart.Sum(c => products[c.ProductID].Price * c.Quantity)
                };

                _context.Orders.Add(order);
                _context.SaveChanges();

                foreach (var c in cart)
                {
                    _context.OrderDetails.Add(new tblOrderDetail
                    {
                        OrderID = order.OrderID,
                        ProductID = c.ProductID,
                        Quantity = c.Quantity,
                        Price = products[c.ProductID].Price
                    });
                }
                _context.SaveChanges();

                foreach (var c in cart)
                {
                    int rows = _context.Products
                        .Where(p => p.ProductID == c.ProductID && p.Stock >= c.Quantity)
                        .ExecuteUpdate(s => s.SetProperty(p => p.Stock, p => p.Stock - c.Quantity));

                    if (rows == 0)
                    {
                        tran.Rollback();
                        ModelState.AddModelError("", $"Sản phẩm \"{products[c.ProductID].ProductName}\" không đủ hàng. Vui lòng giảm số lượng trong giỏ.");
                        return null;
                    }
                }

                tran.Commit();
                return order;
            }
            catch
            {
                tran.Rollback();
                throw;
            }
        }
    }
}