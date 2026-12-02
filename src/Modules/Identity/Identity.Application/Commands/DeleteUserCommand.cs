using Identity.Domain.Interfaces;
using Identity.Domain.UserAggregate;
using MediatR;
using SharedKernel.Application.Abstractions.Messaging;
using SharedKernel.Domain.Abstractions;

namespace Identity.Application.DTOs;
public record DeleteUserCommand(Guid UserId) : ICommand<Result>;
public class DeleteUserCommandHandler(IUserRepository userRepository, IPublisher publisher) : IRequestHandler<DeleteUserCommand, Result>
{
    public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.FindUser(request.UserId, cancellationToken);

        if(user is null)
            return UserErrors.UserNotFound;
        
        user.DeleteUser();

        user.WriteEvents();

        var isDeleted = await userRepository.DeleteUser(user);

        foreach(var domainEvent in user.DomainEvents)
        {
            await publisher.Publish(domainEvent);
        }

        user.ClearDomainEvents();

        if(!isDeleted.Succeeded)
            return UserErrors.CannotDeleteUser;

        return Result.Success;
    }
}