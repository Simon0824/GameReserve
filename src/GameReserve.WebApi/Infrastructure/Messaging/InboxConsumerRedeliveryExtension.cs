using MassTransit;

namespace GameReserve.WebApi.Infrastructure.Messaging;
public static class InboxConsumerRedeliveryExtension
{
    public static IReceiveEndpointConfigurator InboxDelayedRedelivery(this IReceiveEndpointConfigurator endpoint)
    {
        endpoint.UseMessageRetry(r => r.Immediate(2));
        
        endpoint.UseDelayedRedelivery(r =>
           {
              r.Intervals(
                TimeSpan.FromMinutes(1),
                TimeSpan.FromMinutes(5),
                TimeSpan.FromMinutes(15)
              ); 
           });
        
        return endpoint;
    }
}