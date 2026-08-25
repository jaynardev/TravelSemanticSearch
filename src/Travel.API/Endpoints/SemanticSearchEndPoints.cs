using Microsoft.AspNetCore.Mvc;
using Travel.API.Providers;
using Travel.API.Repositories;

namespace Travel.API.Endpoints
{
    public static class SemanticSearchEndPoints
    {
        private const int DefaultTopK = 5;
        private const int MaxTopK = 100;

        public static IEndpointRouteBuilder MapSemanticSearch(this IEndpointRouteBuilder app)
        {
            app.MapPost("/search/vector", VectorSearchHandler)
                .WithName("VectorSearch")
                .WithDescription("Performs semantic search using vector embeddings")
                .WithTags("Semantic Search");
               

            app.MapPost("/search/keywords", KeywordSearchHandler)
                .WithName("KeywordSearch")
                .WithDescription("Performs traditional keyword-based search")
                .WithTags("Semantic Search");
               ;

            app.MapPost("/search/hybrid", HybridSearchHandler)
                .WithName("HybridSearch")
                .WithDescription("Performs hybrid search combining vector and keyword matching")
                .WithTags("Semantic Search");
               

            return app;
        }

        private static async Task<IResult> VectorSearchHandler(
            [FromServices] IEmbeddingProvider embeddingProvider,
            [FromServices] IPgVectorRepository pgVectorRepository,
            [FromBody] SearchRequest request,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return Results.BadRequest(new { Error = "Query cannot be empty" });
            }

            var topK = ValidateAndNormalizeTopK(request.TopK);
            var embedding = await embeddingProvider.GetEmbeddingAsync(request.Query, ct);
            var results = await pgVectorRepository.SearchByVectorAsync(embedding, topK, ct);

            return Results.Ok(results);
        }

        private static async Task<IResult> KeywordSearchHandler(
            [FromServices] IPgVectorRepository pgVectorRepository,
            [FromBody] SearchRequest request,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return Results.BadRequest(new { Error = "Query cannot be empty" });
            }

            var topK = ValidateAndNormalizeTopK(request.TopK);
            var results = await pgVectorRepository.SearchByKeywordAsync(request.Query, topK, ct);

            return Results.Ok(results);
        }

        private static async Task<IResult> HybridSearchHandler(
            [FromServices] IEmbeddingProvider embeddingProvider,
            [FromServices] IPgVectorRepository pgVectorRepository,
            [FromBody] SearchRequest request,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return Results.BadRequest(new { Error = "Query cannot be empty" });
            }

            var topK = ValidateAndNormalizeTopK(request.TopK);
            var embedding = await embeddingProvider.GetEmbeddingAsync(request.Query, ct);
            var results = await pgVectorRepository.SearchHybridAsync(request.Query, embedding, topK, ct);

            return Results.Ok(results);
        }

        private static int ValidateAndNormalizeTopK(int? topK)
        {
            if (!topK.HasValue)
            {
                return DefaultTopK;
            }

            return topK.Value switch
            {
                <= 0 => DefaultTopK,
                > MaxTopK => MaxTopK,
                _ => topK.Value
            };
        }

        public record SearchRequest(string Query, int? TopK);
    }
}
