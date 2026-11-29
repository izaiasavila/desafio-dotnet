using FiscalDocuments.Application;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddDailySummaryConsumer();

var host = builder.Build();

await host.Services.MigrateDatabaseAsync();

host.Run();
