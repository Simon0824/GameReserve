using System.Text.Json;
using Dapper;
using GameReserve.WebApi.Extensions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SharedKernel.Domain.Abstractions;

namespace GameReserve.WebApi.Outbox;
public class OutboxProcessor<TContext>(TContext context, IServiceProvider serviceProvider, NpgsqlDataSource dataSource, WorkersId workerId) where TContext : DbContext
{
    private const int BatchSize = 10;
    private const int MaxRetries = 4;
    public async Task ExecuteEventProcessingAsync(CancellationToken cancellationToken)
    {
        IEnumerable<OutboxMessage> outboxMessages;

        var entityType = context.Model.FindEntityType(typeof(OutboxMessage)) 
                                            ?? throw new InvalidOperationException("OutboxMessage entity not found");

        var schema = entityType.GetSchema();

        var tableName = entityType.GetTableName()
                                    ?? throw new InvalidOperationException("OutboxMessages table not found");


        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken))
        {
            var sql = $"""
                       WITH locked_batch AS(
                       SELECT "Id" FROM "{schema}"."{tableName}"
                       WHERE "ProcessedOnTime" IS NULL 
                       AND ("LockedUntil" IS NULL OR "LockedUntil" < @Now)
                       AND ("NextRetry" IS NULL OR "NextRetry" <= @Now)
                       AND "RetryCount" <= @MaxRetry 
                       ORDER BY "OccuredOnTime"
                       LIMIT @BatchSize
                       FOR UPDATE SKIP LOCKED
                       )
                       UPDATE "{schema}"."{tableName}" target
                       SET "LockedBy" = @Worker,
                           "LockedUntil" = @LockedUntil
                       FROM locked_batch
                       WHERE target."Id" = locked_batch."Id"
                       RETURNING target.*;
                       """;

            var result = await connection.QueryAsync<OutboxMessage>(
                sql, 
                new {
                    BatchSize, 
                    Now = DateTime.UtcNow, 
                    Worker = workerId.WorkerId, 
                    LockedUntil = DateTime.UtcNow.AddMinutes(5), 
                    MaxRetry = MaxRetries
                    });
            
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
                    .Where(m => m.Id == message.Id &&
                                m.LockedBy == workerId.WorkerId)
                    .ExecuteUpdateAsync(m => m
                        .SetProperty(m => m.ProcessedOnTime, DateTime.UtcNow)
                        .SetProperty(m => m.Error, (string?)null)
                        .SetProperty(m => m.LockedBy, (Guid?)null)
                        .SetProperty(m => m.LockedUntil, (DateTime?)null)
                        .SetProperty(inbox => inbox.RetryCount, 0)
                        .SetProperty(inbox => inbox.NextRetry, (DateTime?)null),
                        cancellationToken);   
            }
            catch(Exception ex)
            {
                await context.Set<OutboxMessage>()
                                .Where(m => m.Id == message.Id &&
                                        m.LockedBy == workerId.WorkerId)
                                .ExecuteUpdateAsync(m => m
                                    .SetProperty(m => m.Error, ex.Message)
                                    .SetProperty(m => m.LockedBy, (Guid?)null)
                                    .SetProperty(m => m.LockedUntil, (DateTime?)null)
                                    .SetProperty(m => m.RetryCount, m => m.RetryCount + 1)
                                    .SetProperty(m => m.NextRetry, DateTime.UtcNow.AddSeconds(12)),
                                    cancellationToken);
            }
        }
    }

    public async Task ExecuteRetentionAsync(CancellationToken cancellationToken)
    {
        await context.Set<OutboxMessage>().Where(
                                            e => e.ProcessedOnTime != null 
                                            && (e.ProcessedOnTime <= DateTime.UtcNow.AddDays(-1)
                                            || e.OccuredOnTime <= DateTime.UtcNow.AddDays(-3)))
                                            .ExecuteDeleteAsync(cancellationToken);
    }
}