using System.Text.Json;
using Dapper;
using MassTransit;
using Microsoft.Extensions.Logging;
using Npgsql;
using Reservations.Domain.Interfaces;
using SharedKernel.IntegrationEvents;

namespace Reservations.Application.InboxConsumer;
public class ReservationsInboxConsumer<TMessage>(NpgsqlDataSource dataSource, ILogger<ReservationsInboxConsumer<TMessage>> logger) : IConsumer<TMessage> where TMessage : IntegrationEvent
{
    public async Task Consume(ConsumeContext<TMessage> context)
    {
        await using (var connection = await dataSource.OpenConnectionAsync(context.CancellationToken))
        {
            var sql = $"""
                        INSERT INTO "reservations"."inbox_messages" ("Id", "Type", "Content", "OccuredOnTime")
                        VALUES (@MessageId, @MessageType, CAST(@MessageContent AS jsonb), @OccuredOn)
                        ON CONFLICT ("Id") DO NOTHING
                    """;
            
            var affectedRows = await connection.ExecuteAsync(
                sql,
                new {
                    MessageId = context.Message.Id,
                    MessageType = context.Message.GetType().AssemblyQualifiedName,
                    MessageContent = JsonSerializer.Serialize(context.Message),
                    OccuredOn = DateTime.UtcNow
                    });
            
            if(affectedRows == 0)
            {
                logger.LogWarning("Duplicate message detected in Inbox. MessageId: {MessageId}, MessageType: {MessageType}",
                                  context.Message.Id,
                                  context.Message.GetType().Name);
                return;
            }
        };
    }
}