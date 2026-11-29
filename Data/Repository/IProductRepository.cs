namespace Restaurant.Data.Repository
{
    public interface IProductRepository
    {
        Task<List<Product>> GetAllAsync();
        public Task<IEnumerable<PrijsProduct>> GetPrijsProductsAsync();
    }
}
