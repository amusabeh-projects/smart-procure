using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartProcure.Application.Abstractions;

namespace SmartProcure.Infrastructure.Registration;

/// <summary>Once a day: suspends trial organizations whose sign-up was never confirmed within 7 days.</summary>
public sealed class UnconfirmedSignupWorker(IServiceScopeFactory scopes, ILogger<UnconfirmedSignupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetPlatformScope();
                var suspended = await scope.ServiceProvider.GetRequiredService<IRegistrationService>().SuspendUnconfirmedAsync(stoppingToken);
                if (suspended > 0)
                {
                    logger.LogInformation("Suspended {Count} unconfirmed trial organizations.", suspended);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The unconfirmed sign-up sweep failed; it runs again tomorrow.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false) is true);
    }
}
