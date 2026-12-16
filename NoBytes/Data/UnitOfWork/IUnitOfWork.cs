using Microsoft.EntityFrameworkCore.Storage;

namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        // Generic Repositories
        IGenericRepository<CustomUser> CustomUserRepository { get; }
        IGenericRepository<Land> LandenRepository { get; }
        IGenericRepository<Reservatie> ReservatieRepository { get; }
        IGenericRepository<Tafel> TafelRepository { get; }
        //Custom repositories
        IGenericRepository<Mail> MailRepository { get; }
        IGenericRepository<EmailCampaign> EmailCampaignRepository { get; }

        // Custom repositories
        ITafelRepository CustomTafelRepository { get; }
        IProductRepository ProductRepository { get; }
        IParameterRepository ParameterRepository { get; }

        Task SaveChangesAsync();
        Task<IDbContextTransaction> BeginTransactionAsync();
    }
}