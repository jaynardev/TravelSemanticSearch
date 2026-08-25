using Npgsql.Internal.Postgres;
using System.Reflection.Metadata;

namespace Travel.API.Models
{
    public record TourPackage(
        string Id,
        string Name,
        string Description,
        string Country,
        string Destination,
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
        string SuitableFor
    );
}