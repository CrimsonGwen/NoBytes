namespace Restaurant.Services
{
    public class ParameterService : IParameterService
    {
        private readonly RestaurantContext _context;

        public ParameterService(RestaurantContext context)
        {
            _context = context;
        }

        public async Task<string?> GetValueAsync(string naam, string? fallback = null)
        {
            var param = await _context.Set<Parameter>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Naam == naam);

            return string.IsNullOrWhiteSpace(param?.Waarde) ? fallback : param.Waarde.Trim();
        }

        public async Task<int> GetIntAsync(string naam, int fallback)
        {
            var raw = await GetValueAsync(naam);
            return int.TryParse(raw, out var value) ? value : fallback;
        }

        public async Task<bool> GetBoolAsync(string naam, bool fallback = false)
        {
            var raw = await GetValueAsync(naam);
            if (string.IsNullOrWhiteSpace(raw))
                return fallback;

            return raw.Trim().ToLowerInvariant() is "1" or "true" or "ja" or "yes";
        }
    }
}
