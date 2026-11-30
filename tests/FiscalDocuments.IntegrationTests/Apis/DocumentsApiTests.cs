using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using DotNet.Testcontainers.Builders;

using FiscalDocuments.Api.Apis;

using FiscalDocuments.Application;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Application.Summaries;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Messaging;
using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.Infrastructure.Security;
using FiscalDocuments.Worker;
using FiscalDocuments.Worker.Consumers;

using FluentAssertions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using Npgsql;

using RabbitMQ.Client;

using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace FiscalDocuments.IntegrationTests.Apis;

public class DocumentsApiTests
{
    private const string NfeKey = "26260511222333000181550010000001231123456789";
    private const string ResentKey = "26260511222333000181550010000001241123456780";
    private const string ConflictKey = "26260511222333000181550010000001251123456781";
    private const string FieldsKey = "26260511222333000181550010000001261123456782";
    private const string OutboxKey = "26260511222333000181550010000001271123456783";
    private const string PublishedKey = "26260511222333000181550010000001281123456784";
    private const string UnroutedKey = "26260511222333000181550010000001291123456785";
    private const string ListedKey = "26260511222333000181550010000001301123456781";
    private const string OtherListedKey = "26260511222333000181550010000001311123456782";
    private const string RecipientKey = "26260511222333000181550010000001321123456783";
    private const string AlphanumericRecipientKey = "26260511222333000181550010000001331123456784";
    private const string DetailKey = "26260511222333000181550010000001341123456785";
    private const string DeletedKey = "26260511222333000181550010000001351123456786";
    private const string StatusKey = "26260511222333000181550010000001361123456787";
    private const string DeletedStatusKey = "26260511222333000181550010000001371123456788";
    private const string XmlKey = "26260511222333000181550010000001381123456789";
    private const string DeletedXmlKey = "26260511222333000181550010000001391123456780";

