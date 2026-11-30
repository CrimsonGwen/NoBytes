namespace Restaurant.Data.Repository
{
    public interface IProductRepository
    {
        Task<List<Product>> GetAllAsync();

        Task<List<Product>> GetActiveAsync();

        Task<Product?> GetByIdAsync(int id);

        Task<decimal?> GetCurrentPriceAsync(int productId);

        Task AddAsync(Product product);

        Task UpdateAsync(Product product);

        Task DeleteAsync(int id);
    }
}
