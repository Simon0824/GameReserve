using Games.Application.DTOs;
using Games.Domain.GameAggregate;
using Games.Domain.Interfaces;
using MediatR;
using SharedKernel.Domain.Abstractions;

namespace Games.Application.Queries;
public record GetGamesCatalogQuery(int? Page, int? PageSize) : IRequest<Result<PagedList<GetGamesCatalogResultDTO>>>;
public class GetGamesCatalogQueryHandler(IGameRepository gameRepository) : IRequestHandler<GetGamesCatalogQuery, Result<PagedList<GetGamesCatalogResultDTO>>>
{
    public async Task<Result<PagedList<GetGamesCatalogResultDTO>>> Handle(GetGamesCatalogQuery request, CancellationToken cancellationToken)
    {
        var games = await gameRepository.GetGames(cancellationToken, request.Page, request.PageSize);
        
        var result = new List<GetGamesCatalogResultDTO>();

        var gamesDTO = games.Select(g => new GetGamesCatalogResultDTO(g.Id.Value, g.Title, g.Description, g.Category));

        return await PagedList<GetGamesCatalogResultDTO>.CreatePageList(gamesDTO, request.Page, request.PageSize);
    }
}