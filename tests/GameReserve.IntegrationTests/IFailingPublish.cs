namespace GameReserve.IntegrationTests;
public interface IFailingPublish
{
    int FailCounts {get; set;}
    int Attempts {get;}
}