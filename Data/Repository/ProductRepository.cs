namespace Restaurant.Data.Repository
{
    public class ProductRepository : IProductRepository
    {
        private readonly RestaurantContext _context;
        public ProductRepository(RestaurantContext context)
        {
            _context = context;
        }
        public async Task<List<Product>> GetAllProductsAsync()
        {
            return await _context.Producten.AsNoTracking().OrderBy(p => p.Naam)
                .ToListAsync();
        }
   
    }
}
