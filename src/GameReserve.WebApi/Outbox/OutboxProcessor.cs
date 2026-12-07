using System.Text.Json;
using Dapper;
using GameReserve.WebApi.Extensions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SharedKernel.Domain.Abstractions;

namespace GameReserve.WebApi.Outbox;
public class OutboxProcessor<TContext>(TContext context, IServiceProvider serviceProvider, NpgsqlDataSource dataSource) where TContext : DbContext
{
    private const int BatchSize = 10;
    public async Task ExecuteEventProcessingAsync(CancellationToken cancellationToken)
    {
        IEnumerable<OutboxMessage> outboxMessages;

        var entityType = context.Model.FindEntityType(typeof(OutboxMessage)) 
                                            ?? throw new InvalidOperationException("OutboxMessage entity not found");

        var schema = entityType.GetSchema();

        var tableName = entityType.GetTableName()
                                    ?? throw new InvalidOperationException("OutboxMessages table not found");

        var now = DateTime.UtcNow;
        var lockedUntil = now.AddMinutes(5);
        var workerId = new WorkersId().WorkerId;

        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken))
        {
            var sql = $"""
                       WITH locked_batch AS(
                       SELECT "Id" FROM "{schema}"."{tableName}"
                       WHERE "ProcessedOnTime" IS NULL AND ("LockedUntil" IS NULL OR "LockedUntil" < @Now)
                       ORDER BY "OccuredOnTime"
                       LIMIT @BatchSize
                       FOR UPDATE SKIP LOCKED
                       )
                       UPDATE "{schema}"."{tableName}" target
                       SET "LockedBy" = @WorkerId,
                           "LockedUntil" = @LockedUntil
                       FROM locked_batch
                       WHERE target."Id" = locked_batch."Id"
                       RETURNING target.*;
                       """;

            var result = await connection.QueryAsync<OutboxMessage>(
                sql, 
                new {BatchSize, Now = now, WorkerId = workerId, LockedUntil = lockedUntil});
            
            outboxMessages = result.ToList();
        }

        if(!outboxMessages.Any())
            return;

        foreach(var message in outboxMessages)
        {
            try
            {
                var messageType = Type.GetType(message.Type) ?? throw new Exception("Cannot get a message type");

                var deseralizedMessage = JsonSerializer.Deserialize(message.Content, messageType) ?? throw new Exception("Cannot deserialize message");     

                using(var scope = serviceProvider.CreateAsyncScope())
                {
                    var scopePublishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();
                    await scopePublishEndpoint.Publish(deseralizedMessage, messageType, cancellationToken);                        
                }

                await context.Set<OutboxMessage>()
                    .Where(m => m.Id == message.Id)
                    .ExecuteUpdateAsync(m => m
                        .SetProperty(m => m.ProcessedOnTime, DateTime.UtcNow)
                        .SetProperty(m => m.Error, (string?)null)
                        .SetProperty(m => m.LockedBy, (string?)null)
                        .SetProperty(m => m.LockedUntil, (DateTime?)null),
                        cancellationToken);
                
                await context.SaveChangesAsync();     
            }
            catch(Exception ex)
            {
                await context.Set<OutboxMessage>()
                                .Where(m => m.Id == message.Id)
                                .ExecuteUpdateAsync(m => 
                                m.SetProperty(m => m.Error, ex.Message)
                                 .SetProperty(m => m.LockedBy, (string?)null)
                                 .SetProperty(m => m.LockedUntil, (DateTime?)null),
                                 cancellationToken);
            }
        }
    }

    public async Task ExecuteRetentionAsync(CancellationToken cancellationToken)
    {
        await context.Set<OutboxMessage>().Where(
                                            e => e.ProcessedOnTime != null 
                                            && (DateTime.UtcNow - e.ProcessedOnTime) > TimeSpan.FromDays(1))
                                            .ExecuteDeleteAsync(cancellationToken);
    }
}