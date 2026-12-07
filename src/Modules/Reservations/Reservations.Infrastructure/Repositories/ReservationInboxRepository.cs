using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reservations.Domain.Interfaces;
using Reservations.Infrastructure.Data;
using SharedKernel.Domain.Abstractions;

namespace Reservations.Infrastructure.Repositories;
public class ReservationInboxRepository(ReservationsContext context) : IReservationsInboxRepository
{
    public async Task AddInboxMessage<T>(T message, Guid messageId, CancellationToken cancellationToken) where T : notnull
    {
        var serializedJson = JsonSerializer.Serialize(message);

        var inboxMessage = new InboxMessage(
            messageId,
            message.GetType().AssemblyQualifiedName!,
            serializedJson,
            DateTime.UtcNow
        );

        context.InboxMessages.Add(inboxMessage);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> FindDuplicate(Guid inboxId)
    {
        return await context.InboxMessages.AnyAsync(m => m.Id == inboxId);
    }
}