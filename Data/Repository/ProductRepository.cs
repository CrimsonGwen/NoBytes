using Microsoft.EntityFrameworkCore;
namespace Restaurant.Data.Repository
{
    public class ProductRepository : IProductRepository
    {
        private readonly RestaurantContext _context;
        public ProductRepository(RestaurantContext context)
        {
            _context = context;
        }
        // Alle producten ophalen
        public async Task<List<Product>> GetAllAsync()
        {
            return await _context.Producten
                .Include(product => product.Categorie)
                .Include(product => product.PrijsProducten)
                .OrderBy(product => product.Naam)
                .ToListAsync();
        }

        // Alleen actieve producten ophalen
        public async Task<List<Product>> GetActiveAsync()
        {
            return await _context.Producten
                .Include(product => product.Categorie)
                .Include(product => product.PrijsProducten)
                .Where(product => product.Actief)
                .OrderBy(product => product.Naam)
                .ToListAsync();
        }

        // Eén product ophalen met categorie en prijzen
        public async Task<Product?> GetByIdAsync(int id)
        {
            return await _context.Producten
                .Include(product => product.Categorie)
                .Include(product => product.PrijsProducten)
                .FirstOrDefaultAsync(product => product.Id == id);
        }

        // De actuele prijs ophalen
        public async Task<decimal?> GetCurrentPriceAsync(int productId)
        {
            var vandaag = DateTime.Today;

            var huidigePrijs = await _context.PrijsProducten
                .Where(prijs =>
                    prijs.ProductId == productId &&
                    (
                        prijs.DatumVanaf == null ||
                        prijs.DatumVanaf <= vandaag
                    ))
                .OrderByDescending(prijs => prijs.DatumVanaf)
                .Select(prijs => (decimal?)prijs.Prijs)
                .FirstOrDefaultAsync();

            return huidigePrijs;
        }

        // Product toevoegen
        public async Task AddAsync(Product product)
        {
            _context.Producten.Add(product);

            await _context.SaveChangesAsync();
        }

        // Product wijzigen
        public async Task UpdateAsync(Product product)
        {
            _context.Producten.Update(product);

            await _context.SaveChangesAsync();
        }

        // Product verwijderen
        public async Task DeleteAsync(int id)
        {
            var product = await _context.Producten
                .FirstOrDefaultAsync(product => product.Id == id);

            if (product == null)
            {
                return;
            }

            _context.Producten.Remove(product);

            await _context.SaveChangesAsync();
        }

    }
}
