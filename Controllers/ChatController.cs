using aznews.Helpers;
using aznews.Models;
using aznews.Services;
using Microsoft.AspNetCore.Mvc;

namespace aznews.Controllers
{
    [ApiController]
    [Route("api/chat")]
    public class ChatController : ControllerBase
    {
        private const string HistoryKey = "ChatHistory";
        private const int MaxMessages = 12;

        private readonly AgentChatService _agent;
        private readonly ILogger<ChatController> _logger;
        private readonly IWebHostEnvironment _env;

        public ChatController(AgentChatService agent, ILogger<ChatController> logger, IWebHostEnvironment env)
        {
            _agent = agent;
            _logger = logger;
            _env = env;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request, CancellationToken ct)
        {
            var message = request?.Message?.Trim();
            if (string.IsNullOrEmpty(message) || message.Length > 500)
                return BadRequest(new { error = "Tin nhắn không hợp lệ (1–500 ký tự)." });

            var turns = HttpContext.Session.Get<List<ChatTurn>>(HistoryKey) ?? new List<ChatTurn>();

            try
            {
                var answer = await _agent.AnswerAsync(message, turns, ct);

                turns.Add(new ChatTurn { Role = "user", Content = message });
                turns.Add(new ChatTurn { Role = "assistant", Content = answer.Text });
                if (turns.Count > MaxMessages)
                    turns = turns.Skip(turns.Count - MaxMessages).ToList();
                HttpContext.Session.Set(HistoryKey, turns);

                return Ok(new { reply = answer.Text, sources = answer.Sources });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xử lý câu hỏi Agent");
                string error = _env.IsDevelopment()
                    ? "Lỗi (chỉ hiện khi phát triển): " + ex.Message
                    : "Trợ lý đang bận, vui lòng thử lại sau.";
                return StatusCode(502, new { error });
            }
        }

        [HttpPost("reset")]
        public IActionResult Reset()
        {
            HttpContext.Session.Remove(HistoryKey);
            return Ok(new { ok = true });
        }
    }
}
