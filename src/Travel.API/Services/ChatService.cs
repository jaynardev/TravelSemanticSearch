using Travel.API.Providers;
using Travel.API.Repositories;
using Travel.API.Models;

namespace Travel.API.Services
{
    public class ChatService : IChatService
    {
        private readonly IPgVectorRepository _repo;
        private readonly IEmbeddingProvider _embeddingProvider;
        private readonly IChatProvider _chatProvider;

        public ChatService(IPgVectorRepository repo, IEmbeddingProvider embeddingProvider, IChatProvider chatProvider)
        {
            _repo = repo;
            _embeddingProvider = embeddingProvider;
            _chatProvider = chatProvider;
        }


        public async Task<ChatResponse> AskAsync(
            string message,
            CancellationToken cancellationToken = default,
            IEnumerable<(string Role, string Content)>? chatHistory = null) //Making Context Aware
        {
            // 0. Handle greetings / small talk early
            var normalized = message.Trim().ToLower();
            if (normalized is "hi" or "hello" or "hey")
            {
                return new ChatResponse(
                    Answer: "Hello 👋, how can I help you today?",
                    TourPackages: null,
                    Sources: new List<SourceResult>
                    {
                new SourceResult("system", "Greeting fallback")
                    }
                );
            }
            //1. Embed the Query
            var embedding = await _embeddingProvider.GetEmbeddingAsync(message, cancellationToken);

            //2 Hybrid Search in PGVector

            var results = await _repo.SearchHybridAsync(message, embedding, 5, cancellationToken);

            //3 Build the context for the chat model
            string conversationalContext = BuildConversationContext(chatHistory);


            if (results.Any())
            {
                // Build tour package context for the LLM
                var tourContext = string.Join("\n",
                    results.Select(r => $"{r.Name} - ₹{r.Price} ({r.Currency})"));

                string prompt = $@"
                User asked: {message}

                Relevant Tour Packages (for your reference only):
                {string.Join("\n", results.Select(r => $"{r.Name} - ₹{r.Price} ({r.Currency})"))}

                Instruction: Do not list tour packages in your answer. Just respond conversationally (e.g., 'Here are some tour packages I found for you').
                ";

                var answer = await _chatProvider.ChatAsync(prompt, cancellationToken);
                return new ChatResponse(
                    Answer: answer,
                    TourPackages: results,
                    Sources: new List<SourceResult>
                    {
                        new SourceResult("database", "Results fetched from tour package database")
                    }
                );
            }


            // 4. Fallback to web search
            // We can search on web
            string webResults = "Premium India Cultural";
            var fallbackPrompt = $"{conversationalContext}\nUser asked: {message}\nI couldn’t find results in DB. Here is what I found on the web:\n{webResults}\n\nSummarize helpfully.";
            var fallbackAnswer = await _chatProvider.ChatAsync(fallbackPrompt, cancellationToken);

            return new ChatResponse(
            Answer: fallbackAnswer,
            TourPackages: null,
            Sources: new List<SourceResult>
            {
                new SourceResult("web", webResults)
            });
        }

        private string BuildConversationContext(IEnumerable<(string Role, string Content)>? chatHistory)
        {
            if (chatHistory == null) return string.Empty;
            return string.Join("\n", chatHistory.Select(h => $"{h.Role}: {h.Content}"));
        }

    }
}
