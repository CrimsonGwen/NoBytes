namespace Restaurant.Services
{
    public interface IEmailService
    {
        bool IsEmailGeldig(string? email);
        Task VerstuurEmailAsync(string to, string subject, string htmlBody);
    }
}
