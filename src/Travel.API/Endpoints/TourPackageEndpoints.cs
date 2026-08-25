using Travel.API.Models;
using Travel.API.Providers;
using Travel.API.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Travel.API.Endpoints
{
    public static class TourPackageEndpoints
    {
        public static IEndpointRouteBuilder MapSemanticData(this IEndpointRouteBuilder app)
        {
            app.MapPost("/tourpackage/load", async (
                [FromServices] IEmbeddingProvider embeddingProvider,
                [FromServices] IPgVectorRepository pgVectorRepository,
                [FromBody] IEnumerable<TourPackage> tourPackages,
                CancellationToken ct
                ) =>
            {
                foreach (var p in tourPackages)
                {
                    var text = $"{p.Name} {p.Description} {p.Destination} {p.Country} {p.PackageType} {p.TravelStyle} {p.BestSeason} {p.Highlights} {p.Activities} {p.Accomodation} {p.Meals} {p.Transportation} {p.SuitableFor}";
                    var embedding = await embeddingProvider.GetEmbeddingAsync(text, ct);
                    await pgVectorRepository.InsertTravel(p, embedding);
                }
                return Results.Ok(new { Message = "Tour packages loaded successfully." });

            })
              .WithTags("TourPackages");

            app.MapGet("/tourpackage/getall", async (
              [FromServices] IPgVectorRepository pgVectorRepository,
              [FromQuery] int pageSize,
              [FromQuery] int pageNumber,
              CancellationToken ct
              ) =>
            {
                var tourPackages = await pgVectorRepository.GetAllTravelPackagesAsync(pageSize, pageNumber, ct);
                return Results.Ok(tourPackages);

            })
              .WithTags("TourPackages");

            return app;
        }
    }
}
