using GemeReserve.WebApi.Inbox;
using Identity.Infrastructure.Data;
using Payments.Infrastructure.Data;
using Reservations.Infrastructure.Data;

namespace GameReserve.WebApi.BackgroundServices;
public class InboxRetentionService(IServiceScopeFactory scopeFactory, ILogger<InboxRetentionService> logger) : BackgroundService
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

                var paymentsInbox = scope.ServiceProvider.GetRequiredService<InboxProcessor<PaymentsContext>>();
                var reservationsInbox = scope.ServiceProvider.GetRequiredService<InboxProcessor<ReservationsContext>>();

                await Task.WhenAll(
                    paymentsInbox.ExecuteRetentionAsync(stoppingToken),
                    reservationsInbox.ExecuteRetentionAsync(stoppingToken)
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
            logger.LogInformation("Inbox retention processed");
        }
    }
}