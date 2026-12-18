using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Payments.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsApplicationDI(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(PaymentsApplicationMarker).Assembly);
        });

        services.AddNpgsqlDataSource(configuration.GetConnectionString("Default")!);

        return services;
    }
}
