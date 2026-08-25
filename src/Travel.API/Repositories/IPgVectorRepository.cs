using Travel.API.Models;

namespace Travel.API.Repositories
{
    public interface IPgVectorRepository
    {
        Task<IEnumerable<TourPackage>> GetAllTravelPackagesAsync(int pageSize, int pageNumber, CancellationToken cancellationToken = default);
        Task InsertTravel(TourPackage Travel,
            float[] embedding); 
        Task<IEnumerable<TourPackage>> SearchByVectorAsync(float[] queryVector, int topK =5, CancellationToken cancellationToken = default);
        Task<IEnumerable<TourPackage>> SearchByKeywordAsync(string keyword, int topK = 5, CancellationToken cancellationToken = default);
        Task<IEnumerable<TourPackage>> SearchHybridAsync(string keyword, float[] queryVector,   int topK = 5, CancellationToken cancellationToken = default);
    }
}
