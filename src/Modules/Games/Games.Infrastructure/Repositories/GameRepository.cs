using Games.Domain.GameAggregate;
using Games.Domain.Interfaces;
using Games.Domain.Primitives;
using Games.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Repositories;
public class GameRepository(GamesContext context) : IGameRepository
{
    public void AddGame(Game game)
    {
        context.games.Add(game);
    }

    public async Task DeleteGameAsync(GameId gameId, CancellationToken cancellationToken)
    {
        await context.games
               .Where(g => g.Id == gameId)
               .ExecuteDeleteAsync();
    }

    public async Task<Game?> FindGame(string title, CancellationToken cancellationToken)
    {
        return await context.games
            .FirstOrDefaultAsync(
                g => g.Title == title,
                cancellationToken);
    }

    public async Task<Game?> FindGameById(GameId gameId, CancellationToken cancellationToken)
    {
        return await context.games
            .FirstOrDefaultAsync(
                g => g.Id == gameId,
                cancellationToken);
    }

    public async Task<List<Game>> GetGames(CancellationToken cancellationToken, int? page, int? pageSize)
    {
        IQueryable<Game> games = context.games;

        int currentPage = page ?? 1;
        int currentPageSize = pageSize ?? 10;

        if(currentPage < 1) 
                currentPage = 1;
        
        if(currentPageSize < 1)
                currentPageSize = 10;

        games = games.Skip((currentPage - 1) * currentPageSize)
                     .Take(currentPageSize);

        return await games.AsNoTracking()
                          .ToListAsync();
    }


    public async Task SaveChanges(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}