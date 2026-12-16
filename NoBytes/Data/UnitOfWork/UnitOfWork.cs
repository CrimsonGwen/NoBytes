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
        private IGenericRepository<Mail>? mailRepository;
        private IGenericRepository<EmailCampaign>? emailCampaignRepository;
        
        private ITafelRepository? customTafelRepository;
        private IProductRepository? productRepository;
        private IParameterRepository? parameterRepository;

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

        public IGenericRepository<EmailCampaign> EmailCampaignRepository =>
            emailCampaignRepository ??= new GenericRepository<EmailCampaign>(_context);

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

        public IProductRepository ProductRepository
        {
            get
            {
                if (productRepository == null)
                    productRepository = new ProductRepository(_context);

                return productRepository;
            }
        }

        public IParameterRepository ParameterRepository
        {
            get
            {
                if (parameterRepository == null)
                    parameterRepository = new ParameterRepository(_context);

                return parameterRepository;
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