using Newtonsoft.Json.Linq;

namespace Travel.API.Providers
{
    public class OllamaChatProvider(HttpClient _httpClient, IConfiguration _configuration): IChatProvider
    {

        private string _model => _configuration["Ollama:ChatModel"] ?? "tinyllama";
        private int _maxTokens => int.TryParse(_configuration["Ollama:MaxTokens"] ?? "150", out var maxTokens) ? maxTokens : 150;
        private double _temperature => double.TryParse(_configuration["Ollama:Temperature"] ?? "0.7", out var temperature) ? temperature : 0.7;
        public async Task<string> ChatAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var body = new
            {
                model = _model,
                prompt,
                stream= false,
                options= new {
                    max_predict = _maxTokens,
                    temperature = _temperature
                }              
            };
            try
            {
                using var res = await _httpClient.PostAsJsonAsync("/api/generate", body, cancellationToken);
                res.EnsureSuccessStatusCode();
                var jsonResponse = JObject.Parse(await res.Content.ReadAsStringAsync(cancellationToken));
                return jsonResponse["response"]?.ToString() ?? string.Empty;
            }
            catch (TaskCanceledException ex)
            {
               return await ChatWithStreamAsync(prompt, cancellationToken);
              
            }
            catch(Exception ex)
            {
                // Handle other exceptions
                return $"Error From OllamaChatProvider {ex.Message}";
            }             
        }

        private async Task<string> ChatWithStreamAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var body = new
            {
                model = _model,
                prompt,
                stream = true,
                options = new
                {
                    max_predict = _maxTokens,
                    temperature = _temperature
                }
            };
            using var res = await _httpClient.PostAsJsonAsync("/api/generate", body, cancellationToken);
            res.EnsureSuccessStatusCode();
            using var stream = await res.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);
            var responseBuilder = new System.Text.StringBuilder();
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;
                var json = JObject.Parse(line);
               if (json["response"]?.ToString() is string responseLine)
                    responseBuilder.AppendLine(responseLine);
                
            }
            return responseBuilder.ToString();
        }
    }
}
