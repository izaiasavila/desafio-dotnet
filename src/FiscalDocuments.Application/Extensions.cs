using FiscalDocuments.Application.Behaviors;

using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.Application;

public static class Extensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(typeof(Extensions).Assembly);
            options.AddOpenBehavior(typeof(LoggingBehavior<,>));
        });
}
