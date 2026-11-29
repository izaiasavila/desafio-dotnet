using System.Net;
using System.Net.Http.Json;
using System.Text;

using FiscalDocuments.Infrastructure.Persistence;

using FluentAssertions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Testcontainers.PostgreSql;

namespace FiscalDocuments.IntegrationTests.Apis;

public class DocumentsApiTests
{
    private const string NfeKey = "35260511222333000181550010000001231123456789";
    private const string Nfe = $"""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{NfeKey}"/></NFe></nfeProc>""";

    private PostgreSqlContainer? _postgres;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // Sem Docker, os testes usam o PostgreSQL apontado por essa variável
        var connectionString = Environment.GetEnvironmentVariable("FISCAL_TESTS_POSTGRES");

        if (connectionString is null)
        {
            _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _postgres.StartAsync();
            connectionString = _postgres.GetConnectionString();
        }

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:FiscalDocuments", connectionString));
        _client = _factory.CreateClient();

        // O banco local guarda os documentos da execução anterior
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Documents.ExecuteDeleteAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _client.Dispose();
        await _factory.DisposeAsync();

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    [Test]
    public async Task Upload_Nfe_SavesTheOriginalXml()
    {
        var response = await _client.PostAsync("/api/documents", Form(Nfe));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body.Should().Contain("type", "Nfe").And.Contain("accessKey", NfeKey);
        response.Headers.Location.Should().Be($"/api/documents/{body!["id"]}");

        using var scope = _factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Documents.FindAsync(Guid.Parse(body["id"]));
        saved!.Xml.Should().Equal(Encoding.UTF8.GetBytes(Nfe));
    }

    [Test]
    public async Task Upload_Event_ReturnsUnprocessableEntity()
    {
        var response = await _client.PostAsync("/api/documents", Form("""<procEventoNFe xmlns="http://www.portalfiscal.inf.br/nfe"/>"""));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task Upload_EmptyFile_ReturnsBadRequest()
    {
        var response = await _client.PostAsync("/api/documents", Form(""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Upload_FileOver1Mb_ReturnsRequestEntityTooLarge()
    {
        var response = await _client.PostAsync("/api/documents", Form(new string('a', 1024 * 1024 + 1)));

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    private static MultipartFormDataContent Form(string xml)
    {
        return new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(xml)), "file", "documento.xml" },
        };
    }
}
