using Travel.API.Models;

namespace Travel.API.Services
{
    public interface IChatService
    {
        Task<ChatResponse> AskAsync(
    string message,
    CancellationToken cancellationToken = default,
    IEnumerable<(string Role, string Content)>? chatHistory = null); //Making Context Aware
    }
}
