# FiscalDocuments

API em ASP.NET Core para receber XMLs de NF-e, CT-e e NFS-e (Padrão Nacional) e guardar cada documento. Cada documento gravado gera um evento no RabbitMQ, e um Worker soma os documentos num resumo diário por tipo e UF do emitente.

## Pré-requisitos

- .NET SDK 10 (versão no `global.json`)
- Docker, ou PostgreSQL 15+ e RabbitMQ 4 instalados
- Opcional: k6 ou Docker, para o teste de carga

## Como rodar

Os passos 1 a 4 deixam a API no ar. O passo 5 liga o resumo diário, e os passos 6 e 7 usam a API.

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

A configuração de desenvolvimento usa o usuário e a senha padrão de cada um, com o PostgreSQL 15+ em `localhost:5432` e o RabbitMQ 4 em `localhost:5672`.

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

### 4. Rodar a API

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

A API sobe em `http://localhost:5251`. Em desenvolvimento, a documentação fica em `http://localhost:5251/scalar` e a descrição OpenAPI em `/openapi/v1.json`. A API cria o banco e as tabelas na primeira vez, e por isso o `fail` sobre `__EFMigrationsHistory` no log é esperado.

A API precisa do PostgreSQL para subir. O RabbitMQ pode subir depois: os eventos ficam guardados no banco até a API conseguir publicar.

### 5. Rodar o Worker

Em outro terminal:

```bash
dotnet run --project src/FiscalDocuments.Worker
```

O Worker cria as filas e soma os documentos no resumo diário. Na primeira subida, ele também pode mostrar no log o `fail` sobre `__EFMigrationsHistory`, como a API. Sem ele, a API continua recebendo, listando, alterando e excluindo documentos, e só o resumo fica vazio. Enquanto o Worker não sobe pela primeira vez, a API avisa no log que não conseguiu publicar o outbox. Os eventos esperam no banco e entram no resumo assim que ele sobe.

### 6. Enviar um documento

A API só aceita chamadas com um token JWT (ADR 11). Em outro terminal, crie um token de desenvolvimento com os três escopos. No macOS e no Linux:

```bash
TOKEN=$(dotnet user-jwts create --project src/FiscalDocuments.Api --scope documents:read --scope documents:write --scope documents:delete --output token)
```

No Windows (PowerShell):

```powershell
$TOKEN = dotnet user-jwts create --project src/FiscalDocuments.Api --scope documents:read --scope documents:write --scope documents:delete --output token
```

O token vale por três meses. No Windows, use `curl.exe` nos comandos abaixo, porque no PowerShell 5 o `curl` é outro comando. No mesmo terminal, envie a NF-e de exemplo, com dados fictícios:

```bash
curl -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/nfe.xml" http://localhost:5251/api/documents
```

Resposta `201 Created`:

```json
{"id":"01a22976-2ed0-759d-bb59-c3113806b4a6","type":"Nfe","accessKey":"26260511222333000181550010000001231123456789","created":true}
```

O mesmo arquivo de novo responde `200 OK` com o mesmo `id`. Outro XML com a mesma chave de acesso responde `409 Conflict`. Em `docs/exemplos` também há um CT-e e uma NFS-e.

Cada cliente do token envia até 100 arquivos por minuto. Acima disso, a resposta é `429 Too Many Requests`, e o cabeçalho `Retry-After` diz em quantos segundos dá para enviar de novo (ADR 15).

Em poucos segundos o documento entra no resumo do dia da emissão:

```bash
curl -H "Authorization: Bearer $TOKEN" "http://localhost:5251/api/summaries?date=2026-05-10"
```

```json
[{"date":"2026-05-10","type":"Nfe","issuerUf":"PE","count":1,"totalAmount":1500.00}]
```

### 7. Consultar, alterar e excluir

A tela do Scalar, em `http://localhost:5251/scalar`, mostra cada endpoint com os parâmetros, as respostas e os erros, e faz as chamadas com o token do passo 6, colado em Authentication. As mesmas chamadas estão em `src/FiscalDocuments.Api/FiscalDocuments.Api.http`, para o VS Code (extensão REST Client) e o Visual Studio.

O detalhe mostra também o número, a série e os nomes do emitente e do destinatário, lidos do XML guardado, e `GET /api/documents/{id}/xml` baixa o XML como arquivo (ADR 16).

Os dados fiscais não mudam (ADR 12). A alteração troca só o status e pede no `If-Match` o `ETag` que o detalhe devolve. A exclusão guarda o documento, e o detalhe dele passa a responder `410`.

