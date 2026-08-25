using Newtonsoft.Json.Linq;

namespace Travel.API.Providers
{
    public class OllamaEmbeddingProvider (HttpClient _httpClient, IConfiguration _configuration): IEmbeddingProvider
    {
        
        private string _model => _configuration["Ollama:EmbeddingModel"] ?? "nomic-embed-text";

        public int  Dimension {get{return   int.TryParse(_configuration["Ollama:Dimensions"] ??"768", out var dimension) ? dimension : 768;}}

        public async Task<float[][]> GetEmbedBatchAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default)
        {
          
            var results = new List<float[]>();
            foreach (var text in texts)
            {
                var body = new { model = _model, prompt = text };
                using (var res = await _httpClient.PostAsJsonAsync("/api/embeddings", body, cancellationToken))
                {
                    res.EnsureSuccessStatusCode();
                    var jsonResponse = JObject.Parse(await res.Content.ReadAsStringAsync());
                    var arr = jsonResponse["embedding"]!.Select(x => (float)x!.Value<Double>()).ToArray();
                    results.Add(arr);
                }
            }
            return results.ToArray();
        }

        public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            var body = new { model = _model, prompt = text };
            using (var res = await _httpClient.PostAsJsonAsync("/api/embeddings", body, cancellationToken))
            {
                res.EnsureSuccessStatusCode();
                var jsonResponse = JObject.Parse(await res.Content.ReadAsStringAsync());
                var arr = jsonResponse["embedding"]!.Select(x => (float)x!.Value<Double>()).ToArray();
                return arr;
            }            
        }

    
    }
}
