using System;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using aznews.Utilities;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (!Functions.IsLogin())
            return RedirectToAction("Index", "Login");
            
            return View();
        }
        public IActionResult Logout()
            {
                Functions._UserID = 0;
                Functions._UserName = string.Empty;
                Functions._Email = string.Empty;
                Functions._Message = string.Empty;
                return RedirectToAction("Index", "Home");
            }
    }
}