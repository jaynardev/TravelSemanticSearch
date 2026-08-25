namespace Travel.API.Providers
{
    public interface IChatProvider
    {
        Task<string> ChatAsync(string prompt, CancellationToken cancellationToken = default);
    }
}
