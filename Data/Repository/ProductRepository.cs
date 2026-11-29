namespace Restaurant.Data.Repository
{
    public class ProductRepository : IProductRepository
    {
        private readonly RestaurantContext _context;
        private readonly PrijsProduct _prijsProduct;
        public ProductRepository(RestaurantContext context, PrijsProduct prijsProduct)
        {
            _context = context;
            _prijsProduct = prijsProduct;
        }

        public void Add(Product product)
        {
            _context.Producten.Add(product);
        }


        public async Task<List<Product>> GetAllAsync()
        {
            return await _context.Producten.OrderBy(p => p.Id).ToListAsync();
        }

        public async Task<IEnumerable<PrijsProduct>> GetPrijsProductsAsync()
        {
            return await _context.PrijsProducten.Select(pp => new PrijsProduct
            {
                Id = pp.Id,
                Prijs = pp.Prijs
            }).ToListAsync();
        }

    }
}
