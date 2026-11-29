# 13. Guardar o destinatário do documento

Data: 2026-11-29

## Status

Aceito

## Contexto

O escritório atende vários clientes (ADR 11), e cada cliente aparece nos documentos de dois jeitos: como emitente, nas notas que emitiu, e como destinatário, nas notas que emitiram para ele. A listagem só filtra pelo emitente, então as notas recebidas pelo cliente ficam de fora

O destinatário muda de nome conforme o tipo: `dest` na NF-e e no CT-e, e `toma`, o tomador do serviço, na NFS-e. Na NFS-e ele pode faltar

## Decisão

Gravar o CPF ou CNPJ do destinatário numa coluna própria, lida do XML no upload e vazia quando o documento não tem destinatário. A listagem ganha o filtro `recipientCpfCnpj`

Como o do emitente, o CPF do destinatário aparece mascarado na listagem e inteiro só no detalhe

## Consequências

Para ver todas as notas de um cliente, quem chama faz duas consultas, uma pelo emitente e outra pelo destinatário

O CPF do destinatário fica numa coluna sem cifra, para poder ser filtrado, como o do emitente

No CT-e, o remetente e o tomador do frete não são gravados, e o tomador pode ser o cliente que paga o frete

Documentos gravados antes desta mudança ficam sem destinatário
