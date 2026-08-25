using Microsoft.AspNetCore.Mvc;
using Travel.API.Providers;

namespace Travel.API.Endpoints
{
    public static class EmbeddingEndPoints
    {
        public static IEndpointRouteBuilder MapEmbeddingTest(this IEndpointRouteBuilder app)
        {
            app.MapPost("/embeddings/test", HandleEmbeddingTest)
                .WithName("TestEmbedding")
                .WithDescription("Test embedding generation for a given text")
                .WithTags("Embeddings");

            return app;
        }

        private static async Task<IResult> HandleEmbeddingTest(
            [FromServices] IEmbeddingProvider provider,
            [FromBody] TestReq req,
            CancellationToken ct)
        {
            var vector = await provider.GetEmbeddingAsync(req.Text ?? "", ct);
            return Results.Ok(new
            {
                provider = provider.GetType().Name,
                dimensions = provider.Dimension,
                length = vector.Length
            });
        }

        public record TestReq(string Text);
    }
}