## Mensagens com falha

Se o Worker não conseguir somar um documento, ele tenta de novo depois de 10 segundos, 1 minuto e 5 minutos. Se ainda assim falhar, a mensagem vai para a fila `daily-summary.dlq` (ADR 10). No log do Worker, cada linha do processamento traz o id da mensagem (`=> Mensagem <id>`).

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
| `Authentication:Schemes:Bearer:Authority`, `ValidAudiences` e `ValidIssuer` | `Authentication__Schemes__Bearer__Authority` | API | `appsettings.Development.json` e `dotnet user-jwts` |
| `RateLimiting:UploadsPerMinute` | `RateLimiting__UploadsPerMinute` | API | `appsettings.json`, com 100 |
| `DailySummary:RetryDelays` | `DailySummary__RetryDelays__0`, `__1` e `__2` | Worker | `appsettings.json`, com 10 segundos, 1 minuto e 5 minutos |

Fora do desenvolvimento, use as variáveis de ambiente. A API e o Worker não sobem com um limite ou uma espera inválidos (ADR 14). Cada variável das esperas troca uma posição da lista, então mudar a quantidade de esperas pede mudar o `appsettings.json`.

No `appsettings.json` do Worker, o `Logging:Console:FormatterName` precisa ficar em `simple`. Sem ele, o .NET ignora o `IncludeScopes`, e o log perde o id da mensagem.

## Testes

```bash
dotnet test
```

São três projetos: os testes de unidade, os de integração e os de arquitetura. Os de arquitetura conferem que cada camada só depende das de dentro (ADR 2) e que os handlers e as consultas seguem o padrão do projeto. Com eles e com o teste de carga, abaixo, os dois opcionais do desafio estão feitos.

Os testes criam a própria chave de cifra e os próprios tokens, e não dependem dos passos 3 e 6. Com Docker, também sobem o próprio PostgreSQL e o próprio RabbitMQ.

Sem Docker, usam o PostgreSQL e o RabbitMQ locais com as conexões do `appsettings.Development.json`, no banco `fiscal_documents_tests` e no vhost `fiscal-tests`, para não misturar com o banco e as filas do Worker. Antes da primeira execução, crie o vhost (no Windows, pelo RabbitMQ Command Prompt). Troque `<usuario>` pelo usuário do seu RabbitMQ:

```bash
rabbitmqctl add_vhost fiscal-tests
rabbitmqctl set_permissions -p fiscal-tests <usuario> ".*" ".*" ".*"
```

Se o seu PostgreSQL ou RabbitMQ usa outro usuário ou outra senha, os testes não leem o user-secrets: defina `FISCAL_TESTS_POSTGRES` e `FISCAL_TESTS_RABBITMQ` com as conexões. Use um banco só para os testes, porque cada execução apaga os documentos dele.

## Teste de carga

O script `tests/load/fiscal-documents.js` mede o envio e as consultas com o k6. Antes, suba o Worker e a API em Release, com o limite de envios aumentado para o limite não interferir na medição. No macOS e no Linux:

```bash
RateLimiting__UploadsPerMinute=1000000 dotnet run -c Release --project src/FiscalDocuments.Api --launch-profile http
```

No Windows (PowerShell):

```powershell
$env:RateLimiting__UploadsPerMinute = 1000000; dotnet run -c Release --project src/FiscalDocuments.Api --launch-profile http
```

Com o token do passo 6, rode o k6 instalado:

```bash
k6 run -e TOKEN=$TOKEN -e SCENARIO=mixed tests/load/fiscal-documents.js
```

Ou pelo Docker, sem instalar o k6. No Linux, troque o `-e BASE_URL=...` por `--network host`, porque o `host.docker.internal` só existe no Docker Desktop:

```bash
docker run --rm -v "$PWD":/src -e TOKEN=$TOKEN -e SCENARIO=mixed -e BASE_URL=http://host.docker.internal:5251 grafana/k6:1.4.2 run /src/tests/load/fiscal-documents.js
```

O `SCENARIO` escolhe o que medir: `upload` (envio), `queries` (listagem, detalhe e resumo), `xml` (download do XML) ou `mixed` (os três juntos). Os cenários isolados rodam 20 usuários por 30 segundos, e o `mixed` divide 25 usuários entre os três. Cada um falha se mais de 1% das chamadas der erro ou se o p95 de um endpoint passar do limite do script. O cenário `ratelimit` roda com o limite normal: faz 150 envios e confere que passam 100 e o resto recebe 429.

