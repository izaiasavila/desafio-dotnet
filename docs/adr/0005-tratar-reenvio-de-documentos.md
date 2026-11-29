# 5. Tratar o reenvio de documentos

Data: 2026-11-29

## Status

Aceito

## Contexto

O mesmo XML pode chegar mais de uma vez, quando o cliente repete o envio depois de um timeout ou quando dois sistemas mandam o mesmo arquivo. Também pode chegar um XML diferente com uma chave de acesso que já existe

Um documento autorizado não muda depois de emitido. Dois conteúdos para a mesma chave indicam que um deles não é o documento oficial

## Decisão

Identificar o documento pela chave de acesso e o conteúdo pelo SHA-256 dos bytes do XML, guardado junto com o documento

Uma chave nova é gravada e a resposta é 201. Se a chave já existe com o mesmo hash, nada é gravado e a resposta é 200, com o documento que já existe. Se o hash é diferente, a resposta é 409

O caso de uso procura a chave antes de gravar. Quando dois envios chegam ao mesmo tempo e o segundo bate no índice único, ele procura de novo e segue as mesmas regras

## Consequências

Reenviar o mesmo arquivo é seguro: o cliente recebe o mesmo id e nada fica duplicado

O hash é calculado sobre os bytes que chegaram. O mesmo documento salvo com outra indentação tem outro hash e recebe 409
