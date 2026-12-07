namespace GameReserve.WebApi.Extensions;
public sealed class WorkersId
{
    public Guid WorkerId {get;} = Guid.NewGuid();
}