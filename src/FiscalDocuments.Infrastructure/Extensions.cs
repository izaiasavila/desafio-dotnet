using FiscalDocuments.Application.Documents;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Application.Queries;
using FiscalDocuments.Application.Summaries;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Messaging;
using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.Infrastructure.Security;
using FiscalDocuments.Infrastructure.Xml;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using RabbitMQ.Client;

namespace FiscalDocuments.Infrastructure;

public static class Extensions
{
    // A API e o Worker registram o mesmo sistema; cada um liga só o serviço em segundo plano que roda nele
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FiscalDocumentsContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("FiscalDocuments")));
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentQueries, DocumentQueries>();
        services.AddScoped<ISummaryQueries, SummaryQueries>();
        services.AddScoped<IDailySummaryRepository, DailySummaryRepository>();
        services.AddScoped<IOutbox, Outbox>();
        services.AddSingleton<IDocumentReader, DocumentReader>();
        services.AddSingleton<IXmlProtector, AesGcmXmlProtector>();
        services.AddSingleton(new ConnectionFactory
        {
            Uri = new Uri(configuration.GetConnectionString("RabbitMq")
                ?? throw new InvalidOperationException("ConnectionStrings:RabbitMq não configurada")),
        });
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
