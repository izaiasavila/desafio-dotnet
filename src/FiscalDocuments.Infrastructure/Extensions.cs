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
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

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

    // Qualquer número serve, desde que a API e o Worker usem o mesmo
    private const long MigrationLock = 20261129;

    // A API e o Worker migram ao subir. Sem o lock, os dois aplicariam a mesma migration ao mesmo tempo
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Database;
        var creator = database.GetService<IRelationalDatabaseCreator>();

        // O lock precisa de uma conexão com o banco, então o banco tem que existir antes
        if (!await creator.ExistsAsync())
        {
            try
            {
                await creator.CreateAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateDatabase)
            {
                // O outro processo criou primeiro
            }
        }

        await database.OpenConnectionAsync();
        try
        {
            await database.ExecuteSqlAsync($"SELECT pg_advisory_lock({MigrationLock})");
            await database.MigrateAsync();
            await database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({MigrationLock})");
        }
        finally
        {
            await database.CloseConnectionAsync();
        }
    }
}
