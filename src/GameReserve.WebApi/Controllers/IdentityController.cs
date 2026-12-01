using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameReserve.WebApi.Extensions;
using Identity.Application.Commands;
using Identity.Application.DTOs;
using Identity.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SharedKernel.Domain.Abstractions;
using SharedKernel.Domain.Constants;

namespace GameReserve.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("per-user")]
public class IdentityController(ISender sender) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    public async Task<IResult> CreateUser([FromBody] CreateUserDTO dto)
    {
         var resultDTO = await sender.Send(new CreateUserCommand(dto.FullName, dto.Email, dto.Password));

         return resultDTO.Match<Results<Ok<CreateUserResultDTO>, ProblemHttpResult>>(
          onSuccess: user => TypedResults.Ok(user),
          onFailure: error => error.ToProblem()
         );
    }

    [HttpPost("auth/login")]
    [AllowAnonymous]
    public async Task<IResult> LoginUser([FromBody] LoginUserDTO dto)
    {
         var resultDTO = await sender.Send(new LoginUserCommand(dto.Email, dto.Password));

         return resultDTO.Match<Results<Ok<LoginUserResultDTO>, ProblemHttpResult>>(
          onSuccess: logged => TypedResults.Ok(logged),
          onFailure: error => error.ToProblem()
         );
    }

    [HttpPost("auth/logout")]
    public async Task<IResult> LogoutUser()
    {
         var tokenId = User.FindFirst(JwtRegisteredClaimNames.Jti)!.Value;

         var expires = User.FindFirst(JwtRegisteredClaimNames.Exp)!.Value;

         var resultDTO = await sender.Send(new LogoutUserCommand(tokenId, expires));

         return resultDTO.IsSucceeded ? TypedResults.Ok() : resultDTO.Error.ToProblem();
    }

    [HttpPost("auth/login/refresh")]
    [AllowAnonymous]
    public async Task<IResult> LoginWithRefreshToken([FromBody] LoginWithRefreshTokenDTO dto)
    {
         var resultDTO = await sender.Send(new LoginWithRefreshTokenCommand(dto.RefreshToken));

         return resultDTO.Match<Results<Ok<LoginWithRefreshTokenResultDTO>, ProblemHttpResult>>(
          onSuccess: logged => TypedResults.Ok(logged),
          onFailure: error => error.ToProblem()
         );
    }

    [HttpPost("{userId:guid}/ban")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> BanUser(Guid userId)
    {
        var resultDTO = await sender.Send(new BanUserCommand(userId));

        return resultDTO.IsSucceeded ? TypedResults.Ok() : resultDTO.Error.ToProblem();
    }

    [HttpPut("change-password")]
    public async Task<IResult> ChangePassword([FromBody] ChangePasswordDTO dto)
    {
          var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

          if(userId is null)
               return TypedResults.Unauthorized();

          var resultDTO = await sender.Send(new ChangePasswordCommand(Guid.Parse(userId), dto.CurrentPassword, dto.NewPassword));

          return resultDTO.IsSucceeded ? TypedResults.Ok() : resultDTO.Error.ToProblem();
    }

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> GetUsers(int? page, int? pageSize)
    {
         var resultDTO = await sender.Send(new GetUsersQuery(page, pageSize));

         return resultDTO.Match<Results<Ok<PagedList<GetUsersResultDTO>>, ProblemHttpResult>>(
          onSuccess: users => TypedResults.Ok(users),
          onFailure: error => error.ToProblem()
         );
    }

    [HttpDelete("{userId:guid}")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> DeleteUser(Guid userId)
     {
          var resultDTO = await sender.Send(new DeleteUserCommand(userId));

          return resultDTO.IsSucceeded ? TypedResults.Ok() : resultDTO.Error.ToProblem();
     }
}
