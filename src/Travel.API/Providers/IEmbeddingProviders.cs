namespace Travel.API.Providers
{
    public interface IEmbeddingProvider
    {
       
        int Dimension { get; }
        Task<float[]> GetEmbeddingAsync(string texts, CancellationToken cancellationToken = default);
        Task<float[][]> GetEmbedBatchAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default);
    }
}
