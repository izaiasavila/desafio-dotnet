# 3. Usar PostgreSQL

Data: 2026-11-29

## Status

Aceito

Alterado em parte pelo [ADR 6](0006-cifrar-o-xml-guardado.md): o XML passou a ser gravado cifrado, numa tabela própria

## Contexto

Cada documento recebido precisa ser gravado uma vez só, mesmo que o mesmo XML chegue de novo. A listagem filtra por data de emissão, CNPJ e UF, com paginação. Mais adiante, cada documento gravado vai gerar um evento para o RabbitMQ, e os dois precisam ser salvos juntos

O XML original também fica guardado, porque é o arquivo assinado que vale como documento fiscal

## Decisão

Usar PostgreSQL com EF Core

A outra opção do desafio era o MongoDB. Os campos que a listagem filtra têm formato fixo, lido do XML, e o documento e o evento precisam ser gravados juntos. No MongoDB, gravar os dois juntos pede uma transação com vários documentos, que só funciona num replica set, mesmo com um nó só na máquina de desenvolvimento. No PostgreSQL, o EF Core grava os dois no mesmo `SaveChanges`

A chave de acesso tem índice único junto com o tipo do documento. O XML vai numa coluna `bytea`, com os bytes do jeito que chegaram

## Consequências

Dois uploads do mesmo documento ao mesmo tempo não geram duas linhas, porque o índice único barra o segundo

O documento e o evento podem ser gravados na mesma transação, com uma tabela de outbox

O banco cresce junto com os XMLs. Se o volume ficar alto, os arquivos podem ir para um armazenamento de objetos, como o S3, e o banco guarda só a referência
