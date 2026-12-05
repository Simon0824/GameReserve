using MediatR;
using Reservations.Application.DTOs;
using Reservations.Domain.Aggregates;
using Reservations.Domain.Interfaces;
using Reservations.Domain.Primitives;
using SharedKernel.Domain.Abstractions;

namespace Reservations.Application.Queries;
public record GetReservationProfileByUserQuery(Guid UserId) : IRequest<Result<GetReservationProfileByIdResultDTO>>;
public class GetReservationProfileByUserQueryHandler(IReservationsRepository reservationsRepository) : IRequestHandler<GetReservationProfileByUserQuery, 
                                                                                                                     Result<GetReservationProfileByIdResultDTO>>
{
    public async Task<Result<GetReservationProfileByIdResultDTO>> Handle(GetReservationProfileByUserQuery request, CancellationToken cancellationToken)
    {
        var profile = await reservationsRepository.GetReservationProfileByUserIdCached(new UserId(request.UserId), cancellationToken);

        if(profile is null)
        {
           return ReservationErrors.ReservationProfileNotFoundByUserId;
        }

        return new GetReservationProfileByIdResultDTO(
            profile.Id.Value,
            profile.UserId.Value,
            profile.Reservations.Select(r => new GetReservationDTO(r.Id.Value, r.GameId, r.StartDate, r.EndDate, r.Status)).ToList()
        );
    }
}

