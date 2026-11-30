using FiscalDocuments.Worker.Consumers;

namespace FiscalDocuments.Worker;

public static class Extensions
{
    public static IServiceCollection AddDailySummaryConsumer(this IServiceCollection services)
    {
        services.AddOptions<DailySummaryOptions>()
            .BindConfiguration(DailySummaryOptions.Section)
            .Validate(
                options => options.RetryDelays.Length > 0 && options.RetryDelays.All(delay => delay > TimeSpan.Zero),
                "DailySummary:RetryDelays precisa de pelo menos uma espera maior que zero")
            .ValidateOnStart();

        return services.AddHostedService<DocumentReceivedConsumer>();
    }
}
