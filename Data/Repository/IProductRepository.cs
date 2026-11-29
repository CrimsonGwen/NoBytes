namespace Restaurant.Data.Repository
{
    public interface IProductRepository
    { 
         public Task<List<Product>> GetAllProductsAsync();
    }
}
