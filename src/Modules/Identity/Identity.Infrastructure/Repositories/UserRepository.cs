using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Domain.UserAggregate;
using Identity.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Domain.Constants;

namespace Identity.Infrastructure.Repositories;
public class UserRepository(UserManager<User> userManager, IdentityContext context) : IUserRepository
{
    public async Task<IdentityResult> CreateUser(User user, string password)
    {
        return await userManager.CreateAsync(user, password);
    }

    public async Task<User?> FindUserByEmail(string Email, CancellationToken cancellationToken)
    {
        return await userManager.FindByEmailAsync(Email);
    }

    public async Task<User?> FindUser(Guid UserId, CancellationToken cancellationToken)
    {
        return await userManager.FindByIdAsync(UserId.ToString());
    }

    public async Task<bool> CheckPassword(User user, string password)
    {
        return await userManager.CheckPasswordAsync(user, password);
    }

    public async Task<IdentityResult> ChangePassword(User user, string CurrentPassword, string NewPassword)
    {
        return await userManager.ChangePasswordAsync(user, CurrentPassword, NewPassword);
    }
    public async Task<IdentityResult> AddUserRole(User user)
    {
        return await userManager.AddToRoleAsync(user, UserRoles.User);
    }

    public async Task<IList<string>> GetUserRole(User user)
    {
        return await userManager.GetRolesAsync(user);
    }

    public async Task<IEnumerable<User>> GetUsers(CancellationToken cancellationToken, int? page, int? pageSize)
    {
        IQueryable<User> users = userManager.Users;

        int currentPage = page ?? 1;
        int currentPageSize = pageSize ?? 10;

        if(currentPage < 1) 
                currentPage = 1;
        
        if(currentPageSize < 1)
                currentPageSize = 10;

        users = users.Skip((currentPage -1) * currentPageSize)
                           .Take(currentPageSize);

        return await users.AsNoTracking().ToListAsync();
    }
    public async Task<IdentityResult> DeleteUser(User user)
    {
        return await userManager.DeleteAsync(user);
    }

    public void AddRefreshToken(RefreshToken refreshToken)
    {
        context.refreshTokens.Add(refreshToken);
    }

    public async Task<RefreshToken?> FindRefreshToken(string refreshToken, CancellationToken cancellationToken)
    {
        return await context.refreshTokens
                     .Include(u => u.User)
                     .FirstOrDefaultAsync(t => t.Token == refreshToken && t.ExpiresOnUtc > DateTime.UtcNow, cancellationToken);
    }


    public async Task<RefreshToken?> FindRefreshTokenByUser(string userId, CancellationToken cancellationToken)
    {
        return await context.refreshTokens
                     .Include(u => u.User)
                     .FirstOrDefaultAsync(t => t.UserId == userId && t.ExpiresOnUtc > DateTime.UtcNow, cancellationToken);
    }
    public async Task RevokeRefreshTokenByUser(string userId, CancellationToken cancellationToken)
    {
        await context.refreshTokens
                     .Include(u => u.User)
                     .Where(t => t.UserId == userId && t.ExpiresOnUtc > DateTime.UtcNow)
                     .ExecuteUpdateAsync(token => token.SetProperty(t => t.ExpiresOnUtc, DateTime.UtcNow.AddSeconds(-1)), cancellationToken);
    }
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}