using SharedKernel.Domain.Primivites.DomainEvent;

namespace Identity.Domain.UserAggregate;
public record UserDeletedDomainEvent(Guid Id, Guid UserId) : DomainEvent(Id);