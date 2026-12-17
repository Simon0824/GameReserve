using MassTransit;

namespace GameReserve.IntegrationTests;
public class FailingPublishEndpoint(IPublishEndpoint publishEndpoint) : IPublishEndpoint, IFailingPublish
{
    public int FailCounts {get; set;}
    public int Attempts {get; private set;}

    private bool IsFailed()
    {
        Attempts++;

        return Attempts <= FailCounts;
    }

    private Task FailPublish(Func<Task> publish)
    {
        if(IsFailed())
        {
            return Task.FromException(new Exception("Simulated publishing failure"));
        }
        
        return publish();
    }

    public Task Publish<T>(
        T message,
        CancellationToken cancellationToken = default)
        where T : class
            => FailPublish(() => publishEndpoint.Publish(message, cancellationToken));

    public Task Publish<T>(
        T message, 
        IPipe<PublishContext<T>> publishPipe, 
        CancellationToken cancellationToken = default)
            where T : class
                => FailPublish(() => publishEndpoint.Publish(message, publishPipe, cancellationToken));

    public Task Publish<T>(
        T message, 
        IPipe<PublishContext> publishPipe, 
        CancellationToken cancellationToken = default)
            where T : class
                => FailPublish(() => publishEndpoint.Publish(message, publishPipe, cancellationToken));


    public Task Publish(
        object message, 
        CancellationToken cancellationToken = default)
                    => FailPublish(() => publishEndpoint.Publish(message, cancellationToken));

    public Task Publish(
        object message, 
        IPipe<PublishContext> publishPipe,
        CancellationToken cancellationToken = default)
                    => FailPublish(() => publishEndpoint.Publish(message, publishPipe, cancellationToken));


    public Task Publish(
        object message, 
        Type messageType, 
        CancellationToken cancellationToken = default)
                    => FailPublish(() => publishEndpoint.Publish(message, messageType, cancellationToken));

    public Task Publish(
        object message, 
        Type messageType, 
        IPipe<PublishContext> publishPipe, 
        CancellationToken cancellationToken = default)
                    => FailPublish(() => publishEndpoint.Publish(message, messageType, cancellationToken));


    public Task Publish<T>(
        object values, 
        CancellationToken cancellationToken = default)
        where T : class
                    => FailPublish(() => publishEndpoint.Publish(values, cancellationToken));

    public Task Publish<T>(
        object values, 
        IPipe<PublishContext<T>> publishPipe, 
        CancellationToken cancellationToken = default)
        where T : class
                    => FailPublish(() => publishEndpoint.Publish(values, publishPipe, cancellationToken));

    public Task Publish<T>(
        object values, 
        IPipe<PublishContext> publishPipe, 
        CancellationToken cancellationToken = default)
        where T : class
            => FailPublish(() => publishEndpoint.Publish(values, publishPipe, cancellationToken));
    
    public ConnectHandle ConnectPublishObserver(
    IPublishObserver observer)
    {
        return publishEndpoint.ConnectPublishObserver(observer);
    }
}