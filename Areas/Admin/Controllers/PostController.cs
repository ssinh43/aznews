using aznews.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PagedList.Core;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PostController : Controller
    {
        private readonly DataContext _context;

        public PostController(DataContext context)
        {
            _context = context;
        }

        // Post
        [Route("Admin/Post")]
        [Route("Admin/Post/Index")]
        [Route("Admin/post-index{page:int}.html", Name = "PostIndex")]
        public IActionResult Index(int page = 1)
        {
            var post = _context.Posts.OrderByDescending(p => p.PostID);
            int pageSize = 5; // Số bài viết trên 1 trang;
            PagedList<tblPost> models = new(post, page, pageSize);
            if (models == null)
                return NotFound();
            return View(models);
        }
                public IActionResult Create()
        {
            var mnList = (from m in _context.Menus
                        select new SelectListItem()
                        {
                            Text = m.MenuName,
                            Value = m.MenuID.ToString()
                        }).ToList();
            mnList.Insert(0, new SelectListItem()
            {
                Text = "--- Select ---",
                Value = string.Empty
            });
            ViewBag.mnList = mnList;
            return View();
        }

        [HttpPost]
        public IActionResult Create(tblPost post)
        {
            //Có thể kiểm tra dữ liệu ở đây trước khi thêm vào bảng
            if (ModelState.IsValid)
            {
                _context.Posts.Add(post);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Edit GET
        public IActionResult Edit(long? id)
        {
            if (id == null || id == 0)
                return NotFound();

            var post = _context.Posts.Find(id);
            if (post == null)
                return NotFound();

            var mnList = (from m in _context.Menus
                        select new SelectListItem()
                        {
                            Text = m.MenuName,
                            Value = m.MenuID.ToString()
                        }).ToList();
            mnList.Insert(0, new SelectListItem()
            {
                Text = "--- Select ---",
                Value = string.Empty
            });
            ViewBag.mnList = mnList;
            return View(post);
        }

        // Edit POST
        [HttpPost]
        public IActionResult Edit(tblPost post)
        {
            if (ModelState.IsValid)
            {
                _context.Posts.Update(post);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(post);
        }

        // Delete GET
        public IActionResult Delete(long? id)
        {
            if (id == null || id == 0)
                return NotFound();

            var post = _context.Posts.Find(id);
            if (post == null)
                return NotFound();

            return View(post);
        }

        // Delete POST
        [HttpPost]
        public IActionResult Delete(long id)
        {
            var delPost = _context.Posts.Find(id);
            if (delPost == null)
                return NotFound();

            _context.Posts.Remove(delPost);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}
