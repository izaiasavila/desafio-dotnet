# FiscalDocuments

API em ASP.NET Core para receber XMLs de NF-e, CT-e e NFS-e (Padrão Nacional), guardar cada documento e gerar um resumo fiscal dele.

## Pré-requisitos

- .NET SDK 10 (versão no `global.json`)
- Docker ou PostgreSQL 15+

## Como rodar

### 1. Baixar o projeto

```bash
git clone https://github.com/izaiasavila/desafio-dotnet.git
cd desafio-dotnet
```

### 2. Subir o PostgreSQL

#### Opção A: Docker

```bash
docker compose up -d --wait
```

#### Opção B: PostgreSQL instalado

A conexão padrão aponta para `localhost:5432`. Se o seu PostgreSQL usa outra porta, outro usuário ou outra senha, guarde a sua conexão no user-secrets. O usuário precisa poder criar bancos, porque a API cria o banco na primeira vez:

```bash
dotnet user-secrets set "ConnectionStrings:FiscalDocuments" "Host=localhost;Port=5432;Database=fiscal_documents;Username=<usuario>;Password=<senha>" --project src/FiscalDocuments.Api
```

### 3. Criar a chave de cifra

A API cifra o XML antes de gravar e não sobe sem essa chave. Gere uma e guarde no user-secrets. No macOS e no Linux:

```bash
dotnet user-secrets set "Encryption:XmlKey" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
```

No Windows (PowerShell):

```powershell
$key = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($key)
dotnet user-secrets set "Encryption:XmlKey" ([Convert]::ToBase64String($key)) --project src/FiscalDocuments.Api
```

### 4. Rodar a API

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

A API sobe em `http://localhost:5251`. Na primeira vez, o `fail` sobre `__EFMigrationsHistory` no log é esperado: o banco ainda está vazio.

Para enviar a NF-e de exemplo, com dados fictícios:

```bash
curl -F "file=@docs/exemplos/nfe.xml" http://localhost:5251/api/documents
```

Resposta `201 Created`:

```json
{"id":"01a227fd-e334-7c80-804c-d74889866e18","type":"Nfe","accessKey":"26260511222333000181550010000001231123456789","created":true}
```

O mesmo arquivo de novo responde `200 OK` com o mesmo `id`. Outro XML com a mesma chave de acesso responde `409 Conflict`.

## Configuração

| Configuração | Variável de ambiente | Em desenvolvimento |
|---|---|---|
| `ConnectionStrings:FiscalDocuments` | `ConnectionStrings__FiscalDocuments` | `appsettings.Development.json` ou user-secrets |
| `Encryption:XmlKey` | `Encryption__XmlKey` | user-secrets (obrigatória) |

Fora do desenvolvimento, use as variáveis de ambiente.

## Testes

```bash
dotnet test
```

Com Docker, os testes sobem o próprio PostgreSQL. Sem Docker, usam o PostgreSQL local, no banco `fiscal_documents_tests`. Para outro servidor, defina a variável `FISCAL_TESTS_POSTGRES` com a conexão.

## Decisões de arquitetura

Cada decisão tem um registro (ADR) em [`docs/adr`](docs/adr), com o contexto e as consequências.

| ADR | Decisão | Em resumo |
|---|---|---|
| [1](docs/adr/0001-registrar-decisoes-de-arquitetura.md) | Registrar decisões de arquitetura | Cada decisão vira um ADR curto, versionado junto com o código |
| [2](docs/adr/0002-usar-camadas-com-inversao-de-dependencia.md) | Usar camadas com inversão de dependência | Api, Infrastructure, Application e Domain, com o Domain sem dependências |
| [3](docs/adr/0003-usar-postgresql.md) | Usar PostgreSQL | Índice único contra documentos duplicados. A listagem com filtros e o evento gravado na mesma transação do documento pedem um banco relacional |
| [4](docs/adr/0004-usar-mediador-nos-casos-de-uso.md) | Usar mediador nos casos de uso | Cada caso de uso é um comando com o seu handler, pelo MediatR |
| [5](docs/adr/0005-tratar-reenvio-de-documentos.md) | Tratar o reenvio de documentos | O mesmo XML responde 200 sem gravar de novo, e outro conteúdo com a mesma chave responde 409 |
| [6](docs/adr/0006-cifrar-o-xml-guardado.md) | Cifrar o XML guardado | AES-256-GCM, numa tabela separada dos dados do documento |
| [7](docs/adr/0007-publicar-eventos-com-outbox.md) | Publicar eventos com outbox | O evento é gravado na mesma transação do documento e publicado no RabbitMQ depois |
| [8](docs/adr/0008-identificar-o-documento-no-evento-pelo-id.md) | Identificar o documento no evento pelo id | O evento leva id, tipo, data de emissão, UF do emitente e valor, sem a chave de acesso nem o emitente |
| [9](docs/adr/0009-montar-o-resumo-diario-num-worker.md) | Montar o resumo diário num Worker | Segundo processo do mesmo sistema, com o mesmo banco. Fila durável, dia da emissão no fuso do documento, soma num único comando e cada documento somado uma vez só |

## Dados sensíveis

CPF, nome e endereço de pessoa física são dados pessoais pela LGPD. Guardar o documento fiscal é obrigação legal (art. 7º, II), então o XML fica inteiro e protegido assim:

- cifrado com AES-256-GCM, com o tipo e a chave de acesso como dado associado;
- numa tabela própria, que consultas e listagens não leem;
- com a chave de cifra fora do repositório, no user-secrets ou numa variável de ambiente;
- fora dos logs, que registram só o nome de cada comando.

## Possíveis melhorias

- Chave de cifra num KMS, como o Azure Key Vault, e troca de chave sem cifrar tudo de novo.
- XMLs num armazenamento de objetos, como o S3.
- Aceitar eventos dos documentos, como o cancelamento.
- Conferir o dígito verificador da chave de acesso.
