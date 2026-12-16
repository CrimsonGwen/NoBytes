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
        IGenericRepository<Mail> MailRepository { get; }
        IGenericRepository<EmailCampaign> EmailCampaignRepository { get; }

        // Custom repositories
        ITafelRepository CustomTafelRepository { get; }

        Task SaveChangesAsync();
        Task<IDbContextTransaction> BeginTransactionAsync();
    }
}