# 16. Mostrar o XML e mais dados do documento

Data: 2026-11-29

## Status

Aceito

## Contexto

O detalhe mostra só os campos que a listagem usa para filtrar: tipo, chave de acesso, CPF ou CNPJ e UF do emitente, destinatário, valor, datas e status. Para conferir um documento, quem usa a API precisa também do número, da série, dos nomes e do próprio XML, e hoje nenhum endpoint devolve o XML guardado (ADR 6)

## Decisão

O detalhe decifra o XML guardado e lê dele, na hora, o número, a série e os nomes do emitente e do destinatário. Nada novo é gravado no banco

O XML inteiro sai decifrado em `GET /api/documents/{id}/xml`, como `application/xml` e com o nome `<chave de acesso>.xml`. Esse endpoint e o detalhe pedem o escopo `documents:read`, respondem 410 para documento excluído e registram no log o id do documento e quem pediu

## Consequências

Os nomes continuam só no XML cifrado. Quem lê o banco sem a chave de cifra não vê nenhum nome

Os documentos gravados antes desta mudança também mostram número, série e nomes, porque o XML deles está guardado

Cada consulta ao detalhe decifra e lê um XML de até 1 MB

A listagem não mostra número nem série, porque decifrar o XML de cada linha da página custaria caro. Filtrar por número pede gravar o número numa coluna

Quem tem `documents:read` lê o XML inteiro, com endereço e itens
