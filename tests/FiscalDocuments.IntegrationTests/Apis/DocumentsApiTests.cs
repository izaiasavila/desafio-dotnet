using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

using DotNet.Testcontainers.Builders;

using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.Infrastructure.Security;

using FluentAssertions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Npgsql;

using Testcontainers.PostgreSql;

namespace FiscalDocuments.IntegrationTests.Apis;

public class DocumentsApiTests
{
    private const string NfeKey = "26260511222333000181550010000001231123456789";
    private const string ResentKey = "26260511222333000181550010000001241123456780";
    private const string ConflictKey = "26260511222333000181550010000001251123456781";
    private const string FieldsKey = "26260511222333000181550010000001261123456782";
    private const string OutboxKey = "26260511222333000181550010000001271123456783";

    private PostgreSqlContainer? _postgres;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        var connectionString = Environment.GetEnvironmentVariable("FISCAL_TESTS_POSTGRES") ?? await StartPostgresAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:FiscalDocuments", connectionString)
            .UseSetting("Encryption:XmlKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));
        _client = _factory.CreateClient();

        // O banco local guarda os documentos da execução anterior
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>();
        await context.Documents.ExecuteDeleteAsync();
        await context.OutboxMessages.ExecuteDeleteAsync();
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
    public async Task Upload_Nfe_SavesTheXmlEncrypted()
    {
        var response = await _client.PostAsync("/api/documents", Form(Nfe(NfeKey)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<DocumentBody>();
        body.Should().BeEquivalentTo(new { Type = "Nfe", AccessKey = NfeKey, Created = true });
        response.Headers.Location.Should().Be($"/api/documents/{body!.Id}");

        using var scope = _factory.Services.CreateScope();
        var content = await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().DocumentContents.FindAsync(body.Id);
        var protector = scope.ServiceProvider.GetRequiredService<IXmlProtector>();
        var xml = Encoding.UTF8.GetBytes(Nfe(NfeKey));

        content!.Ciphertext.Should().NotEqual(xml);
        protector.Unprotect(new EncryptedXml(content.Ciphertext, content.Nonce, content.Tag), $"Nfe:{NfeKey}").Should().Equal(xml);
    }

    [Test]
    public async Task Upload_Nfe_SavesTheDocumentFields()
    {
        var response = await _client.PostAsync("/api/documents", Form(Nfe(FieldsKey)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<DocumentBody>();

        using var scope = _factory.Services.CreateScope();
        var document = await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Documents.FindAsync(body!.Id);

        document.Should().BeEquivalentTo(new
        {
            IssuedAt = new DateTimeOffset(2026, 5, 10, 17, 30, 0, TimeSpan.Zero),
            IssuerCpfCnpj = "11222333000181",
            IssuerUf = "PE",
            TotalAmount = 1500.00m,
        });
    }

    [Test]
    public async Task Upload_SameXmlTwice_SavesOneEvent()
    {
        var response = await _client.PostAsync("/api/documents", Form(Nfe(OutboxKey)));
        await _client.PostAsync("/api/documents", Form(Nfe(OutboxKey)));
        var body = await response.Content.ReadFromJsonAsync<DocumentBody>();

        using var scope = _factory.Services.CreateScope();
        var messages = await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().OutboxMessages.ToListAsync();

        messages.Where(m => m.Payload.Contains(body!.Id.ToString())).Should().ContainSingle()
            .Which.Type.Should().Be("DocumentReceived");
    }

    [Test]
    public void Startup_WithoutEncryptionKey_Fails()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("Encryption:XmlKey", ""));

        var act = () => factory.CreateClient();

        act.Should().Throw<OptionsValidationException>();
    }

    [Test]
    public async Task Upload_SameXmlTwice_ReturnsTheSavedDocument()
    {
        var first = await _client.PostAsync("/api/documents", Form(Nfe(ResentKey)));
        var second = await _client.PostAsync("/api/documents", Form(Nfe(ResentKey)));

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        var firstBody = await first.Content.ReadFromJsonAsync<DocumentBody>();
        var secondBody = await second.Content.ReadFromJsonAsync<DocumentBody>();
        secondBody.Should().Be(firstBody! with { Created = false });
    }

    [Test]
    public async Task Upload_OtherXmlWithTheSameKey_ReturnsConflict()
    {
        var first = await _client.PostAsync("/api/documents", Form(Nfe(ConflictKey)));
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        // A quebra de linha no final muda os bytes e, com eles, o hash
        var response = await _client.PostAsync("/api/documents", Form(Nfe(ConflictKey) + "\n"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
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

    private async Task<string> StartPostgresAsync()
    {
        try
        {
            _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _postgres.StartAsync();
            return _postgres.GetConnectionString();
        }
        catch (DockerUnavailableException)
        {
            // Sem Docker, usa o PostgreSQL local da conexão de desenvolvimento, num banco só para os testes
            var development = new ConfigurationBuilder().AddJsonFile("appsettings.Development.json").Build();
            return new NpgsqlConnectionStringBuilder(development.GetConnectionString("FiscalDocuments"))
            {
                Database = "fiscal_documents_tests",
            }.ConnectionString;
        }
    }

    // Cada teste usa a própria chave, porque todos gravam no mesmo banco
    private static string Nfe(string key) => Samples.Read("nfe.xml").Replace(NfeKey, key);

    private static MultipartFormDataContent Form(string xml)
    {
        return new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(xml)), "file", "documento.xml" },
        };
    }

    private sealed record DocumentBody(Guid Id, string Type, string AccessKey, bool Created);
}
