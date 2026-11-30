using Games.Application.DTOs;
using Games.Domain.GameAggregate;
using Games.Domain.Interfaces;
using MediatR;
using SharedKernel.Domain.Abstractions;

namespace Games.Application.Queries;
public record GetGamesCatalogQuery(int? Page, int? PageSize) : IRequest<Result<PagedList<Game>>>;
public class GetGamesCatalogQueryHandler(IGameRepository gameRepository) : IRequestHandler<GetGamesCatalogQuery, Result<PagedList<Game>>>
{
    public async Task<Result<PagedList<Game>>> Handle(GetGamesCatalogQuery request, CancellationToken cancellationToken)
    {
        var games = await gameRepository.GetGames(cancellationToken, request.Page, request.PageSize);
        var result = new List<GetGamesCatalogResultDTO>();

        if(games.Count() == 0)
        {
            return await PagedList<Game>.CreatePageList(games, request.Page, request.PageSize);
        }

        foreach(var game in games)
        {
            result.Add(new GetGamesCatalogResultDTO(
                game.Id.Value,
                game.Title,
                game.Description,
                game.Category
            ));
        }

        return await PagedList<Game>.CreatePageList(games, request.Page, request.PageSize);
    }
}