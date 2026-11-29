using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reservations.Domain.Aggregates;
using Reservations.Domain.Enums;
using Reservations.Domain.Interfaces;
using Reservations.Domain.Primitives;
using Reservations.Infrastructure.Data;

namespace Reservations.Infrastructure.Repositories;
public class ReservationsRepository(ReservationsContext context) : IReservationsRepository
{
    public void AddReservationProfile(
        ReservationProfile reservationProfile)
    {
        context.ReservationProfiles.Add(reservationProfile);
    }

    public async Task<IReadOnlyList<ReservationProfile?>> GetReservationProfiles(
                                                                CancellationToken cancellationToken, 
                                                                int? page, 
                                                                int? pageSize)
    {
        IQueryable<ReservationProfile> profiles = context.ReservationProfiles.Include(p => p.Reservations);

        int currentPage = page ?? 1;
        int currentPageSize = pageSize ?? 10;

        if(currentPage < 1) 
                currentPage = 1;
        
        if(currentPageSize < 1)
                currentPageSize = 10;

        profiles = profiles.Skip((currentPage -1) * currentPageSize)
                           .Take(currentPageSize);

        return await profiles.AsNoTracking()
                             .ToListAsync(cancellationToken);
    }

    public async Task<Reservation?> GetReservationById(ReservationId reservationId, CancellationToken cancellationToken)
    {
        return await context.Reservations
                            .FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);
    }

    public async Task<ReservationProfile?> GetReservationProfileById(ReservationProfileId reservationProfileId, CancellationToken cancellationToken)
    {
        return await context.ReservationProfiles
                            .Include(p => p.Reservations)
                            .AsNoTracking()
                            .FirstOrDefaultAsync(p => p.Id == reservationProfileId, cancellationToken);
    }

    public async Task<ReservationProfile?> GetReservationProfileByUserId(UserId userId, CancellationToken cancellationToken)
    {
        return await context.ReservationProfiles
                            .Include(p => p.Reservations)
                            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
    }

    public async Task<bool> CheckReservationDates(Guid gameId, DateTimeOffset startDate, DateTimeOffset endDate, CancellationToken cancellationToken)
    {

        var invalidDates = await context.Reservations.AsNoTracking()
                                                     .Where(r => r.Status != ReservationStatus.Failed)
                                                     .AnyAsync(r => r.GameId == gameId &&
                                                               r.StartDate <= endDate && 
                                                               r.EndDate >= startDate, 
                                                               cancellationToken
                                                              );
        return invalidDates;
    }

    public void CreateReservation(Reservation reservation)
    {
        context.Reservations.Add(reservation);
    }

    public bool IsOverlapConstraint(DbUpdateException ex)
                        => ex.InnerException is PostgresException pg
                        && (pg.SqlState == "23P01"
                            || pg.ConstraintName == "EX_Reservations_Dates_NoOverlapWhenNotFailed");
}