using PersonalAssistant.Core.MorningBriefs;
using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Api.Workers;

/// <summary>Checks Dublin schedules every minute, including once at startup.</summary>
public sealed class MorningBriefWorker(
    IServiceScopeFactory scopeFactory,
    UserDirectory users,
    TimeProvider clock,
    ILogger<MorningBriefWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
            do
            {
                // Every user: a time chosen in the chat is stored in the database, not in the settings.
                foreach (var (user, kind) in users.All.SelectMany(user => Enum.GetValues<BriefKind>().Select(kind => (user, kind))))
                {
                    try
                    {
                        await using var scope = scopeFactory.CreateAsyncScope();
                        var scheduler = scope.ServiceProvider.GetRequiredService<MorningBriefScheduler>();
                        var result = kind == BriefKind.Evening
                            ? await scheduler.RunEveningAsync(user, stoppingToken)
                            : await scheduler.RunAsync(user, stoppingToken);
                        if (result is MorningBriefResult.TextSent or MorningBriefResult.TemplateSent)
                            logger.LogInformation("{Kind} brief for {UserName}: {Result}", kind, user.Name, result);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (Exception exception)
                    {
                        logger.LogError(exception,
                            "{Kind} brief failed for {UserName}. If already stored, it will not be sent again automatically; inspect the stored brief and Meta logs",
                            kind, user.Name);
                    }
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }
}
