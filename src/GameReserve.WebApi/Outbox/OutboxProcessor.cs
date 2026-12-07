using System.Text.Json;
using Dapper;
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
        IEnumerable<OutboxMessage> messages;

        var entityType = context.Model.FindEntityType(typeof(OutboxMessage)) 
                                            ?? throw new InvalidOperationException("OutboxMessage entity not found");
;

        var schema = entityType.GetSchema();

        var tableName = entityType.GetTableName()
                                    ?? throw new InvalidOperationException("OutboxMessages table not found");

        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken))
        await using (var transaction = await connection.BeginTransactionAsync(cancellationToken))
        {
            messages = await connection.QueryAsync<OutboxMessage>(
                    $"""
                    SELECT *
                    FROM "{schema}"."{tableName}"
                    WHERE "ProcessedOnTime" IS NULL
                    ORDER BY "OccuredOnTime"
                    LIMIT @BatchSize
                    FOR UPDATE SKIP LOCKED
                    """,
                    new { BatchSize },
                    transaction: transaction
            );

            await transaction.CommitAsync(cancellationToken);
        }

        if (!messages.Any())
                return;
        /*var messages = await context.Set<OutboxMessage>()
                                .Where(m => m.ProcessedOnTime == null)
                                .OrderBy(m => m.OccuredOnTime)
                                .Take(BatchSize)
                                .ToListAsync();*/

        foreach(var message in messages)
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
                        .SetProperty(m => m.Error, (string?)null),
                        cancellationToken);
                
                await context.SaveChangesAsync();     
            }
            catch(Exception ex)
            {
                await context.Set<OutboxMessage>()
                                .Where(m => m.Id == message.Id)
                                .ExecuteUpdateAsync(m => 
                                m.SetProperty(m => m.Error, ex.Message), cancellationToken);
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