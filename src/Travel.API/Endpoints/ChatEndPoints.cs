using Microsoft.AspNetCore.Mvc;
using Travel.API.Providers;
using Travel.API.Services;

namespace Travel.API.Endpoints
{
    public static class ChatEndPoints
    {
        public static IEndpointRouteBuilder MapChatEndPoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("/chat/ask", async (
                [FromServices] IChatService chatService,
                ChatRequest req, CancellationToken ct) =>
            {
                var response = await chatService.AskAsync(req.Message ?? "", ct);
                return Results.Ok(response);
            })
              .WithTags("TourPackages");
            return app;
        }
        public record ChatRequest(string Message);
    }
}
