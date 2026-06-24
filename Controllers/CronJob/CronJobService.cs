using Cronos;

public abstract class CronJobService : IHostedService, IDisposable
{
    private System.Timers.Timer _timer;
    private readonly CronExpression _expression;
    private readonly TimeZoneInfo _timeZoneInfo;

    protected CronJobService(string cronExpression, TimeZoneInfo timeZoneInfo)
    {
        _expression = CronExpression.Parse(cronExpression);
        _timeZoneInfo = timeZoneInfo;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        ScheduleJob();
        return Task.CompletedTask;
    }

    private void ScheduleJob()
    {
        var next = _expression.GetNextOccurrence(DateTimeOffset.Now, _timeZoneInfo);
        if (next.HasValue)
        {
            var delay = next.Value - DateTimeOffset.Now;
            _timer = new System.Timers.Timer(delay.TotalMilliseconds);
            _timer.Elapsed += async (s, e) =>
            {
                _timer.Dispose();
                _timer = null;

                await DoWork();

                ScheduleJob(); // reschedule
            };
            _timer.Start();
        }
    }

    public abstract Task DoWork();

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer?.Stop();
        return Task.CompletedTask;
    }

    public void Dispose() => _timer?.Dispose();
}
