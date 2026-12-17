using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Microsoft.EntityFrameworkCore;
using Identity.Infrastructure.Data;
using Reservations.Infrastructure.Data;
using Games.Infrastructure.Data;
using Payments.Infrastructure.Data;
using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.Redis;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Reservations.Application.InboxConsumer;
using Payments.Application.PaymentsInboxConsumer;
using SharedKernel.IntegrationEvents;
using Identity.Application.IdentityAppliactionMarker;
using Reservations.Application;
using Payments.Application;
using MediatR;
using Identity.Infrastructure.Behaviors;
using Reservations.Infrastructure.Behaviors;
using Payments.Infrastructure.Behaviors;

namespace GameReserve.IntegrationTests.Infrastructure;
public class IntegrationTestsWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:alpine").Build();

    private readonly RabbitMqContainer _rabbitMq = 
                                        new RabbitMqBuilder("rabbitmq:3-management")
                                        .WithUsername("guest")
                                        .WithPassword("guest")
                                        .Build();
    private readonly PostgreSqlContainer _postgreSql = 
                                        new PostgreSqlBuilder("postgres:latest")
                                        .WithDatabase("gamereserve_db")
                                        .WithUsername("postgres")
                                        .WithPassword("postgres")
                                        .Build();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Admin:Email"] = "admin@example.com",
                ["Admin:Password"] = "TestPassword123!",
                ["Admin:FullName"]= "Admin",
                ["Jwt:SecretKey"]= "fcbbdbaf69a823c325b7a65ba609759b7d50137582c6ac8f76ee59d3029de72a",
                ["Jwt:Issuer"]= "JwtIssuer",
                ["Jwt:Audience"]= "JwtAudience"
            });
        });

        builder.ConfigureTestServices(services =>
        {
           var massTransitDescript = services.Where(s => s.ServiceType.FullName?.StartsWith("MassTransit") == true).ToList(); 

           foreach(var descriptor in massTransitDescript)
            {
                services.Remove(descriptor);
            }

            var rabbitMqDescript = services.SingleOrDefault(s => s.ServiceType.FullName?.StartsWith("RabbitMq") == true);

            if(rabbitMqDescript is not null)
            {
                services.Remove(rabbitMqDescript);
            } 

            var identityDescriptor = services.SingleOrDefault(s => s.ServiceType == typeof(DbContextOptions<IdentityContext>));

            if(identityDescriptor is not null)
            {
                services.Remove(identityDescriptor);
            }

            var reservationsDescriptor = services.SingleOrDefault(s => s.ServiceType == typeof(DbContextOptions<ReservationsContext>));

            if(reservationsDescriptor is not null)
            {
                services.Remove(reservationsDescriptor);
            }

            var gamesDescriptor = services.SingleOrDefault(s => s.ServiceType == typeof(DbContextOptions<GamesContext>));

            if(gamesDescriptor is not null)
            {
                services.Remove(gamesDescriptor);
            }

            var paymentsDescriptor = services.SingleOrDefault(s => s.ServiceType == typeof(DbContextOptions<PaymentsContext>));

            if(paymentsDescriptor is not null)
            {
                services.Remove(paymentsDescriptor);
            }

            services.RemoveAll(typeof(IDistributedCache));

            services.RemoveAll(typeof(IConnectionMultiplexer));

            services.RemoveAll(typeof(IPublisher));

            var mediatrDescript = services.Where(x => x.ServiceType.FullName?.Contains("MediatR") == true).ToList();

            foreach(var descriptor in mediatrDescript)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<IdentityContext>(options =>
            {
                options.UseNpgsql(_postgreSql.GetConnectionString());
            });

            services.AddDbContext<ReservationsContext>(options =>
            {
                options.UseNpgsql(_postgreSql.GetConnectionString());
            });

            services.AddDbContext<PaymentsContext>(options =>
            {
                options.UseNpgsql(_postgreSql.GetConnectionString());
            });

            services.AddDbContext<GamesContext>(options =>
            {
                options.UseNpgsql(_postgreSql.GetConnectionString());
            });


            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = _redis.GetConnectionString();
                options.InstanceName = "GameReserve";
            });

            services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(new ConfigurationOptions()
            {
                EndPoints = {_redis.GetConnectionString()},
                AbortOnConnectFail = false
            }));

            services.AddMassTransitTestHarness(x =>
            {

                x.SetKebabCaseEndpointNameFormatter();

                x.AddConsumer<ReservationsInboxConsumer<UserCreatedIntegrationEvent>>();
                x.AddConsumer<ReservationsInboxConsumer<UserDeletedIntegrationEvent>>();
                x.AddConsumer<ReservationsInboxConsumer<PaymentConfirmedIntegrationEvent>>();
                x.AddConsumer<ReservationsInboxConsumer<PaymentFailedIntegrationEvent>>();

                x.AddConsumer<PaymentsInboxConsumer<ReservationCreatedIntegrationEvent>>();
                
                x.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(
                        _rabbitMq.Hostname, 
                        _rabbitMq.GetMappedPublicPort(5672), 
                        "/", 
                        h =>
                        {
                            h.Username("guest");
                            h.Password("guest");
                        });

                    cfg.ConfigureEndpoints(context);
                });
            });

            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssemblies(
                                typeof(IdentityApplicationMarker).Assembly,
                                typeof(ReservationsApplicationMarker).Assembly,
                                typeof(PaymentsApplicationMarker).Assembly);
            });

            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(IdentityTransactionalBehavior<,>));
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ReservationsTransactionalBehavior<,>));
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(PaymentsTransactionalBehavior<,>));
  
            services.Decorate<IPublishEndpoint, FailingPublishEndpoint>();

            services.AddScoped(sp => (IFailingPublish)sp.GetRequiredService<IPublishEndpoint>());
        });
    }
    public async Task InitializeAsync()
    {
        await Task.WhenAll(
            _postgreSql.StartAsync(),
            _rabbitMq.StartAsync(),
            _redis.StartAsync()
        );

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Default", _postgreSql.GetConnectionString());
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Redis", _redis.GetConnectionString());


        using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<ReservationsContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<PaymentsContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<GamesContext>().Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();

        await Task.WhenAll(
            _postgreSql.StopAsync(),
            _rabbitMq.StopAsync(),
            _redis.StopAsync()
        );

        Environment.SetEnvironmentVariable("ConnectionStrings__Default", null);
        Environment.SetEnvironmentVariable("ConnectionStrings__Redis", null);
    }
}