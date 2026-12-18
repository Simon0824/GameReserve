using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using GameReserve.WebApi.BackgroundServices;
using GameReserve.WebApi.DependencyInjection;
using GameReserve.WebApi.Exceptions;
using GameReserve.WebApi.Extensions;
using GameReserve.WebApi.Infrastructure.Messaging;
using GameReserve.WebApi.Middleware;
using GameReserve.WebApi.Outbox;
using Games.Infrastructure.Data;
using GemeReserve.WebApi.Inbox;
using Identity.Infrastructure.Data;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Payments.Application.PaymentsInboxConsumer;
using Payments.Infrastructure.Data;
using Reservations.Application.InboxConsumer;
using Reservations.Infrastructure.Data;
using SharedKernel.IntegrationEvents;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);
builder.Services.AddFluentValidationAutoValidation();

builder.Services.ConfigureHttpJsonOptions(options =>
{
   options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(
                        new JsonStringEnumConverter()
                    );
                }
                );

builder.Services.AddSwaggerExtension();

builder.Services.AddApiDI(builder.Configuration);

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "GameReserve";
});

builder.Services.AddMassTransit(busConfiguration =>
{
    busConfiguration.SetKebabCaseEndpointNameFormatter();

    busConfiguration.AddConsumer<ReservationsInboxConsumer<UserCreatedIntegrationEvent>>();
    busConfiguration.AddConsumer<ReservationsInboxConsumer<UserDeletedIntegrationEvent>>();
    busConfiguration.AddConsumer<ReservationsInboxConsumer<PaymentConfirmedIntegrationEvent>>();
    busConfiguration.AddConsumer<ReservationsInboxConsumer<PaymentFailedIntegrationEvent>>();

    busConfiguration.AddConsumer<PaymentsInboxConsumer<ReservationCreatedIntegrationEvent>>();

    busConfiguration.UsingRabbitMq((context, config) =>
    {
        config.Host("rabbitmq://rabbitmq", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });

        config.ReceiveEndpoint("reservationsInbox", e =>
        {
           e.InboxDelayedRedelivery();

            e.ConfigureConsumer<ReservationsInboxConsumer<UserCreatedIntegrationEvent>>(context);
            e.ConfigureConsumer<ReservationsInboxConsumer<UserDeletedIntegrationEvent>>(context);
            e.ConfigureConsumer<ReservationsInboxConsumer<PaymentConfirmedIntegrationEvent>>(context);
            e.ConfigureConsumer<ReservationsInboxConsumer<PaymentFailedIntegrationEvent>>(context);
        });
 
        config.ReceiveEndpoint("paymentsInbox", e =>
        {
            e.InboxDelayedRedelivery();

            e.ConfigureConsumer<PaymentsInboxConsumer<ReservationCreatedIntegrationEvent>>(context);
        });

        config.ConfigureEndpoints(context);
    });
});

builder.Services.AddProblemDetails(configuration =>
{   
    configuration.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions.Add("reqId", context.HttpContext.TraceIdentifier);
    };
});

builder.Services.AddNpgsqlDataSource(builder.Configuration.GetConnectionString("Default")!, dataSourceBuilder =>
{
    dataSourceBuilder.EnableDynamicJson();
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddScoped(typeof(OutboxProcessor<>));
builder.Services.AddScoped(typeof(InboxProcessor<>));
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSingleton<WorkersId>();

builder.Services.AddHostedService<AdminSeedingService>();
builder.Services.AddHostedService<OutboxRetentionService>();
builder.Services.AddHostedService<InboxRetentionService>();
builder.Services.AddHostedService<OutboxEventProcessService>();
builder.Services.AddHostedService<InboxBackgroundService>();
builder.Services.AddHostedService<SetExchangeRate>();

builder.Services.AddHealthChecks()
            .AddNpgSql(builder.Configuration.GetConnectionString("Default")!)
            .AddRedis(builder.Configuration.GetConnectionString("Redis")!)
            .AddDbContextCheck<IdentityContext>()
            .AddDbContextCheck<ReservationsContext>()
            .AddDbContextCheck<GamesContext>()
            .AddDbContextCheck<PaymentsContext>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, token) =>
    {
        if(context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = $"{TimeSpan.FromSeconds(retryAfter.TotalSeconds)}";

            ProblemDetailsFactory problemDetailsFactory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();

            ProblemDetails problemDetails = problemDetailsFactory.CreateProblemDetails(
                context.HttpContext,
                StatusCodes.Status429TooManyRequests,
                "Too many requests",
                detail: $"Too many requests. Please try again after {retryAfter.TotalSeconds} seconds."
            );

            await context.HttpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken: token);
        }
    };
    options.AddPolicy("per-user", httpContext =>
    {
        string? userId = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if(!string.IsNullOrEmpty(userId))
        {
            return RateLimitPartition.GetTokenBucketLimiter(
                userId, 
                _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 5,
                    TokensPerPeriod = 2,
                    ReplenishmentPeriod = TimeSpan.FromMinutes(1)
                });
        }

        return RateLimitPartition.GetFixedWindowLimiter(
            "anonymous",
             _ => new FixedWindowRateLimiterOptions
             {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1)
             });
    });
});

var app = builder.Build();

if(app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    await app.ApplyMigrationsAsync();
}
else
{
    app.UseHttpsRedirection();
}

app.MapGet("/health", async(HealthCheckService healthcheck) =>
{
    var check = await healthcheck.CheckHealthAsync(); 

    return check.Status == HealthStatus.Healthy 
                                ? Results.Ok(check) 
                                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
})
.WithTags("Health");

app.UseHostFiltering();

app.UseExceptionHandler();

app.UseRouting();

app.UseAuthentication();
app.UseCheckIsUserBanned();
app.UseAuthorization();

app.MapControllers();

app.UseRateLimiter();

app.Run();

public partial class Program {}