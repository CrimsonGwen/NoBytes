using Microsoft.Extensions.Options;
using Restaurant.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.ComponentModel.DataAnnotations;

namespace Restaurant.Services
{
    public class EmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> emailSettings,
            ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        public bool IsEmailGeldig(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            return new EmailAddressAttribute().IsValid(email)
                && MailboxAddress.TryParse(email, out _);
        }

        public async Task VerstuurEmailAsync(
            string ontvanger,
            string onderwerp,
            string bericht)
        {
            if (!IsEmailGeldig(ontvanger))
            {
                _logger.LogWarning(
                    "E-mail niet verstuurd: ongeldig e-mailadres.");

                throw new ArgumentException(
                    "Ongeldig e-mailadres.",
                    nameof(ontvanger));
            }

            if (string.IsNullOrWhiteSpace(onderwerp) ||
                string.IsNullOrWhiteSpace(bericht))
            {
                throw new ArgumentException(
                    "Het onderwerp en bericht zijn verplicht.");
            }

            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(
                _emailSettings.FromName,
                _emailSettings.FromEmail));

            email.To.Add(MailboxAddress.Parse(ontvanger));
            email.Subject = onderwerp;

            email.Body = new BodyBuilder
            {
                HtmlBody = bericht
            }.ToMessageBody();

            using var smtp = new SmtpClient();

            smtp.Timeout = 15000;

            try
            {
                await smtp.ConnectAsync(
                    _emailSettings.Host,
                    _emailSettings.Port,
                    SecureSocketOptions.StartTls);

                await smtp.AuthenticateAsync(
                    _emailSettings.Username,
                    _emailSettings.Password);

                await smtp.SendAsync(email);

                _logger.LogInformation(
                    "E-mail succesvol verzonden naar de SMTP-server.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Het versturen van de e-mail is mislukt.");

                throw;
            }
            finally
            {
                if (smtp.IsConnected)
                {
                    try
                    {
                        await smtp.DisconnectAsync(true);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(
                            ex,
                            "SMTP-verbinding kon niet netjes worden afgesloten.");
                    }
                }
            }
        }
    }
}