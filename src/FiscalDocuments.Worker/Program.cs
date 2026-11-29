using FiscalDocuments.Application;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.Worker.Consumers;

using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<DocumentReceivedConsumer>();

var host = builder.Build();

// A tabela do resumo pode não existir se o Worker subir antes da API
using (var scope = host.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Database.MigrateAsync();
}

host.Run();
