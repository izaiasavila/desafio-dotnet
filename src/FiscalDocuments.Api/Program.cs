using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

using FiscalDocuments.Api;
using FiscalDocuments.Api.Apis;
using FiscalDocuments.Application;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Messaging;
using FiscalDocuments.Infrastructure.Security;

using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDefaultOpenApi();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // O padrão da web aceita número como texto, e o OpenAPI mostraria page e pageSize como "integer | string"
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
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

// Por cliente do token, para um sistema reenviando em laço não tirar a vez dos outros (ADR 15)
builder.Services.AddOptions<RateLimitingOptions>()
    .BindConfiguration(RateLimitingOptions.Section)
    .Validate(options => options.UploadsPerMinute > 0, "RateLimiting:UploadsPerMinute precisa ser maior que zero")
    .ValidateOnStart();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(DocumentsApi.UploadRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = context.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value.UploadsPerMinute,
            Window = TimeSpan.FromMinutes(1),
        }));
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        }

        return ValueTask.CompletedTask;
    };
});

var app = builder.Build();

await app.Services.MigrateDatabaseAsync();

app.UseDefaultOpenApi();

app.UseHttpsRedirection();
app.UseRateLimiter();

app.MapDocumentsApi();
app.MapSummariesApi();

app.Run();
