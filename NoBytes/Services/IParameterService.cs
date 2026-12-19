namespace Restaurant.Services
{
    public interface IParameterService
    {
        Task<string?> GetValueAsync(string naam, string? fallback = null);
        Task<int> GetIntAsync(string naam, int fallback);
        Task<bool> GetBoolAsync(string naam, bool fallback = false);
    }
}
