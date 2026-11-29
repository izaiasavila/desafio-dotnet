# FiscalDocuments

API em ASP.NET Core para receber XMLs de NF-e, CT-e e NFS-e (Padrão Nacional) e guardar cada documento. Cada documento gravado gera um evento no RabbitMQ, e um Worker soma os documentos num resumo diário por tipo e UF do emitente.

## Pré-requisitos

- .NET SDK 10 (versão no `global.json`)
- Docker, ou PostgreSQL 15+ e RabbitMQ 4 instalados

## Como rodar

### 1. Baixar o projeto

```bash
git clone https://github.com/izaiasavila/desafio-dotnet.git
cd desafio-dotnet
```

### 2. Subir o PostgreSQL e o RabbitMQ

#### Opção A: Docker

```bash
docker compose up -d --wait
```

O painel do RabbitMQ fica em `http://localhost:15672`. O usuário e a senha são os do `docker-compose.yml` (`RABBITMQ_USER` e `RABBITMQ_PASSWORD`, com o padrão da imagem oficial).

#### Opção B: PostgreSQL e RabbitMQ instalados

Instale o PostgreSQL 15+ e o RabbitMQ 4. A configuração padrão usa `localhost:5432` para o PostgreSQL e `localhost:5672` para o RabbitMQ.

Se o seu PostgreSQL usa outra porta, outro usuário ou outra senha, guarde a conexão no user-secrets da API e do Worker. O usuário precisa poder criar bancos, porque a aplicação cria o banco na primeira vez:

```bash
dotnet user-secrets set "ConnectionStrings:FiscalDocuments" "Host=localhost;Port=5432;Database=fiscal_documents;Username=<usuario>;Password=<senha>" --project src/FiscalDocuments.Api
dotnet user-secrets set "ConnectionStrings:FiscalDocuments" "Host=localhost;Port=5432;Database=fiscal_documents;Username=<usuario>;Password=<senha>" --project src/FiscalDocuments.Worker
```

Se o seu RabbitMQ usa outro endereço, outro usuário ou outra senha:

```bash
dotnet user-secrets set "ConnectionStrings:RabbitMq" "amqp://<usuario>:<senha>@<host>:5672" --project src/FiscalDocuments.Api
dotnet user-secrets set "ConnectionStrings:RabbitMq" "amqp://<usuario>:<senha>@<host>:5672" --project src/FiscalDocuments.Worker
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

### 4. Rodar o Worker

```bash
dotnet run --project src/FiscalDocuments.Worker
```

O Worker cria as tabelas e as filas que usa, se ainda não existirem. Se o RabbitMQ estiver fora do ar, ele espera. Na primeira vez, o `fail` sobre `__EFMigrationsHistory` no log é esperado: o banco ainda está vazio.

### 5. Rodar a API

Em outro terminal:

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

A API sobe em `http://localhost:5251`.

### 6. Enviar um documento

Em outro terminal, envie a NF-e de exemplo, com dados fictícios:

```bash
curl -F "file=@docs/exemplos/nfe.xml" http://localhost:5251/api/documents
```

Resposta `201 Created`:

```json
{"id":"01a227fd-e334-7c80-804c-d74889866e18","type":"Nfe","accessKey":"26260511222333000181550010000001231123456789","created":true}
```

O mesmo arquivo de novo responde `200 OK` com o mesmo `id`. Outro XML com a mesma chave de acesso responde `409 Conflict`. Em `docs/exemplos` também há um CT-e e uma NFS-e.

Em poucos segundos o documento entra no resumo do dia da emissão. Com o Docker:

```bash
docker compose exec postgres psql -U postgres -d fiscal_documents -c 'select * from daily_summaries;'
```

Sem Docker, rode o mesmo `select` no `psql` do seu PostgreSQL.

```
    Date    | Type | IssuerUf | Count | TotalAmount
------------+------+----------+-------+-------------
 2026-05-10 | Nfe  | PE       |     1 |     1500.00
```

## Mensagens com falha

Se o Worker não conseguir somar um documento, ele tenta de novo depois de 10 segundos, 1 minuto e 5 minutos. Se ainda assim falhar, a mensagem vai para a fila `daily-summary.dlq` (ADR 10).

Para reprocessar, corrija a causa e mova as mensagens de volta para a fila `daily-summary` pelo painel do RabbitMQ. Antes, ligue o plugin shovel:

