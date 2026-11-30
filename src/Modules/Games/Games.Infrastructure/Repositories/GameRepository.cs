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

    public async Task<IQueryable<Game>> GetGames(CancellationToken cancellationToken, 
                                           int? page, 
                                           int? pageSize) => context.games.AsNoTracking();


    public async Task SaveChanges(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}