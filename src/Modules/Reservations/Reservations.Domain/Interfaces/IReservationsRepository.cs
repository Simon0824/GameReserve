using Microsoft.EntityFrameworkCore;
using Reservations.Domain.Aggregates;
using Reservations.Domain.Primitives;

namespace Reservations.Domain.Interfaces;
public interface IReservationsRepository
{
    void AddReservationProfile(ReservationProfile reservationProfile);
    Task<Reservation?> GetReservationById(ReservationId reservationId, CancellationToken cancellationToken);
    Task<IQueryable<ReservationProfile?>> GetReservationProfiles(CancellationToken cancellationToken);
    Task<ReservationProfile?> GetReservationProfileById(ReservationProfileId reservationProfileId, CancellationToken cancellationToken);
    Task<ReservationProfile?> GetReservationProfileByUserIdTracked(UserId userId, CancellationToken cancellationToken);
    Task<ReservationProfile?> GetReservationProfileByUserIdCached(UserId userId, CancellationToken cancellationToken);
    Task<bool> CheckReservationDates(Guid gameId, DateTimeOffset startDate, DateTimeOffset endDate, CancellationToken cancellationToken);
    bool IsOverlapConstraint(DbUpdateException ex);
    Task DeleteReservationProfile(UserId userId, CancellationToken cancellationToken);
    void CreateReservation(Reservation reservation);
}