Resultado na máquina de desenvolvimento, com a API em Release, o PostgreSQL e o RabbitMQ no Docker e cerca de 100 mil documentos no banco. Como tudo roda na mesma máquina, os números servem para comparar mudanças. Eles não medem a capacidade em produção. Os documentos do teste têm o mesmo emitente, a mesma UF e a mesma data, então a listagem com `issuerUf=PE` é o pior caso: o filtro bate com todas as linhas.

O p95 é o tempo dentro do qual 95% das chamadas responderam. Na coluna "sozinho", cada endpoint roda num cenário só dele. Na coluna "tudo junto", envios, consultas e downloads disputam a mesma CPU e o mesmo banco, e por isso o envio e a listagem ficam mais lentos:

| Endpoint | Sozinho (p95) | Tudo junto, cenário `mixed` (p95) |
|---|---|---|
| Envio | 13 ms, 2.396 envios/s | 20 ms |
| Listagem | 69 ms | 124 ms |
| Detalhe | 9 ms | 8 ms |
| Resumo | 8 ms | 8 ms |
| Download do XML | 5 ms, 6.964 downloads/s | 8 ms |

A primeira rodada mostrou o detalhe e o download do XML com p95 de 222 ms e 255 ms. A busca usava uma subconsulta com `Single`, que o EF traduzia num `ROW_NUMBER` sobre todos os XMLs guardados, e o tempo crescia com o banco. Com um `join` pela chave primária, os dois caíram para 9 ms e 5 ms.

## Decisões de arquitetura

Cada decisão tem um registro (ADR) em [`docs/adr`](docs/adr), com o contexto e as consequências.

| ADR | Decisão | Em resumo |
|---|---|---|
| [1](docs/adr/0001-registrar-decisoes-de-arquitetura.md) | Registrar decisões de arquitetura | Cada decisão vira um ADR curto, versionado junto com o código |
| [2](docs/adr/0002-usar-camadas-com-inversao-de-dependencia.md) | Usar camadas com inversão de dependência | Api, Infrastructure, Application e Domain, com o Domain sem dependências |
| [3](docs/adr/0003-usar-postgresql.md) | Usar PostgreSQL | Índice único contra documentos duplicados, filtros sobre campos de formato fixo e o evento gravado na mesma transação do documento. No MongoDB, essa transação pede um replica set |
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
| [14](docs/adr/0014-guardar-os-ajustes-de-operacao-na-configuracao.md) | Guardar os ajustes de operação na configuração | O limite de envios e as esperas do retry ficam no `appsettings.json`, conferidos na subida. O contrato da API e das filas fica no código |
| [15](docs/adr/0015-limitar-os-envios-por-cliente.md) | Limitar os envios por cliente | Limite de envios por minuto para cada cliente do token, em janela fixa. Acima dele, 429 com `Retry-After` |
| [16](docs/adr/0016-mostrar-o-xml-e-mais-dados-do-documento.md) | Mostrar o XML e mais dados do documento | O detalhe lê número, série e nomes do XML cifrado na hora, e o XML sai em `GET /api/documents/{id}/xml`, com `documents:read` |

## Pacotes

| Pacote | Versão | Licença | Uso |
|---|---|---|---|
| `Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore.*` e `Microsoft.Extensions.*` | 10.0.15 | MIT | API, autenticação, OpenAPI, migrations e Worker |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 | PostgreSQL | Acesso ao PostgreSQL |
| `RabbitMQ.Client` | 7.2.2 | Apache-2.0 ou MPL-2.0 | Publicação e consumo dos eventos |
| `MediatR` | 12.5.0 | Apache-2.0 | Comandos e consultas. A partir da 13, a licença é comercial e pede uma chave em produção (ADR 4) |
| `NUnit`, `NUnit3TestAdapter` e `NUnit.Analyzers` | 4.3.2, 5.0.0 e 4.7.0 | MIT | Testes |
| `FluentAssertions` | 7.2.2 | Apache-2.0 | Asserções dos testes. A partir da 8, a licença é comercial |
| `NSubstitute` e `NSubstitute.Analyzers.CSharp` | 6.2.0 e 1.0.17 | BSD-3-Clause e MIT | Dublês nos testes de unidade |
| `Microsoft.NET.Test.Sdk` e `coverlet.collector` | 17.14.0 e 6.0.4 | MIT | Execução dos testes e cobertura |
| `Scalar.AspNetCore` | 2.21.0 | MIT | Tela da documentação da API, só em desenvolvimento |
| `Testcontainers.PostgreSql` e `Testcontainers.RabbitMq` | 4.17.0 | MIT | PostgreSQL e RabbitMQ nos testes de integração |
| `NetArchTest.Rules` | 1.3.2 | MIT | Testes de arquitetura |

