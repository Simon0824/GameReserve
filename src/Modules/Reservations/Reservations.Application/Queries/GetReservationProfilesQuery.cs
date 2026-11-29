using MediatR;
using Reservations.Application.DTOs;
using Reservations.Domain.Interfaces;
using SharedKernel.Domain.Abstractions;

public record GetReservationProfilesQuery(int? Page, int? PageSize) : IRequest<Result<PagedList<GetReservationProfilesListResultDTO>>>;
public class GetReservationProfilesQueryHandler(IReservationsRepository reservationsRepository) 
                                                                                : IRequestHandler<GetReservationProfilesQuery,
                                                                                  Result<PagedList<GetReservationProfilesListResultDTO>>>
{
    public async Task<Result<PagedList<GetReservationProfilesListResultDTO>>> Handle(GetReservationProfilesQuery request, 
                                                                                     CancellationToken cancellationToken)
    {
        var profiles = await reservationsRepository.GetReservationProfiles(cancellationToken);

        var profilesResult = profiles.Select(profile => new GetReservationProfilesListResultDTO(
            profile!.Id.Value,
            profile.UserId.Value,
            profile.Reservations.Select(r => new GetReservationDTO(r.Id.Value, r.GameId, r.StartDate, r.EndDate, r.Status))
                                .ToList()
        ));

        var pagedResult = await PagedList<GetReservationProfilesListResultDTO>.CreatePageList(profilesResult, request.Page, request.PageSize);

        return pagedResult;
    }
}
