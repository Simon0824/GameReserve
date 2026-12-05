using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameReserve.WebApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Reservations.Application.Commands;
using Reservations.Application.DTOs;
using Reservations.Application.Queries;
using Reservations.Domain.Primitives;
using SharedKernel.Domain.Abstractions;
using SharedKernel.Domain.Constants;

namespace GameReserve.WebApi.Controllers;
[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("per-user")]
public class ReservationsController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<IResult> AddNewReservation([FromBody] AddNewReservationDTO dto)
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if(userId is null)
        {
            return TypedResults.Unauthorized();
        }
        
        var resultDTO = await sender.Send(new AddNewReservationCommand(
            new UserId(Guid.Parse(userId)), 
            dto.GameId, 
            dto.StartDate,
            dto.EndDate,
            dto.Currency,
            dto.Amount,
            dto.CardType));

        return resultDTO.Match<Results<Ok<AddNewReservationResultDTO>, ProblemHttpResult>>(
            onSuccess: reservation => TypedResults.Ok(reservation),
            onFailure: error => error.ToProblem()
        );
    }

    [HttpGet("reservation-profiles/me")]
    public async Task<IResult> GetReservationProfileByUser()
    {
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if(userId is null)
        {
            return TypedResults.Unauthorized();
        }

        var resultDTO = await sender.Send(new GetReservationProfileByUserQuery(Guid.Parse(userId)));

        return resultDTO.Match<Results<Ok<GetReservationProfileByIdResultDTO>, ProblemHttpResult>>(
            onSuccess: profile => TypedResults.Ok(profile),
            onFailure: error => error.ToProblem()
        );
    }

    [HttpGet("reservation-profiles/{id:guid}")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> GetReservationProfileById(Guid id)
    {
        var resultDTO = await sender.Send(new GetReservationProfileByIdQuery(id));

        return resultDTO.Match<Results<Ok<GetReservationProfileByIdResultDTO>, ProblemHttpResult>>(
            onSuccess: profile => TypedResults.Ok(profile),
            onFailure: error => error.ToProblem()
        );
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> GetReservationById(Guid id)
    {
        var resultDTO = await sender.Send(new GetReservationByIdQuery(id));

        return resultDTO.Match<Results<Ok<GetReservationDTO>, ProblemHttpResult>>(
            onSuccess: reservation => TypedResults.Ok(reservation),
            onFailure: error => error.ToProblem()
        );
    }

    [HttpGet("reservation-profiles")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> GetReservationProfiles(int? page, int? pageSize)
    {
        var resultDTO = await sender.Send(new GetReservationProfilesQuery(page, pageSize));

        return resultDTO.Match<Results<Ok<PagedList<GetReservationProfilesListResultDTO>>, ProblemHttpResult>>(
            onSuccess: profiles => TypedResults.Ok(profiles),
            onFailure: error => error.ToProblem()
        );
    }
}