O teste de carga usa o k6 1.4.2 (AGPL-3.0), como ferramenta externa, pela imagem `grafana/k6` ou instalado.

As imagens do `docker-compose.yml` são `postgres:17-alpine` e `rabbitmq:4-management-alpine`.

## Dados sensíveis

CPF, nome e endereço de pessoa física são dados pessoais pela LGPD (Lei 13.709/2018). O documento fiscal precisa ser guardado até a prescrição dos tributos (art. 195 do Código Tributário Nacional), e a LGPD permite tratar dados pessoais para cumprir uma obrigação legal (art. 7º, II). Por isso o XML fica inteiro e protegido assim:

- cifrado com AES-256-GCM, com o tipo e a chave de acesso como dado associado;
- numa tabela própria, que a listagem não lê. Só o detalhe e o download do XML decifram o conteúdo;
- com a chave de cifra fora do repositório, no user-secrets ou numa variável de ambiente;
- fora dos logs, que registram só o nome de cada comando, os ids do documento e do evento e quem leu o detalhe ou baixou o XML.

O evento publicado no RabbitMQ não leva a chave de acesso nem o emitente, que podem trazer CPF (ADR 8). O CPF ou CNPJ do emitente e do destinatário fica em colunas sem cifra, porque a listagem filtra por eles. Na listagem, o CPF aparece mascarado (`***.456.789-**`, o formato da CGU) e só o detalhe mostra o número inteiro (ADR 13). Os nomes não ficam em colunas: o detalhe lê do XML cifrado a cada consulta. O XML inteiro, com endereço e itens, sai para qualquer token com `documents:read` (ADR 16).

## Possíveis melhorias

- Chave de cifra num cofre de chaves, como o Azure Key Vault. Hoje, trocar a chave obriga a cifrar de novo todos os XMLs.
- XMLs num armazenamento de arquivos, como o S3, para o banco e o backup não crescerem junto com eles.
- Separar os dados por tenant. Hoje cada instalação atende um só (ADR 11), e dois tenants na mesma instalação veriam os documentos um do outro.
- Um provedor de identidade, como o Keycloak, no `docker-compose.yml`. Hoje o token vem do `dotnet user-jwts`, que só funciona na máquina de quem roda a API.
- Aceitar eventos dos documentos, como o cancelamento. Hoje a API recusa o XML de evento, e o documento cancelado continua no resumo.
- Conferir o dígito verificador da chave de acesso. Hoje a API confere só o formato.
- Restaurar um documento excluído, com `POST /api/documents/{id}/restore`. Hoje ele não volta, e reenviar o XML responde 409.
- Gravar o remetente e o tomador do CT-e, para achar o frete pago por um cliente (ADR 13).
- Um escopo próprio para baixar o XML, para um sistema poder ver a listagem e o detalhe sem receber o XML inteiro.
- Baixar vários XMLs num ZIP e achar o documento pela chave de acesso, como faz a API da SIEG. Hoje o download é de um documento por vez, pelo id.
- Sincronização incremental, que devolve os documentos recebidos depois de um id. O id já é ordenado pelo tempo (UUID v7), e hoje quem integra precisa listar por data.
- Endpoints de saúde (`/health`), para o Docker ou o Kubernetes reiniciarem a API e o Worker quando eles perderem o PostgreSQL ou o RabbitMQ.
- Contar o limite de envios num lugar compartilhado, como o Redis. Hoje cada instância da API conta separado.
- Alarme quando uma mensagem chegar na fila de erro. Hoje ela fica parada até alguém abrir o painel do RabbitMQ.
- Paginar a listagem por cursor. Hoje a contagem do total percorre todas as linhas que batem com o filtro, e com um filtro pouco seletivo, como só a UF, numa base grande, ela custa mais que a própria página (9 ms contra 0,02 ms com 129 mil documentos). O cursor tira a contagem e o `OFFSET`.
- Variação aleatória (jitter) nas esperas, para mensagens que falharam juntas não voltarem todas ao mesmo tempo.
- Limpeza diária do outbox e dos registros de documentos já somados. Hoje as duas tabelas só crescem.
