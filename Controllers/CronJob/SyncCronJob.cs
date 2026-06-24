using RaffleWebApi.Controllers.CronJob;
using RaffleWebApi.Models;
public class SyncCronJob : CronJobService
{
    private readonly ILogger<SyncCronJob> _logger;

    public SyncCronJob(IScheduleConfig<SyncCronJob> config, ILogger<SyncCronJob> logger)
        : base(config.CronExpression, config.TimeZoneInfo)
    {
        _logger = logger;
    }

    public override async Task DoWork()
    {
        try
        {
            _logger.LogInformation($"[SYNC] Starting sync at {DateTime.Now}");

            var syncService = new SyncService();
            syncService.SyncAll();

            _logger.LogInformation($"[SYNC] Completed at {DateTime.Now}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during sync job");
        }

        await Task.CompletedTask;
    }
}
