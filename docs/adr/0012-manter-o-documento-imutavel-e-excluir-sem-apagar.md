# 12. Manter o documento imutável e excluir sem apagar

Data: 2026-11-29

## Status

Aceito

## Contexto

Os dados de um documento vêm do XML autorizado: tipo, chave de acesso, emissão, emitente, UF e valor. Depois de emitido, o documento só se corrige com carta de correção, cancelamento ou outro documento

O XML precisa ser guardado pelo prazo legal, e o resumo diário somou o documento quando ele chegou (ADR 9)

Quem opera precisa marcar o que já conferiu e tirar da listagem o que não quer mais ver

## Decisão

Não alterar os dados fiscais depois da gravação. A atualização mexe só no status interno, recebido ou conferido, e exige o cabeçalho `If-Match` com a versão que o detalhe devolve no `ETag`. A versão é a coluna `xmin` do PostgreSQL. Sem `If-Match` a resposta é 428, e com uma versão antiga é 412

Excluir gravando a data em `DeletedAt`, sem apagar a linha nem o XML. A listagem não mostra documentos excluídos, o detalhe de um excluído responde 410 e excluir de novo responde 204

## Consequências

Reenviar um documento excluído responde 409 e não desfaz a exclusão

O resumo diário continua contando o documento excluído, porque ele foi recebido naquele dia

Quando duas pessoas editam o mesmo documento, a segunda recebe 412 e precisa ler de novo
