using Microsoft.EntityFrameworkCore.Storage;

namespace Restaurant.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly RestaurantContext _context;

        private IGenericRepository<CustomUser>? customUserRepository;
        private IGenericRepository<Land>? landenRepository;
        private IGenericRepository<Reservatie>? reservatieRepository;
        private IGenericRepository<Tafel>? tafelRepository;
        private IGenericRepository<Product>? productRepository;
        private IGenericRepository<Mail>? mailRepository;
        
        private ITafelRepository? customTafelRepository;

        public UnitOfWork(RestaurantContext context)
        {
            _context = context;
        }

        public IGenericRepository<CustomUser> CustomUserRepository
        {
            get
            {
                if (customUserRepository == null)
                    customUserRepository =
                        new GenericRepository<CustomUser>(_context);

                return customUserRepository;
            }
        }

        public IGenericRepository<Land> LandenRepository
        {
            get
            {
                if (landenRepository == null)
                    landenRepository =
                        new GenericRepository<Land>(_context);

                return landenRepository;
            }
        }

        public IGenericRepository<Reservatie> ReservatieRepository
        {
            get
            {
                if (reservatieRepository == null)
                    reservatieRepository =
                        new GenericRepository<Reservatie>(_context);

                return reservatieRepository;
            }
        }

        public IGenericRepository<Tafel> TafelRepository
        {
            get
            {
                if (tafelRepository == null)
                    tafelRepository =
                        new GenericRepository<Tafel>(_context);

                return tafelRepository;
            }
        }

        public IGenericRepository<Mail> MailRepository
        {
            get
            {
                if (mailRepository == null)
                    mailRepository =
                        new GenericRepository<Mail>(_context);

                return mailRepository;
            }
        }

        public ITafelRepository CustomTafelRepository
        {
            get
            {
                if (customTafelRepository == null)
                    customTafelRepository =
                        new TafelRepository(_context);

                return customTafelRepository;
            }
        }

        public IGenericRepository<Product> ProductRepository
        {
            get
            {
                if (this.productRepository == null)
                    this.productRepository = new GenericRepository<Product>(_context);
                return productRepository;
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return _context.Database.BeginTransactionAsync();
        }
    }
}