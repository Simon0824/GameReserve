using FluentAssertions;
using GameReserve.IntegrationTests.Infrastructure;
using GameReserve.WebApi.Outbox;
using Identity.Application.Commands;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel.Domain.Abstractions;
using SharedKernel.IntegrationEvents;

namespace GameReserve.IntegrationTests;
public class OutboxProcessTests : BaseIntegrationTests
{
    private IFailingPublish _publishEndpoint;
    protected readonly OutboxProcessor<IdentityContext> OutboxIdentityWorker;

    public OutboxProcessTests(IntegrationTestsWebFactory factory) : base(factory)
    {
        _publishEndpoint = _scope.ServiceProvider.GetRequiredService<IFailingPublish>();
        OutboxIdentityWorker = _scope.ServiceProvider.GetRequiredService<OutboxProcessor<IdentityContext>>();
    }

    public async Task<OutboxMessage?> GetMessage(CancellationToken cancellationToken)
                         => await IdentityContext.OutboxMessages
                                                 .AsNoTracking()
                                                 .FirstOrDefaultAsync(m =>
                                                                 m.Type.Contains(nameof(UserCreatedIntegrationEvent)),
                                                                 cancellationToken);

    [Fact]
    public async Task Outbox_InvalidEvent_Retry()
    {
        //Arrange
        await IdentityContext.OutboxMessages.ExecuteDeleteAsync();

        using var cts = new CancellationTokenSource();
        var cancellationToken = cts.Token;

        var predictedRetry = 1;

        _publishEndpoint.FailCounts = 3;

        await Sender.Send(new CreateUserCommand("FullName", "outboxworkertesting@integration.com", "Password123!"));

        await OutboxIdentityWorker.ExecuteEventProcessingAsync(CancellationToken.None);

        var outboxMessage = await GetMessage(cancellationToken);

        outboxMessage.Should().NotBeNull();

        outboxMessage!.RetryCount.Should().Be(predictedRetry);
        outboxMessage!.NextRetry.Should().BeAfter(DateTime.UtcNow);
        outboxMessage.Error.Should().NotBeNullOrEmpty();
        outboxMessage.LockedBy.Should().BeNull();
        outboxMessage.LockedUntil.Should().BeNull();

        while(_publishEndpoint.FailCounts >= _publishEndpoint.Attempts)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

            await OutboxIdentityWorker.ExecuteEventProcessingAsync(CancellationToken.None);

            predictedRetry++;

            outboxMessage = await GetMessage(cancellationToken);

            if(_publishEndpoint.Attempts < _publishEndpoint.FailCounts)
                outboxMessage!.RetryCount.Should().Be(predictedRetry);
        }

        outboxMessage = await GetMessage(cancellationToken);

        _publishEndpoint.Attempts.Should().Be(4);

        outboxMessage!.RetryCount.Should().Be(0);
        outboxMessage!.NextRetry.Should().BeNull();
        outboxMessage.Error.Should().BeNull();
        outboxMessage.LockedBy.Should().BeNull();
        outboxMessage.LockedUntil.Should().BeNull();
        outboxMessage.ProcessedOnTime.Should().NotBeNull();
        
    }
}