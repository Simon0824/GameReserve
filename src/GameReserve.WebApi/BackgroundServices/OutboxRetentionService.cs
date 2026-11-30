using GameReserve.WebApi.Outbox;
using Identity.Infrastructure.Data;
using Payments.Infrastructure.Data;
using Reservations.Infrastructure.Data;

namespace GameReserve.WebApi.BackgroundServices;
public class OutboxRetentionService(IServiceScopeFactory scopeFactory, ILogger<OutboxRetentionService> logger) : BackgroundService
{
    private const int Frequency = 60;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        try
        {
            while(!stoppingToken.IsCancellationRequested)
            {
                using var scope = scopeFactory.CreateAsyncScope();

                var identityOutbox = scope.ServiceProvider.GetRequiredService<OutboxProcessor<IdentityContext>>();
                var paymentsOutbox = scope.ServiceProvider.GetRequiredService<OutboxProcessor<PaymentsContext>>();
                var reservationsOutbox = scope.ServiceProvider.GetRequiredService<OutboxProcessor<ReservationsContext>>();

                await Task.WhenAll(
                    identityOutbox.ExecuteRetentionAsync(stoppingToken),
                    paymentsOutbox.ExecuteRetentionAsync(stoppingToken),
                    reservationsOutbox.ExecuteRetentionAsync(stoppingToken)
                );

                await Task.Delay(TimeSpan.FromMinutes(Frequency));
            }
        }
        catch(OperationCanceledException)
        {
            logger.LogInformation("Operation cancelled");
        }
        catch(Exception ex)
        {
            logger.LogError(ex, "An error occured");
        }
        finally
        {
            logger.LogInformation("Outbox retention processed");
        }
    }
}