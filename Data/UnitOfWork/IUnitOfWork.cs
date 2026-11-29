

namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        //Generic Repositories
        IGenericRepository<CustomUser> CustomUserRepository { get; }
        IGenericRepository<Land> LandenRepository { get; }
        IGenericRepository<Reservatie> ReservatieRepository { get; }
        IGenericRepository<Tafel> TafelRepository { get; }
        //IGenericRepository<Product> ProductRepository { get; }
        //Custom repositories
        ITafelRepository CustomTafelRepository { get; }
        //IProductRepository CustomProductRepository { get; }

        public Task SaveChangesAsync();
    }
}
