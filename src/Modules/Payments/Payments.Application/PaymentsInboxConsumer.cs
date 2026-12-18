using System.Text.Json;
using Dapper;
using MassTransit;
using Microsoft.Extensions.Logging;
using Npgsql;
using SharedKernel.IntegrationEvents;

namespace Payments.Application.PaymentsInboxConsumer;
public class PaymentsInboxConsumer<TMessage>(
            NpgsqlDataSource dataSource,
            ILogger<PaymentsInboxConsumer<TMessage>> logger) : IConsumer<TMessage> where TMessage : IntegrationEvent
{
    public async Task Consume(ConsumeContext<TMessage> context)
    {

        await using(var connection = await dataSource.OpenConnectionAsync(context.CancellationToken))
        {
            var sql = """
                        INSERT INTO "payments"."inbox_messages" ("Id", "Type", "Content", "OccuredOnTime")
                        VALUES (@MessageId, @MessageType, CAST(@MessageContent AS jsonb), @OccuredOn)
                        ON CONFLICT ("Id") DO NOTHING
                    """;
            
            var affectedRows = await connection.ExecuteAsync(
                sql, 
                new
                {
                    MessageId = context.Message.Id,
                    MessageType = context.Message.GetType().AssemblyQualifiedName,
                    MessageContent = JsonSerializer.Serialize(context.Message),
                    OccuredOn = DateTime.UtcNow
                });

            if(affectedRows == 0)
            {
                logger.LogWarning($"Duplicate message detected in Inbox. MessageId: {context.Message.Id}, MessageType: {context.Message.GetType().Name}",
                                  context.Message.Id,
                                  context.Message.GetType().Name);
                return;
            }
        }
    }
}