namespace Restaurant.Data.Repository
{
    public interface IParameterRepository
    {
        Task<IEnumerable<Parameter>> GetAllAsync();
        Task<Parameter?> GetByIdAsync(int id);
        Task<Parameter?> GetByNameAsync(string naam);
        Task AddAsync(Parameter parameter);
        void Update(Parameter parameter);
        void Delete(Parameter parameter);
    }
}
