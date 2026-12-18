using GameReserve.IntegrationTests.Infrastructure;
using Identity.Application.Commands;
using FluentAssertions;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using Identity.Domain.Entities;
using Identity.Domain.UserAggregate;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using Identity.Application.DTOs;
using System.Net.Http.Json;
using System.Net;
using Identity.Domain.Interfaces;
using Reservations.Domain.Primitives;
using SharedKernel.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using MediatR;
using GameReserve.WebApi.Outbox;
using Identity.Infrastructure.Data;

namespace GameReserve.IntegrationTests.Tests;
public class IdentityTests : BaseIntegrationTests
{
    protected readonly OutboxProcessor<IdentityContext> OutboxIdentityWorker;

    public IdentityTests(IntegrationTestsWebFactory factory) : base(factory)
    {
        OutboxIdentityWorker = _scope.ServiceProvider.GetRequiredService<OutboxProcessor<IdentityContext>>();
    }

    [Fact]
    public async Task Create_ShouldAdd_UserToDatabase()
    {
        //Arrange
        var command = new CreateUserCommand("FullName", "test3@email.com", "Password123!");

        //Act
        await Sender.Send(command);

        //Assert
        var user = await UserManager.FindByEmailAsync(command.Email);
        user.Should().NotBeNull();
    }

    [Fact]
    public async Task Login_Should_ReturnValidToken()
    {
        //Arrange
        string email = "tesadrgret@email.com";
        string password = "Password123!";

        var handler = new JwtSecurityTokenHandler();

        var user = await Sender.Send(new CreateUserCommand("FullName", email, password));
        var loginResult = await Sender.Send(new LoginUserCommand(email, password));

        //Act
        var validate = handler.ValidateToken(loginResult.Value?.Token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = Configuration["Jwt:Issuer"],

            ValidateAudience = true,
            ValidAudience = Configuration["Jwt:Audience"],

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(Configuration["Jwt:SecretKey"]!)),

            ClockSkew = TimeSpan.Zero
        }, out var validatedToken);

        //Assert

        loginResult.IsSucceeded.Should().BeTrue();
        user.IsSucceeded.Should().BeTrue();

        var refreshToken = loginResult.Value!.RefreshToken;
        var userId = user.Value!.Id;

        var tokens = IdentityContext.refreshTokens
            .ToList();

        validate.Identity!.IsAuthenticated.Should().BeTrue();
        validatedToken.Should().BeOfType<JwtSecurityToken>();

        validate.FindFirst(ClaimTypes.Email)!.Value.Should().Be(email);

        IdentityContext.refreshTokens.Any(r => 
                                            r.Token == refreshToken
                                            && r.UserId == userId).Should().BeTrue();
    }

    [Fact]
    public async Task RefreshToken_ValidToken_Should_BeRotated()
    {
        //Arrange
        var tokenProvider = _scope.ServiceProvider.GetRequiredService<ITokenProvider>();

        await Sender.Send(new CreateUserCommand("FullName", "teadrfhgdt@email.com", "Password123!"));

        var user = await IdentityContext.Users.FirstAsync(u => u.Email == "teadrfhgdt@email.com");

        var token = tokenProvider.GenerateRefreshToken();
        var revokedToken = RefreshToken.CreateRefreshToken(user.Id, token, user);

        IdentityContext.refreshTokens.Add(revokedToken);

        await IdentityContext.SaveChangesAsync();


        //Act
        var revokedResult = await Sender.Send(new LoginWithRefreshTokenCommand(revokedToken.Token));


        //Assert
        revokedResult.IsSucceeded.Should().BeTrue();

        IdentityContext.ChangeTracker.Clear();

        var tokens = await IdentityContext.refreshTokens
                                            .Where(r => r.UserId == user.Id)
                                            .ToListAsync();

        tokens.Should().HaveCount(2);

        var oldToken = tokens.Single(r => r.Token == revokedToken.Token);

        var newToken = tokens.Single(r => r.Token == revokedResult.Value!.RefreshToken);

        oldToken.ExpiresOnUtc.Should().BeBefore(DateTime.UtcNow);
        newToken.ExpiresOnUtc.Should().BeAfter(DateTime.UtcNow);

        newToken.Token.Should().Be(revokedResult.Value!.RefreshToken);
    }

    [Fact]
    public async Task AuthenticatedEndpoint_InvalidToken_Should_Return401()
    {
        //Arrange
        var user = User.Create("FullName", "test@email.com");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/Identity/{user.Id}/ban");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-access-token");

        //Act
        var result = await Client.SendAsync(request);

        //Assert
        result.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreatedUser_Should_HaveHisProfile()
    {
        //Arrange
        var profileCount = await ReservationsContext.ReservationProfiles
                                                    .AsNoTracking()
                                                    .CountAsync();
        var email = "testemailuser@test.com";
        var password = "Password123!";
        var content = new CreateUserDTO{FullName = "FullName", Email = email, Password = password};

        var publisher = _scope.ServiceProvider.GetRequiredService<IPublisher>();

        using var cts = new CancellationTokenSource();

        var cancellationToken = cts.Token;


        //Act
        var response = await Client.PostAsJsonAsync("/api/Identity", content);

        var responseResult = await response.Content.ReadFromJsonAsync<CreateUserResultDTO>();

        await OutboxIdentityWorker.ExecuteEventProcessingAsync(cancellationToken);


        //Assert

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var parsedId = new UserId(Guid.Parse(responseResult!.Id));  

        profileCount = await ReservationsContext.ReservationProfiles
                                                            .AsNoTracking()
                                                            .CountAsync();

        var consumed = await TestHarness.Consumed.Any<UserCreatedIntegrationEvent>();

        consumed.Should().BeTrue();

        var message = await ReservationsContext.InboxMessages
                 .AsNoTracking()
                 .FirstOrDefaultAsync(m => m.Type.Contains(nameof(UserCreatedIntegrationEvent)));
    
        message.Should().NotBeNull();

        await publisher.Publish(new UserCreatedIntegrationEvent(parsedId.Value));

        var profile = await ReservationsContext.ReservationProfiles.FirstOrDefaultAsync(p => p.UserId == parsedId);

        profile!.UserId.Should().Be(parsedId);
    }
}