```bash
docker compose exec rabbitmq rabbitmq-plugins enable rabbitmq_shovel rabbitmq_shovel_management
```

Sem Docker, rode o mesmo `rabbitmq-plugins enable` (no Windows, pelo RabbitMQ Command Prompt). No painel, abra a fila `daily-summary.dlq` e use "Move messages" com o destino `daily-summary`.

## Configuração

| Configuração | Variável de ambiente | Usada por | Em desenvolvimento |
|---|---|---|---|
| `ConnectionStrings:FiscalDocuments` | `ConnectionStrings__FiscalDocuments` | API e Worker | `appsettings.Development.json` ou user-secrets |
| `ConnectionStrings:RabbitMq` | `ConnectionStrings__RabbitMq` | API e Worker | `appsettings.Development.json` ou user-secrets |
| `Encryption:XmlKey` | `Encryption__XmlKey` | API | user-secrets (obrigatória) |

Fora do desenvolvimento, use as variáveis de ambiente.

## Testes

```bash
dotnet test
```

Com Docker, os testes sobem o próprio PostgreSQL e o próprio RabbitMQ.

Sem Docker, usam o PostgreSQL e o RabbitMQ locais, no banco `fiscal_documents_tests` e no vhost `fiscal-tests`, para não misturar com o banco e as filas do Worker. Antes da primeira execução, crie o vhost (no Windows, pelo RabbitMQ Command Prompt). Se o seu usuário não for `guest`, troque no segundo comando:

```bash
rabbitmqctl add_vhost fiscal-tests
rabbitmqctl set_permissions -p fiscal-tests guest ".*" ".*" ".*"
```

Opcional: para usar outros servidores, defina `FISCAL_TESTS_POSTGRES` e `FISCAL_TESTS_RABBITMQ` com as conexões.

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
| [10](docs/adr/0010-tratar-falhas-no-consumo-do-resumo.md) | Tratar falhas no consumo do resumo | Três esperas em filas do RabbitMQ (10 segundos, 1 minuto e 5 minutos) e depois a fila de erro. Só o consumo tenta de novo, e o Worker espera o RabbitMQ na subida |
| [11](docs/adr/0011-autenticar-com-jwt.md) | Autenticar com JWT | A API valida o token e o escopo: `documents:read` para consultar, `documents:write` para enviar e alterar, e `documents:delete` para excluir |
| [12](docs/adr/0012-manter-o-documento-imutavel-e-excluir-sem-apagar.md) | Manter o documento imutável e excluir sem apagar | Só o status interno muda, com ETag e If-Match. A exclusão guarda a linha, e o detalhe de um excluído responde 410 |
| [13](docs/adr/0013-guardar-o-destinatario-do-documento.md) | Guardar o destinatário do documento | O CPF/CNPJ de quem recebe a nota (`dest` ou `toma`) é gravado e filtrável, para achar as notas que emitiram para um cliente |

## Dados sensíveis

CPF, nome e endereço de pessoa física são dados pessoais pela LGPD. Guardar o documento fiscal é obrigação legal (art. 7º, II), então o XML fica inteiro e protegido assim:

- cifrado com AES-256-GCM, com o tipo e a chave de acesso como dado associado;
- numa tabela própria, que consultas e listagens não leem;
- com a chave de cifra fora do repositório, no user-secrets ou numa variável de ambiente;
- fora dos logs, que registram só o nome de cada comando e os ids do documento e do evento.

O evento publicado no RabbitMQ não leva a chave de acesso nem o emitente, que podem trazer CPF (ADR 8). O CNPJ ou CPF do emitente fica numa coluna sem cifra, porque a listagem vai filtrar por ele.

## Possíveis melhorias

- Chave de cifra num KMS, como o Azure Key Vault, e troca de chave sem cifrar tudo de novo.
- XMLs num armazenamento de objetos, como o S3.
- Aceitar eventos dos documentos, como o cancelamento.
- Conferir o dígito verificador da chave de acesso.
- Alarme quando chegar mensagem na fila de erro.
- Variação aleatória (jitter) nas esperas, para mensagens que falharam juntas não voltarem todas ao mesmo tempo.
- Uma tarefa diária que apague os eventos já enviados do outbox e os registros antigos dos documentos já somados no resumo.
