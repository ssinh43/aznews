using System.ComponentModel;
using System.Text;
using aznews.Helpers;
using aznews.Models;
using aznews.Services;
using Microsoft.SemanticKernel;

namespace aznews.Plugins
{
    public class ArticlePlugin
    {
        private readonly PostRetriever _retriever;
        private readonly ILogger<ArticlePlugin> _log;

        public List<SourceDto> CollectedSources { get; } = new();

        public ArticlePlugin(PostRetriever retriever, ILogger<ArticlePlugin> log)
        {
            _retriever = retriever;
            _log = log;
        }

        // LƯU Ý: đề bài PDF thiếu thuộc tính [KernelFunction]; cần có để LLM thấy hàm "search_articles".
        [KernelFunction("search_articles")]
        [Description("Tìm kiếm thông tin trong các bài viết tin tức của tòa soạn AZ News: sự kiện, lễ hội, giá vé tham quan, dự án, vốn đầu tư, học bổng...")]
        public async Task<string> SearchArticlesAsync(
            [Description("Câu truy vấn tìm kiếm đầy đủ ý nghĩa (nếu người dùng hỏi nối tiếp, hãy tự bổ sung chủ ngữ/ngữ cảnh từ câu trước).")]
            string query,
            CancellationToken ct = default)
        {
            _log.LogInformation("Tool Article.search_articles: query='{Query}'", query);

            var retrieval = await _retriever.SearchAsync(query, ct);
            if (!retrieval.HasRelevant)
                return "Không tìm thấy bài viết nào có thông tin liên quan trong cơ sở dữ liệu AZ News.";

            var groups = retrieval.Hits
                .GroupBy(h => h.Chunk.PostID)
                .Select(g => new
                {
                    PostID = g.Key,
                    Title = g.First().Chunk.Title,
                    Best = g.Max(x => x.Score),
                    Chunks = g.OrderBy(x => x.Chunk.ChunkIndex).Select(x => x.Chunk.Content).ToList()
                })
                .OrderByDescending(g => g.Best)
                .ToList();

            var sb = new StringBuilder();
            foreach (var g in groups)
            {
                var existing = CollectedSources.FirstOrDefault(s => s.PostID == g.PostID);
                string label;
                if (existing == null)
                {
                    label = $"Bài {CollectedSources.Count + 1}";
                    CollectedSources.Add(new SourceDto
                    {
                        Label = label,
                        PostID = g.PostID,
                        Title = g.Title,
                        Url = PostLinks.Build(g.Title, g.PostID)
                    });
                }
                else
                {
                    label = existing.Label;
                }

                sb.AppendLine($"[{label}] Tiêu đề: {g.Title}");
                foreach (var c in g.Chunks)
                    sb.AppendLine(c);
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
