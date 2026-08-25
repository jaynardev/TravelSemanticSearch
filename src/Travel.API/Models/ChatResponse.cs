namespace Travel.API.Models
{
    public record ChatResponse(
        string Answer,
           IEnumerable<TourPackage>? TourPackages = null,
           IEnumerable<SourceResult>? Sources = null
    );
}
