using GameReserve.WebApi.Outbox;
using Games.Infrastructure.Data;
using GemeReserve.WebApi.Inbox;
using Identity.Domain.UserAggregate;
using Identity.Infrastructure.Auth;
using Identity.Infrastructure.Data;
using MassTransit;
using MassTransit.Testing;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reservations.Infrastructure.Data;

namespace GameReserve.IntegrationTests.Infrastructure;
public class BaseIntegrationTests : IClassFixture<IntegrationTestsWebFactory>, IAsyncLifetime
{
    protected readonly IServiceScope _scope;
    protected readonly IdentityContext IdentityContext;
    protected readonly ReservationsContext ReservationsContext;
    protected readonly GamesContext GamesContext;
    protected readonly IConfiguration Configuration;
    protected readonly ITestHarness TestHarness;
    protected readonly OutboxProcessor<IdentityContext> OutboxIdentityWorker;
    protected readonly InboxProcessor<ReservationsContext> InboxReservationsWorker;
    protected readonly HttpClient Client;
    protected readonly ISender Sender;
    protected readonly IPublishEndpoint PublishEndpoint;
    protected readonly UserManager<User> UserManager;
    private TestDataSeeder DataSeeder;

    public BaseIntegrationTests(IntegrationTestsWebFactory factory)
    {
        _scope = factory.Services.CreateAsyncScope();

        IdentityContext = _scope.ServiceProvider.GetRequiredService<IdentityContext>();
        ReservationsContext = _scope.ServiceProvider.GetRequiredService<ReservationsContext>();
        GamesContext = _scope.ServiceProvider.GetRequiredService<GamesContext>();
        UserManager = _scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();

        TestHarness = _scope.ServiceProvider.GetRequiredService<ITestHarness>();

        OutboxIdentityWorker = _scope.ServiceProvider.GetRequiredService<OutboxProcessor<IdentityContext>>();

        InboxReservationsWorker = _scope.ServiceProvider.GetRequiredService<InboxProcessor<ReservationsContext>>();

        TestHarness = factory.Services.GetTestHarness();

        Client = factory.CreateClient(new WebApplicationFactoryClientOptions()
        {
            BaseAddress = new Uri("http://localhost:5110")
        });

        PublishEndpoint = _scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        Configuration = _scope.ServiceProvider.GetRequiredService<IConfiguration>();

        DataSeeder = new TestDataSeeder(UserManager, IdentityContext, GamesContext, ReservationsContext);
    }

    public Task InitializeAsync()
    {
        return DataSeeder.SeedAsync();
    }

    public Task DisposeAsync()
    {
       return Task.CompletedTask;
    }
}