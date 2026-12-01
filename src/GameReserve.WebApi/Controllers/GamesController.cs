using GameReserve.WebApi.Extensions;
using Games.Application.Commands;
using Games.Application.DTOs;
using Games.Application.Queries;
using Games.Domain.GameAggregate;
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
public class GamesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IResult> AddNewGame([FromBody] AddNewGameDTO dto)
    {
        var resultDTO = await sender.Send(new AddNewGameCommand(dto.Title, dto.Description, dto.Category));


        return resultDTO.Match<Results<Ok<AddNewGameResultDTO>, ProblemHttpResult>>(
            onSuccess: game => TypedResults.Ok(game),
            onFailure: error => error.ToProblem());
    }

    [HttpGet]
    public async Task<IResult> GetGames(int? page, int? pageSize)
    {
        var resultDTO = await sender.Send(new GetGamesCatalogQuery(page, pageSize));

        return resultDTO.Match<Results<Ok<PagedList<GetGamesCatalogResultDTO>>, ProblemHttpResult>>(
            onSuccess: games => TypedResults.Ok(games),
            onFailure: error => error.ToProblem());
    }

    [HttpGet("{id:guid}")]
    public async Task<IResult> GetGameById(Guid id)
    {
        var resultDTO = await sender.Send(new GetGameByIdQuery(id));

        return resultDTO.Match<Results<Ok<GetGamesCatalogResultDTO>, ProblemHttpResult>>(
            onSuccess: game => TypedResults.Ok(game),
            onFailure: error => error.ToProblem());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IResult> DeleteGame(Guid id)
    {
        var resultDTO = await sender.Send(new DeleteGameCommand(id));

        return resultDTO.Match<Results<Ok, ProblemHttpResult>>(
            onSuccess: () => TypedResults.Ok(),
            onFailure: error => error.ToProblem()
        );
    }
}