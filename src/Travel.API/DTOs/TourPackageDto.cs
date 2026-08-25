namespace Travel.API.DTOs
{
    public record TourPackageDto(
        string Id,
        string Name, 
        string Description,
        string Country,
        int DurationDays,
        int DurationNights,
        string PackageType,
        string TravelStyle,
        decimal Price,
        string Currency,
        string BestSeason,
        string Highlights,
        string Activities,
        string Accomodation,
        string Meals,
        string Transportation,
        string SuitableFor ,
        DateTimeOffset createdBy);
}
