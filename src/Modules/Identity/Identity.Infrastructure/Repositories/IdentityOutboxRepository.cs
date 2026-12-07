using System.Text.Json;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using SharedKernel.Domain.Abstractions;

namespace Identity.Infrastructure.Repositories;
public class IdentityOutboxRepository(IdentityContext context) : IIdentityOutboxRepository
{
    public void InsertOutboxMessage<T>(T message) where T : notnull
    {
        string jsonString = JsonSerializer.Serialize(message);

        var outboxMessage =  new OutboxMessage()
        {
            Id = Guid.CreateVersion7(),
            Type = message.GetType().AssemblyQualifiedName!,
            Content = jsonString,
            OccuredOnTime = DateTime.UtcNow
        };

        context.OutboxMessages.Add(outboxMessage);
    }
}