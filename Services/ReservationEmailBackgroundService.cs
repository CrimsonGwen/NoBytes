namespace Restaurant.Services
{
    public class ReservationEmailBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReservationEmailBackgroundService> _logger;

        public ReservationEmailBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<ReservationEmailBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(
                TimeSpan.FromMinutes(5));

            do
            {
                try
                {
                    List<int> reservatieIds;

                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var unitOfWork = scope.ServiceProvider
                            .GetRequiredService<IUnitOfWork>();

                        var vandaag = DateTime.Today;
                        var volgendeWeek = vandaag.AddDays(7);

                        var reservaties = await unitOfWork
                            .ReservatieRepository.Find(
                                r => r.WelkomstmailVerstuurdOp == null
                                    && r.Datum >= vandaag
                                    && r.Datum <= volgendeWeek,
                                r => r.CustomUser);

                        reservatieIds = reservaties
                            .Where(r => r.CustomUser != null
                                && r.CustomUser.Actief)
                            .Select(r => r.Id)
                            .ToList();
                    }

                    foreach (var id in reservatieIds)
                    {
                        if (stoppingToken.IsCancellationRequested)
                            break;

                        using var scope =
                            _scopeFactory.CreateScope();

                        var reservationEmailService =
                            scope.ServiceProvider
                                .GetRequiredService
                                    <ReservationEmailService>();

                        await reservationEmailService
                            .VerstuurWelkomstmailAsync(id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Fout bij het controleren van reservatiemails.");
                }

            } while (await timer.WaitForNextTickAsync(
                stoppingToken));
        }
    }
}