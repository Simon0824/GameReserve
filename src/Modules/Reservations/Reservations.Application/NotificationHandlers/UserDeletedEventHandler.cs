using MediatR;
using Microsoft.Extensions.Logging;
using Reservations.Domain.Interfaces;
using Reservations.Domain.Primitives;
using SharedKernel.IntegrationEvents;

namespace Reservations.Application.EventHandlers;
public class UserDeletedEventHandler(
ILogger<UserCreatedEventHandler> logger, 
IReservationsRepository reservationsRepository,
IUnitOfWork unitOfWork) : INotificationHandler<UserDeletedIntegrationEvent>
{
    public async Task Handle(UserDeletedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationName = notification.GetType().Name;
        
        logger.LogInformation($"Consuming {notificationName} event");

        var userId = new UserId(notification.UserId);
        
        await reservationsRepository.DeleteReservationProfile(userId, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation($"{notificationName} consumed succesfully!");
    }
}