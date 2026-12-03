using aznews.Models;
using aznews.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace aznews.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class RagController : Controller
    {
        private readonly DataContext _db;
        private readonly PostIndexer _indexer;
        private readonly PostRetriever _retriever;

        public RagController(DataContext db, PostIndexer indexer, PostRetriever retriever)
        {
            _db = db; _indexer = indexer; _retriever = retriever;
        }

        [Route("Admin/Rag")]
        [Route("Admin/Rag/Index")]
        public async Task<IActionResult> Index()
        {
            ViewBag.ActivePosts = await _db.Posts.CountAsync(p => p.IsActive == true);
            ViewBag.IndexedPosts = await _db.PostChunks.Select(c => c.PostID).Distinct().CountAsync();
            ViewBag.Chunks = await _db.PostChunks.CountAsync();
            ViewBag.Models = await _db.PostChunks.Select(c => c.EmbeddingModel).Distinct().ToListAsync();
            return View();
        }

        [HttpPost("Admin/Rag/Reindex")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reindex(bool force, CancellationToken ct)
        {
            var r = await _indexer.IndexAllAsync(force, ct);
            string message = $"Đã lập chỉ mục {r.PostsIndexed} bài ({r.ChunksCreated} đoạn), " +
                             $"bỏ qua {r.PostsSkipped} bài không đổi, xóa chỉ mục của {r.PostsRemoved} bài không còn hiển thị.";
            if (r.Errors.Count > 0) message += " LỖI: " + string.Join("; ", r.Errors);
            TempData["Message"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Admin/Rag/Test")]
        public IActionResult Test() => View(new RetrievalResult());

        [HttpPost("Admin/Rag/Test")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Test(string question, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(question)) return View(new RetrievalResult());
            ViewBag.Question = question.Trim();
            try
            {
                return View(await _retriever.SearchAsync(question.Trim(), ct, debug: true));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(new RetrievalResult());
            }
        }
    }
}