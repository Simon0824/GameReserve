using System.Text.Json;
using Dapper;
using GameReserve.WebApi.Extensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SharedKernel.Domain.Abstractions;

namespace GemeReserve.WebApi.Inbox;
public class InboxProcessor<TContext>(TContext context, IServiceProvider serviceProvider, NpgsqlDataSource dataSource, WorkersId workerId) where TContext : DbContext
{
    private const int BatchSize = 10;
    private const int MaxRetries = 5;
    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        IEnumerable<InboxMessage> inboxMessages;

        var entityType = context.Model.FindEntityType(typeof(InboxMessage))
                                                    ?? throw new InvalidOperationException("InboxMessage entity not found");

        var schema = entityType.GetSchema();

        var tableName = entityType.GetTableName()
                                        ?? throw new InvalidOperationException("InboxMessages table not found");

        var now = DateTime.UtcNow;
        var lockedUntil = now.AddMinutes(5);

        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken))
        {
            var sql = $"""
                      WITH locked_batch AS(
                      SELECT "Id" FROM "{schema}"."{tableName}"
                      WHERE "ProcessedOnTime" IS NULL 
                      AND ("LockedUntil" IS NULL OR "LockedUntil" < @now) 
                      AND ("NextRetry" IS NULL OR "NextRetry" <= @now)
                      AND "RetryCount" <= @MaxRetry
                      ORDER BY "OccuredOnTime"
                      LIMIT @BatchSize
                      FOR UPDATE SKIP LOCKED
                      )
                      UPDATE "{schema}"."{tableName}" target
                      SET "LockedUntil" = @LockedUntil,
                          "LockedBy" = @Worker
                      FROM locked_batch
                      WHERE target."Id" = locked_batch."Id"
                      RETURNING target.*;
                    """;
            
            var result = await connection.QueryAsync<InboxMessage>(
                sql,
                new {BatchSize, Now = now, Worker = workerId.WorkerId, LockedUntil = lockedUntil, MaxRetry = MaxRetries}
            );

            inboxMessages = result.ToList();
        };

        if(inboxMessages is null)
            return;
        
        foreach(var inboxMessage in inboxMessages)
        {
            try
            {
                var messageType = Type.GetType(inboxMessage.Type) 
                                                    ?? throw new Exception("Cannot get message type");

                var deseralizedMessage = JsonSerializer.Deserialize(inboxMessage.Content, messageType) 
                                                    ?? throw new Exception("Cannot desrialize a message");

                using(var scope = serviceProvider.CreateAsyncScope())
                {
                    var scopedPublish = scope.ServiceProvider.GetRequiredService<IPublisher>();

                    await scopedPublish.Publish(deseralizedMessage, cancellationToken);
                }

                await context.Set<InboxMessage>()
                             .Where(i => i.Id == inboxMessage.Id)
                             .ExecuteUpdateAsync(i => i
                                    .SetProperty(inbox => inbox.ProcessedOnTime, DateTime.UtcNow)
                                    .SetProperty(inbox => inbox.Error, (string?)null)
                                    .SetProperty(inbox => inbox.LockedBy, (string?)null)
                                    .SetProperty(inbox => inbox.LockedUntil, (DateTime?)null),
                                    cancellationToken);

                await context.SaveChangesAsync(cancellationToken);
            }
            catch(Exception ex)
            {
                await context.Set<InboxMessage>()
                             .Where(m => m.Id == inboxMessage.Id)
                             .ExecuteUpdateAsync(m => m
                                 .SetProperty(p => p.Error, ex.Message)
                                 .SetProperty(p => p.RetryCount, p => p.RetryCount + 1)
                                 .SetProperty(p => p.NextRetry, now.AddSeconds(12) )
                                 .SetProperty(inbox => inbox.LockedBy, (string?)null)
                                 .SetProperty(inbox => inbox.LockedUntil, (DateTime?)null), 
                                 cancellationToken);
            }
        }
    }

    public async Task ExecuteRetentionAsync(CancellationToken cancellationToken)
    {
        await context.Set<InboxMessage>().Where(
                                            e => e.ProcessedOnTime != null 
                                            && (DateTime.UtcNow - e.ProcessedOnTime) > TimeSpan.FromDays(1))
                                            .ExecuteDeleteAsync(cancellationToken);
    }
}