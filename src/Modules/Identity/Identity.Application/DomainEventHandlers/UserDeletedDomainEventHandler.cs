using Identity.Domain.Interfaces;
using Identity.Domain.UserAggregate;
using MassTransit.Internals;
using MediatR;
using Microsoft.Extensions.Logging;
using SharedKernel.IntegrationEvents;

namespace Identity.Application.DomainEventHandlers;
public class UserDeletedDomainEventHandler : INotificationHandler<UserDeletedDomainEvent>
{
    private readonly IIdentityOutboxRepository _outboxRepository;
    private readonly ILogger<UserDeletedDomainEventHandler> _logger;

    public UserDeletedDomainEventHandler(IIdentityOutboxRepository outboxRepository, ILogger<UserDeletedDomainEventHandler> logger)
    {
        _outboxRepository = outboxRepository;
        _logger = logger;
    }

    public async Task Handle(UserDeletedDomainEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation($"Sending a {notification.GetType().Name}");

            _outboxRepository.InsertOutboxMessage(new UserDeletedIntegrationEvent(notification.UserId));

            _logger.LogInformation($"{notification.GetType().Name} successfully sended");
        }
        catch(Exception ex)
        {
            _logger.LogError(ex, $"Cannot send a {notification.GetType().Name}");
        }
    }
}