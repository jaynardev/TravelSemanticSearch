namespace Travel.API.Providers
{
    public sealed class OpenAIChatProvider(HttpClient _httpClient, IConfiguration _configuration) : IChatProvider
    {
        Task<string> IChatProvider.ChatAsync(string prompt, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