    // Esperas curtas para o teste não levar minutos. Cada uma vira uma fila com o próprio nome, por isso são diferentes
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3)];

    // Os tokens dos testes são assinados com esta chave, no lugar da chave do dotnet user-jwts
    private static readonly byte[] SigningKey = RandomNumberGenerator.GetBytes(32);

    private PostgreSqlContainer? _postgres;
    private RabbitMqContainer? _rabbitMq;
    private string _postgresConnection = "";
    private string _rabbitMqConnection = "";
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgresConnection = Environment.GetEnvironmentVariable("FISCAL_TESTS_POSTGRES") ?? await StartPostgresAsync();
        _rabbitMqConnection = Environment.GetEnvironmentVariable("FISCAL_TESTS_RABBITMQ") ?? await StartRabbitMqAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("ConnectionStrings:FiscalDocuments", _postgresConnection)
            .UseSetting("ConnectionStrings:RabbitMq", _rabbitMqConnection)
            .UseSetting("Encryption:XmlKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)))
            .UseSetting("Authentication:Schemes:Bearer:SigningKeys:0:Issuer", "dotnet-user-jwts")
            .UseSetting("Authentication:Schemes:Bearer:SigningKeys:0:Value", Convert.ToBase64String(SigningKey)));
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token($"{Scopes.Read} {Scopes.Write} {Scopes.Delete}"));

        // O banco local guarda os documentos da execução anterior
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>();
        // Inclui os excluídos, que o filtro global esconde
        await context.Documents.IgnoreQueryFilters().ExecuteDeleteAsync();
        await context.OutboxMessages.ExecuteDeleteAsync();
        await context.DailySummaries.ExecuteDeleteAsync();
        await context.SummarizedDocuments.ExecuteDeleteAsync();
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

        if (_rabbitMq is not null)
        {
            await _rabbitMq.DisposeAsync();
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
    public async Task Upload_Nfe_PublishesTheEvent()
    {
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(OutboxPublisher.Exchange, ExchangeType.Direct, durable: true);
        var queue = (await channel.QueueDeclareAsync()).QueueName;
        await channel.QueueBindAsync(queue, OutboxPublisher.Exchange, "DocumentReceived");

        var response = await _client.PostAsync("/api/documents", Form(Nfe(PublishedKey)));
        var body = await response.Content.ReadFromJsonAsync<DocumentBody>();

        var message = await WaitForEventAsync(channel, queue, body!.Id);
        message.BasicProperties.Type.Should().Be("DocumentReceived");
        message.BasicProperties.ContentType.Should().Be("application/json");
    }

    [Test]
    public async Task Upload_WithoutQueue_KeepsTheEventPending()
    {
        var response = await _client.PostAsync("/api/documents", Form(Nfe(UnroutedKey)));
        var body = await response.Content.ReadFromJsonAsync<DocumentBody>();

        // Dois ciclos do publicador sem nenhuma fila ligada à exchange
        await Task.Delay(TimeSpan.FromSeconds(5));

        using var scope = _factory.Services.CreateScope();
        var messages = await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().OutboxMessages.ToListAsync();
        messages.Single(m => m.Payload.Contains(body!.Id.ToString())).SentAt.Should().BeNull();
    }

    [Test]
    public async Task Upload_WithWorkerRunning_AddsToTheDailySummary()
    {
        await WithWorkerAsync(async () =>
        {
            // 22h30 em -03:00 já é o dia seguinte em UTC; o resumo tem que contar no dia 2
            var xml = Samples.Read("nfse.xml")
                .Replace("2026-05-10T14:30:00-03:00", "2026-01-02T22:30:00-03:00")
                .Replace("<UF>PE</UF>", "<UF>AC</UF>");
            await _client.PostAsync("/api/documents", Form(xml));

            var summary = await WaitForSummaryAsync(new DateOnly(2026, 1, 2), "AC");
            summary.Should().BeEquivalentTo(new { Type = DocumentType.Nfse, Count = 1, TotalAmount = 800.00m });
        });
    }

    [Test]
    public async Task DailySummary_MessageFromRetryQueue_IsAdded()
    {
        await WithWorkerAsync(async () =>
        {
            var received = new DocumentReceived(Guid.CreateVersion7(), DocumentType.Cte, new DateTimeOffset(2026, 1, 4, 10, 0, 0, TimeSpan.FromHours(-3)), "AP", 50.00m);

            await PublishAsync(DocumentReceivedConsumer.RetryQueue(RetryDelays[0]), Guid.NewGuid().ToString(), JsonSerializer.SerializeToUtf8Bytes(received, OutboxMessage.JsonOptions));

            var summary = await WaitForSummaryAsync(new DateOnly(2026, 1, 4), "AP");
            summary.Should().BeEquivalentTo(new { Type = DocumentType.Cte, Count = 1, TotalAmount = 50.00m });
        });
    }

    [Test]
    public async Task DailySummary_UnreadableMessage_GoesToTheDeadLetterQueueWithoutRetries()
    {
        await WithWorkerAsync(async () =>
        {
            var messageId = Guid.NewGuid().ToString();

            await PublishAsync(DocumentReceivedConsumer.Queue, messageId, "não é JSON"u8.ToArray());

            var message = await WaitForDeadLetterAsync(messageId);
            message.BasicProperties.Headers![DocumentReceivedConsumer.RetryCountHeader].Should().Be(0);
        });
    }

    [Test]
    public async Task DailySummary_MessageThatKeepsFailing_GoesToTheDeadLetterQueueAfterTheRetries()
    {
        await WithWorkerAsync(async () =>
        {
            var messageId = Guid.NewGuid().ToString();
            // A coluna da UF tem 2 caracteres, então o banco recusa a soma em toda tentativa
            var received = new DocumentReceived(Guid.CreateVersion7(), DocumentType.Nfe, DateTimeOffset.UtcNow, "XYZ", 10.00m);

            await PublishAsync(DocumentReceivedConsumer.Queue, messageId, JsonSerializer.SerializeToUtf8Bytes(received, OutboxMessage.JsonOptions));

            var message = await WaitForDeadLetterAsync(messageId);
            message.BasicProperties.Headers![DocumentReceivedConsumer.RetryCountHeader].Should().Be(RetryDelays.Length);
        });
    }

    [Test]
    public async Task DailySummary_SameDocumentTwice_CountsOnce()
    {
        var documentId = Guid.CreateVersion7();
        var date = new DateOnly(2026, 1, 3);

        // A segunda chamada é o mesmo evento entregue de novo
        var added = new List<bool>();
        for (var i = 0; i < 2; i++)
        {
            using var scope = _factory.Services.CreateScope();
            added.Add(await scope.ServiceProvider.GetRequiredService<IDailySummaryRepository>()
                .AddAsync(documentId, date, DocumentType.Cte, "RR", 100.00m, CancellationToken.None));
        }

        added.Should().Equal(true, false);

        using var check = _factory.Services.CreateScope();
        var summary = await check.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().DailySummaries
            .SingleAsync(s => s.Date == date && s.IssuerUf == "RR");
        summary.Should().BeEquivalentTo(new { Count = 1, TotalAmount = 100.00m });
    }

    [Test]
    public async Task Summaries_ByDateAndUf_ReturnsTheTotals()
    {
        var date = new DateOnly(2026, 1, 6);
        using (var scope = _factory.Services.CreateScope())
        {
            var summaries = scope.ServiceProvider.GetRequiredService<IDailySummaryRepository>();
            await summaries.AddAsync(Guid.CreateVersion7(), date, DocumentType.Nfe, "SE", 100.00m, CancellationToken.None);
            await summaries.AddAsync(Guid.CreateVersion7(), date, DocumentType.Nfe, "SE", 50.00m, CancellationToken.None);
        }

        var items = await _client.GetFromJsonAsync<List<SummaryBody>>("/api/summaries?date=2026-01-06&issuerUf=se");

        items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Type = "Nfe", IssuerUf = "SE", Count = 2, TotalAmount = 150.00m });
    }

    [Test]
    public async Task Summaries_WithoutDate_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/summaries");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public void Startup_WithoutEncryptionKey_Fails()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("Encryption:XmlKey", ""));

        var act = () => factory.CreateClient();

        act.Should().Throw<OptionsValidationException>();
    }

    [Test]
    public async Task Startup_WithoutRabbitMq_WorkerKeepsTryingToConnect()
    {
        // Ninguém escuta na porta 1
        await using var worker = BuildWorker("amqp://guest:guest@localhost:1");
        var consumer = worker.GetServices<IHostedService>().OfType<DocumentReceivedConsumer>().Single();

        await consumer.StartAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromSeconds(1));

        consumer.ExecuteTask!.IsCompleted.Should().BeFalse();
        await consumer.StopAsync(CancellationToken.None);
    }

    [Test]
    public async Task Upload_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/documents", Form(Nfe(NfeKey)));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Upload_WithoutWriteScope_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("documents:read"));

        var response = await client.PostAsync("/api/documents", Form(Nfe(NfeKey)));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task List_FilteredByUf_PagesTheDocuments()
    {
        // Só os documentos deste teste têm emitente em MS
        await _client.PostAsync("/api/documents", Form(Nfe(ListedKey).Replace("<UF>PE</UF>", "<UF>MS</UF>")));
        await _client.PostAsync("/api/documents", Form(Nfe(OtherListedKey).Replace("<UF>PE</UF>", "<UF>MS</UF>")));

        var first = await _client.GetFromJsonAsync<PageBody>("/api/documents?issuerUf=ms&pageSize=1");
        var second = await _client.GetFromJsonAsync<PageBody>("/api/documents?issuerUf=ms&pageSize=1&page=2");

        first.Should().BeEquivalentTo(new { Page = 1, PageSize = 1, TotalCount = 2 });
        second!.Items.Should().ContainSingle();
        first!.Items.Concat(second.Items).Select(d => d.AccessKey).Should().BeEquivalentTo([ListedKey, OtherListedKey]);
    }

    [Test]
    public async Task List_IssuedAfterTheDocuments_ReturnsEmpty()
    {
        await _client.PostAsync("/api/documents", Form(Nfe(ListedKey).Replace("<UF>PE</UF>", "<UF>MS</UF>")));

        // A NF-e de exemplo foi emitida em 2026-05-10
        var page = await _client.GetFromJsonAsync<PageBody>("/api/documents?issuerUf=MS&issuedFrom=2026-05-11");

        page!.TotalCount.Should().Be(0);
    }

    [Test]
    public async Task List_FilteredByRecipient_ReturnsTheDocumentsIssuedToThem()
    {
        // Só a nota deste teste foi emitida para este CNPJ
        await _client.PostAsync("/api/documents", Form(Nfe(RecipientKey).Replace("<CNPJ>12345678000195</CNPJ>", "<CNPJ>98765432000198</CNPJ>")));

        var page = await _client.GetFromJsonAsync<PageBody>("/api/documents?recipientCpfCnpj=98.765.432/0001-98");

        page!.Items.Should().ContainSingle().Which.AccessKey.Should().Be(RecipientKey);
    }

    [Test]
    public async Task List_FilteredByAlphanumericCnpj_ReturnsTheDocument()
    {
        // Exemplo oficial da Receita para o CNPJ alfanumérico; o filtro vem formatado e em minúsculas
        await _client.PostAsync("/api/documents", Form(Nfe(AlphanumericRecipientKey).Replace("<CNPJ>12345678000195</CNPJ>", "<CNPJ>12ABC34501DE35</CNPJ>")));

        var page = await _client.GetFromJsonAsync<PageBody>("/api/documents?recipientCpfCnpj=12.abc.345/01de-35");

        page!.Items.Should().ContainSingle().Which.AccessKey.Should().Be(AlphanumericRecipientKey);
    }

    [Test]
    public async Task Get_SavedDocument_ReturnsTheFieldsAndTheVersion()
    {
        // Destinatário pessoa física: o detalhe mostra o CPF inteiro e o nome, a listagem não
        var upload = await _client.PostAsync("/api/documents", Form(Nfe(DetailKey).Replace("<CNPJ>12345678000195</CNPJ>", "<CPF>98765432100</CPF>")));
        var saved = await upload.Content.ReadFromJsonAsync<DocumentBody>();

        var response = await _client.GetAsync($"/api/documents/{saved!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.ETag.Should().NotBeNull();
        (await response.Content.ReadFromJsonAsync<DetailBody>()).Should().BeEquivalentTo(new
        {
            saved.Id,
            AccessKey = DetailKey,
            Number = "123",
            Series = "1",
            IssuerCpfCnpj = "11222333000181",
            IssuerName = "Empresa Exemplo Ltda",
            RecipientCpfCnpj = "98765432100",
            RecipientName = "Cliente Exemplo Ltda",
            TotalAmount = 1500.00m,
        });
    }

    [Test]
    public async Task GetXml_SavedDocument_ReturnsTheOriginalXml()
    {
        var xml = Nfe(XmlKey);
        var saved = await (await _client.PostAsync("/api/documents", Form(xml))).Content.ReadFromJsonAsync<DocumentBody>();

        var response = await _client.GetAsync($"/api/documents/{saved!.Id}/xml");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");
        response.Content.Headers.ContentDisposition!.FileName.Should().Be($"{XmlKey}.xml");
        (await response.Content.ReadAsStringAsync()).Should().Be(xml);
    }

    [Test]
    public async Task GetXml_DeletedOrMissingDocument_ReturnsGoneOrNotFound()
    {
        var saved = await (await _client.PostAsync("/api/documents", Form(Nfe(DeletedXmlKey)))).Content.ReadFromJsonAsync<DocumentBody>();
        await _client.DeleteAsync($"/api/documents/{saved!.Id}");

        var deleted = await _client.GetAsync($"/api/documents/{saved.Id}/xml");
        var missing = await _client.GetAsync($"/api/documents/{Guid.NewGuid()}/xml");

        deleted.StatusCode.Should().Be(HttpStatusCode.Gone);
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Delete_SavedDocument_KeepsItOutOfTheApi()
    {
        var xml = Nfe(DeletedKey).Replace("<UF>PE</UF>", "<UF>TO</UF>");
        var saved = await (await _client.PostAsync("/api/documents", Form(xml))).Content.ReadFromJsonAsync<DocumentBody>();

        var deleted = await _client.DeleteAsync($"/api/documents/{saved!.Id}");
        var deletedAgain = await _client.DeleteAsync($"/api/documents/{saved.Id}");
        var detail = await _client.GetAsync($"/api/documents/{saved.Id}");
        var list = await _client.GetFromJsonAsync<PageBody>("/api/documents?issuerUf=TO");
        var resent = await _client.PostAsync("/api/documents", Form(xml));

        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        deletedAgain.StatusCode.Should().Be(HttpStatusCode.NoContent);
        detail.StatusCode.Should().Be(HttpStatusCode.Gone);
        list!.TotalCount.Should().Be(0);
        resent.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Patch_WithTheCurrentVersion_ChangesOnlyTheStatus()
    {
        var saved = await (await _client.PostAsync("/api/documents", Form(Nfe(StatusKey)))).Content.ReadFromJsonAsync<DocumentBody>();
        var read = await _client.GetAsync($"/api/documents/{saved!.Id}");

        var changed = await Patch(saved.Id, "Checked", read.Headers.ETag);
        var stale = await Patch(saved.Id, "Received", read.Headers.ETag);
        var detail = await _client.GetFromJsonAsync<DetailBody>($"/api/documents/{saved.Id}");

        changed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        changed.Headers.ETag.Should().NotBe(read.Headers.ETag);
        stale.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
        detail.Should().BeEquivalentTo(new { Status = "Checked", AccessKey = StatusKey, TotalAmount = 1500.00m });
    }

    [Test]
    public async Task Patch_WithoutIfMatch_ReturnsPreconditionRequired()
    {
        var response = await Patch(Guid.CreateVersion7(), "Checked", etag: null);

        response.StatusCode.Should().Be((HttpStatusCode)StatusCodes.Status428PreconditionRequired);
    }

    [Test]
    public async Task Patch_DeletedDocument_ReturnsGone()
    {
        var saved = await (await _client.PostAsync("/api/documents", Form(Nfe(DeletedStatusKey)))).Content.ReadFromJsonAsync<DocumentBody>();
        var read = await _client.GetAsync($"/api/documents/{saved!.Id}");
        await _client.DeleteAsync($"/api/documents/{saved.Id}");

        var response = await Patch(saved.Id, "Checked", read.Headers.ETag);

        response.StatusCode.Should().Be(HttpStatusCode.Gone);
    }

    [Test]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        var response = await _client.DeleteAsync($"/api/documents/{Guid.CreateVersion7()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Delete_WithoutDeleteScope_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token($"{Scopes.Read} {Scopes.Write}"));

        var response = await client.DeleteAsync($"/api/documents/{Guid.CreateVersion7()}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Get_UnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/documents/{Guid.CreateVersion7()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [TestCase("pageSize=101")]
    [TestCase("page=0")]
    [TestCase("issuedFrom=2026-05-11&issuedTo=2026-05-10")]
    public async Task List_InvalidQuery_ReturnsBadRequest(string query)
    {
        var response = await _client.GetAsync($"/api/documents?{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task List_WithoutReadScope_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(Scopes.Write));

        var response = await client.GetAsync("/api/documents");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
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

    [Test]
    public async Task Upload_AboveTheLimit_ReturnsTooManyRequests()
    {
        await using var factory = _factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:UploadsPerMinute", "1"));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(Scopes.Write));

        // O limite conta o envio mesmo quando o arquivo é recusado
        await client.PostAsync("/api/documents", Form(""));
        var response = await client.PostAsync("/api/documents", Form(""));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull();
    }

    [Test]
    public async Task OpenApi_InDevelopment_ShowsTheDocumentAndTheScalarPage()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var page = await client.GetAsync("/scalar/v1");

        document.GetProperty("info").GetProperty("title").GetString().Should().Be("FiscalDocuments API");
        page.StatusCode.Should().Be(HttpStatusCode.OK);
        page.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [Test]
    public async Task OpenApi_Document_AsksForTheBearerToken()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString().Should().Be("bearer");
        document.GetProperty("security")[0].TryGetProperty("Bearer", out _).Should().BeTrue();
    }

    [Test]
    public async Task OpenApi_Upload_ListsTheErrorResponses()
    {
        using var client = _factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var responses = document.GetProperty("paths").GetProperty("/api/documents").GetProperty("post").GetProperty("responses");

        responses.EnumerateObject().Select(response => response.Name).Should()
            .BeEquivalentTo("200", "201", "400", "401", "403", "409", "413", "422", "429");
    }

    [Test]
    public async Task MigrateDatabase_ApiAndWorkerStartingTogether_BothFinish()
    {
        var connection = new NpgsqlConnectionStringBuilder(_postgresConnection)
        {
            Database = $"fiscal_migration_{Guid.NewGuid():N}",
        }.ConnectionString;
        await using var services = new ServiceCollection()
            .AddDbContext<FiscalDocumentsContext>(options => options.UseNpgsql(connection))
            .BuildServiceProvider();

        try
        {
            var migrate = () => Task.WhenAll(services.MigrateDatabaseAsync(), services.MigrateDatabaseAsync());

            await migrate.Should().NotThrowAsync();
        }
        finally
        {
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().Database.EnsureDeletedAsync();
        }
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

    private async Task<string> StartRabbitMqAsync()
    {
        try
        {
            _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine").Build();
            await _rabbitMq.StartAsync();
            return _rabbitMq.GetConnectionString();
        }
        catch (DockerUnavailableException)
        {
            // Sem Docker, usa o RabbitMQ local da conexão de desenvolvimento, num vhost só para os testes
            var development = new ConfigurationBuilder().AddJsonFile("appsettings.Development.json").Build();
            return new UriBuilder(development.GetConnectionString("RabbitMq")!) { Path = "fiscal-tests" }.Uri.ToString();
        }
    }

    // O publicador roda a cada 2 segundos; eventos de outros testes podem chegar antes
    private static async Task<BasicGetResult> WaitForEventAsync(IChannel channel, string queue, Guid documentId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);

        while (DateTime.UtcNow < deadline)
        {
            var message = await channel.BasicGetAsync(queue, autoAck: true);

            if (message is null)
            {
                await Task.Delay(200);
            }
            else if (Encoding.UTF8.GetString(message.Body.Span).Contains(documentId.ToString()))
            {
                return message;
            }
        }

        throw new TimeoutException($"O evento do documento {documentId} não chegou");
    }

    private async Task<DailySummary> WaitForSummaryAsync(DateOnly date, string uf)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);

        while (DateTime.UtcNow < deadline)
        {
            using var scope = _factory.Services.CreateScope();
            var summary = await scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>().DailySummaries
                .SingleOrDefaultAsync(s => s.Date == date && s.IssuerUf == uf);

            if (summary is not null)
            {
                return summary;
            }

            await Task.Delay(200);
        }

        throw new TimeoutException($"O resumo de {date} em {uf} não apareceu");
    }

    private async Task WithWorkerAsync(Func<Task> test)
    {
        await using var worker = BuildWorker(_rabbitMqConnection);
        var consumer = worker.GetServices<IHostedService>().OfType<DocumentReceivedConsumer>().Single();
        await consumer.StartAsync(CancellationToken.None);
        // O ExecuteAsync termina depois de declarar as filas e começar a consumir
        await consumer.ExecuteTask!;

        try
        {
            await test();
        }
        finally
        {
            await consumer.StopAsync(CancellationToken.None);
            await DeleteWorkerQueueAsync();
        }
    }

    // Monta o Worker do mesmo jeito que o Program dele, com as esperas curtas
    private ServiceProvider BuildWorker(string rabbitMqConnection)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:FiscalDocuments"] = _postgresConnection,
            ["ConnectionStrings:RabbitMq"] = rabbitMqConnection,
        };
        for (var i = 0; i < RetryDelays.Length; i++)
        {
            settings[$"DailySummary:RetryDelays:{i}"] = RetryDelays[i].ToString();
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddApplication()
            .AddInfrastructure(configuration)
            .AddDailySummaryConsumer()
            .BuildServiceProvider();
    }

    private async Task PublishAsync(string queue, string messageId, byte[] body)
    {
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
        await channel.BasicPublishAsync("", queue, mandatory: true, new BasicProperties { MessageId = messageId }, body);
    }

    private async Task<BasicGetResult> WaitForDeadLetterAsync(string messageId)
    {
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        var deadline = DateTime.UtcNow.AddSeconds(15);

        while (DateTime.UtcNow < deadline)
        {
            var message = await channel.BasicGetAsync(DocumentReceivedConsumer.DeadLetterQueue, autoAck: true);

            if (message is null)
            {
                await Task.Delay(200);
            }
            else if (message.BasicProperties.MessageId == messageId)
            {
                return message;
            }
        }

        throw new TimeoutException($"A mensagem {messageId} não chegou à fila de erro");
    }

    // A fila do Worker é durável; se ficar, o teste da fila ausente deixa de valer
    private async Task DeleteWorkerQueueAsync()
    {
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeleteAsync(DocumentReceivedConsumer.Queue);
    }

    private Task<IConnection> ConnectAsync() => new ConnectionFactory { Uri = new Uri(_rabbitMqConnection) }.CreateConnectionAsync();

    // Mesmo emissor e público que o dotnet user-jwts usa em desenvolvimento
    private static string Token(string scope) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = "dotnet-user-jwts",
        Audience = "http://localhost:5251",
        Claims = new Dictionary<string, object> { ["scope"] = scope },
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(SigningKey), SecurityAlgorithms.HmacSha256),
    });

    private Task<HttpResponseMessage> Patch(Guid id, string status, EntityTagHeaderValue? etag)
    {
        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/documents/{id}") { Content = JsonContent.Create(new { status }) };
        if (etag is not null)
        {
            request.Headers.IfMatch.Add(etag);
        }

        return _client.SendAsync(request);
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

    private sealed record DetailBody(
        Guid Id,
        string AccessKey,
        string? Number,
        string? Series,
        string IssuerCpfCnpj,
        string? IssuerName,
        string? RecipientCpfCnpj,
        string? RecipientName,
        decimal TotalAmount,
        string Status);

    private sealed record SummaryBody(string Type, string IssuerUf, int Count, decimal TotalAmount);

    private sealed record PageBody(List<DocumentBody> Items, int Page, int PageSize, int TotalCount);
}
