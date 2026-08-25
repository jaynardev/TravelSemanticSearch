namespace Travel.API.Models
{
    public class TourPackageResponse(int PageIndex, int PageSize, int TotalCount, IEnumerable<TourPackage> TourPackages);
}
