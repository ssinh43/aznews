using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using aznews.Helpers;
using Microsoft.Extensions.Options;

namespace aznews.Services
{
    public class EmbeddingClient
    {
        private readonly HttpClient _http;
        private readonly RagOptions _opt;

        public EmbeddingClient(HttpClient http, IOptions<RagOptions> options)
        {
            _http = http;
            _opt = options.Value;
            // Địa chỉ gốc phải kết thúc bằng "/" để ghép "embeddings" đúng
            _http.BaseAddress = new Uri(_opt.EmbeddingEndpoint.TrimEnd('/') + "/");
            _http.Timeout = TimeSpan.FromSeconds(120); // lần đầu Ollama cần thời gian nạp mô hình
            if (!string.IsNullOrWhiteSpace(_opt.EmbeddingApiKey))
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _opt.EmbeddingApiKey);
        }

        public async Task<float[]> EmbedOneAsync(string text, CancellationToken ct = default)
            => (await EmbedAsync(new[] { text }, ct))[0];

        // Gửi theo lô nhỏ; trả về vector đã chuẩn hóa, đúng thứ tự đầu vào
        public async Task<List<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct = default)
        {
            var result = new List<float[]>();
            for (int i = 0; i < texts.Count; i += _opt.EmbeddingBatchSize)
            {
                var batch = texts.Skip(i).Take(_opt.EmbeddingBatchSize).ToList();
                var response = await _http.PostAsJsonAsync("embeddings",
                    new { model = _opt.EmbeddingModel, input = batch }, ct);
                string body = await response.Content.ReadAsStringAsync(ct);
                if (!response.IsSuccessStatusCode)
                    throw new HttpRequestException($"API embedding trả về {(int)response.StatusCode}: {body}");

                using var doc = JsonDocument.Parse(body);
                var items = doc.RootElement.GetProperty("data").EnumerateArray()
                    .OrderBy(e => e.GetProperty("index").GetInt32());
                foreach (var item in items)
                {
                    var vector = item.GetProperty("embedding").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                    result.Add(VectorHelper.Normalize(vector));
                }
                if (_opt.EmbeddingDelayMs > 0 && i + _opt.EmbeddingBatchSize < texts.Count)
                    await Task.Delay(_opt.EmbeddingDelayMs, ct);
            }
            return result;
        }
    }
}