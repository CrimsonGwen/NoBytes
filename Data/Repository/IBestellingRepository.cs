
namespace Restaurant.Data.Repository
{
    public interface IBestellingRepository
    {
        Task<List<Bestelling>> GetAllAsync();
    }
}
