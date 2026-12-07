using System.Text.Json;
using Reservations.Domain.Interfaces;
using Reservations.Infrastructure.Data;
using SharedKernel.Domain.Abstractions;

namespace Identity.Infrastructure.Repositories;
public class ReservationsOutboxRepository(ReservationsContext context) : IReservationsOutboxRepository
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