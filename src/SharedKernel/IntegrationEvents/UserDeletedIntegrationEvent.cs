namespace SharedKernel.IntegrationEvents;
public record UserDeletedIntegrationEvent(Guid UserId) : IntegrationEvent(Guid.CreateVersion7());