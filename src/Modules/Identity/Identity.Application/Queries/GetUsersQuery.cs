using Identity.Application.DTOs;
using Identity.Domain.Interfaces;
using Identity.Domain.UserAggregate;
using MediatR;
using SharedKernel.Domain.Abstractions;

namespace Identity.Application.Queries;
public record GetUsersQuery(int? Page, int? PageSize) : IRequest<Result<PagedList<GetUsersResultDTO>>>;
public class GetUsersQueryHandler(IUserRepository userRepository) : IRequestHandler<GetUsersQuery, Result<PagedList<GetUsersResultDTO>>>
{
    public async Task<Result<PagedList<GetUsersResultDTO>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await userRepository.GetUsers(cancellationToken);

        var usersDTO = users.Select(u => new GetUsersResultDTO(u.Id, u.FullName, u.Email!, u.Status));


        return await PagedList<GetUsersResultDTO>.CreatePageList(usersDTO, request.Page, request.PageSize);
    }
}