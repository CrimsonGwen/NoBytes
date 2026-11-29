namespace Restaurant.Data.Repository
{
    public class BestellingRepository : IBestellingRepository
    {
        private readonly RestaurantContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly Product _product;
        private readonly Reservatie _reservatie;

        public BestellingRepository(RestaurantContext context, IHttpContextAccessor httpContextAccessor,
            UserManager<IdentityUser> userManager, Product product, Reservatie reservatie)
        {
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
            _product = product;
            _reservatie = reservatie;
        }

        public void Add(Bestelling bestelling)
        {
            bestelling.TijdstipBestelling = DateTime.Now;
            _context.Bestellingen.Add(bestelling);
            var producten = _context.Producten.FirstOrDefault(p => p.Id == bestelling.ProductId);
            foreach (var product in producten)
            {
                _context.Entry(product).State = EntityState.Unchanged;
            }
        }
        public async Task<List<Bestelling>> GetAllAsync()
        {
            return await _context.Bestellingen.OrderBy(b => b.Id).ToListAsync();
        }
    }
}
