using System.Text.Json.Serialization;

using FiscalDocuments.Api.Apis;
using FiscalDocuments.Application;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Messaging;
using FiscalDocuments.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOptions<XmlEncryptionOptions>()
    .BindConfiguration(XmlEncryptionOptions.Section)
    .Validate(options => options.HasValidKey(), "Encryption:XmlKey precisa ser uma chave de 32 bytes em base64")
    .ValidateOnStart();
builder.Services.AddHostedService<OutboxPublisher>();

// Authority, Audience e chaves vêm de Authentication:Schemes:Bearer; as claims ficam com o nome do token
builder.Services.AddAuthentication().AddJwtBearer(options => options.MapInboundClaims = false);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Scopes.Read, policy => policy.RequireScope(Scopes.Read))
    .AddPolicy(Scopes.Write, policy => policy.RequireScope(Scopes.Write))
    .AddPolicy(Scopes.Delete, policy => policy.RequireScope(Scopes.Delete));

var app = builder.Build();

await app.Services.MigrateDatabaseAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapDocumentsApi();
app.MapSummariesApi();

app.Run();
