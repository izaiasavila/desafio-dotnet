# FiscalDocuments

API em ASP.NET Core para receber XMLs de NF-e, CT-e e NFS-e (Padrão Nacional), guardar cada documento e gerar um resumo fiscal dele.

## Pré-requisitos

- .NET SDK 10 (a versão mínima está no `global.json`)
- PostgreSQL 15 ou superior

## Como rodar

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

A API sobe em `http://localhost:5251`. Para enviar um XML:

```bash
curl -F "file=@nota.xml" http://localhost:5251/api/documents
```

## Testes

```bash
dotnet test
```
