using System.Text.Json.Serialization;

using FiscalDocuments.Api.Apis;
using FiscalDocuments.Application.Behaviors;
using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Messaging;
using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.Infrastructure.Security;
using FiscalDocuments.Infrastructure.Xml;

using Microsoft.EntityFrameworkCore;

using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IDocumentReader, DocumentReader>();
builder.Services.AddDbContext<FiscalDocumentsContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FiscalDocuments")));
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IOutbox, Outbox>();
builder.Services.AddSingleton(new ConnectionFactory
{
    Uri = new Uri(builder.Configuration.GetConnectionString("RabbitMq")
        ?? throw new InvalidOperationException("ConnectionStrings:RabbitMq não configurada")),
});
builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddOptions<XmlEncryptionOptions>()
    .BindConfiguration(XmlEncryptionOptions.Section)
    .Validate(options => options.HasValidKey(), "Encryption:XmlKey precisa ser uma chave de 32 bytes em base64")
    .ValidateOnStart();
builder.Services.AddSingleton<IXmlProtector, AesGcmXmlProtector>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMediatR(options =>
{
    options.RegisterServicesFromAssemblyContaining<UploadDocumentCommand>();
    options.AddOpenBehavior(typeof(LoggingBehavior<,>));
});

var app = builder.Build();

// Cria ou atualiza as tabelas ao subir; o EF segura um lock no banco para duas instâncias não migrarem juntas
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapDocumentsApi();

app.Run();
