using System.Net;
using System.Net.Http.Json;
using System.Text;

using FluentAssertions;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FiscalDocuments.IntegrationTests.Apis;

public class DocumentsApiTests
{
    private const string NfeKey = "35260511222333000181550010000001231123456789";
    private const string Nfe = $"""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{NfeKey}"/></NFe></nfeProc>""";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Upload_Nfe_ReturnsTypeAndKey()
    {
        var response = await _client.PostAsync("/api/documents", Form(Nfe));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body.Should().Contain("type", "Nfe").And.Contain("accessKey", NfeKey);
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
