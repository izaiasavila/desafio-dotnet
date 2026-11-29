# FiscalDocuments

API em ASP.NET Core para receber XMLs de NF-e, CT-e e NFS-e (Padrão Nacional), guardar cada documento e gerar um resumo fiscal dele.

## Pré-requisitos

- .NET SDK 10 (a versão mínima está no `global.json`)
- PostgreSQL 15 ou superior
- Docker, opcional: sobe o PostgreSQL pelo compose e nos testes de integração

## Como rodar

Use um PostgreSQL 15+ instalado na máquina ou suba um com `docker compose up -d`. A conexão de desenvolvimento fica em `src/FiscalDocuments.Api/appsettings.Development.json` e já funciona com o compose. Para usar outro servidor ou outro usuário, passe a conexão por variável de ambiente:

```bash
export ConnectionStrings__FiscalDocuments="Host=localhost;Database=fiscal_documents;Username=<usuario>;Password=<senha>"
```

O usuário precisa poder criar bancos (`CREATEDB`). Depois rode a API, que cria o banco e as tabelas na primeira vez:

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

A API sobe em `http://localhost:5251`. Para enviar um XML:

```bash
curl -F "file=@nota.xml" http://localhost:5251/api/documents
```

## Testes

Com o Docker rodando, os testes de integração sobem um PostgreSQL num container. Sem Docker, eles usam o PostgreSQL local da conexão de desenvolvimento, num banco `fiscal_documents_tests` que é criado na primeira vez e tem os documentos apagados a cada execução:

```bash
dotnet test
```

Para usar outro servidor, aponte a variável `FISCAL_TESTS_POSTGRES` para ele:

```bash
export FISCAL_TESTS_POSTGRES="Host=localhost;Database=fiscal_documents_tests;Username=<usuario>;Password=<senha>"
dotnet test
```
