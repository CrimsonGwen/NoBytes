namespace Restaurant.Data.Repository
{
    public class ParameterRepository:IParameterRepository
    {
        private readonly RestaurantContext _context; // Replace with your actual DbContext class

        public ParameterRepository(RestaurantContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Parameter>> GetAllAsync()
            => await _context.Set<Parameter>().OrderBy(p => p.Id).ToListAsync();

        public async Task<Parameter?> GetByIdAsync(int id)
            => await _context.Set<Parameter>().FirstOrDefaultAsync(p => p.Id == id);

        public async Task<Parameter?> GetByNameAsync(string naam)
            => await _context.Set<Parameter>().FirstOrDefaultAsync(p => p.Naam == naam);

        public async Task AddAsync(Parameter parameter)
            => await _context.Set<Parameter>().AddAsync(parameter);

        public void Update(Parameter parameter)
            => _context.Set<Parameter>().Update(parameter);

        public void Delete(Parameter parameter)
            => _context.Set<Parameter>().Remove(parameter);
    }
}
