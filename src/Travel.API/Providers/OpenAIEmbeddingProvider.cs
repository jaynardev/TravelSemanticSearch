using Newtonsoft.Json.Linq;

namespace Travel.API.Providers
{
    public sealed class OpenAIEmbeddingProvider(HttpClient _httpClient, IConfiguration _configuration) : IEmbeddingProvider
    {
        private string _model => _configuration["OpenAi:EmbeddingModel"] ?? "text-embedding-ada-002";

        public int Dimension
        {
            get
            {
                return int.TryParse(_configuration["OpenAi:Dimensions"] ?? "1536", out var dimension) ? dimension : 1536;
            }
        }

        public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            var body = new { model = _model, input = text };
            using (var res = await _httpClient.PostAsJsonAsync("/v1/embeddings", body, cancellationToken))
            {
                res.EnsureSuccessStatusCode();
                var jsonResponse = JObject.Parse(await res.Content.ReadAsStringAsync());
                var arr = jsonResponse["data"]![0]!["embedding"]!.Select(x => (float)x!.Value<double>()).ToArray();
                return arr;
            }
        }

        public async Task<float[][]> GetEmbedBatchAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default)
        {
            var body = new { model = _model, input = texts.ToArray() };
            using (var res = await _httpClient.PostAsJsonAsync("/v1/embeddings", body, cancellationToken))
            {
                res.EnsureSuccessStatusCode();
                var jsonResponse = JObject.Parse(await res.Content.ReadAsStringAsync());
                var embeddings = jsonResponse["data"]!
                    .OrderBy(x => x["index"]!.Value<int>())
                    .Select(x => x["embedding"]!.Select(e => (float)e!.Value<double>()).ToArray())
                    .ToArray();
                return embeddings;
            }
        }
    }
}
