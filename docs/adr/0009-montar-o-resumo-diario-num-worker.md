# 9. Montar o resumo diário num Worker

Data: 2026-11-29

## Status

Aceito

## Contexto

O resumo diário soma, por dia, tipo de documento e UF do emitente, quantos documentos chegaram e o valor total. Ele é montado a partir do evento `DocumentReceived`, publicado no RabbitMQ a cada documento gravado (ADR 7)

O documento é gravado em UTC, mas o dia que vale é o da emissão no local de origem. Um documento emitido às 22h em Recife já cai no dia seguinte em UTC

O outbox pode publicar o mesmo evento duas vezes, e o RabbitMQ pode entregar a mesma mensagem de novo. Eventos do mesmo dia também podem chegar ao mesmo tempo

## Decisão

Consumir o evento no `FiscalDocuments.Worker`, um segundo processo do mesmo sistema, que lê a fila durável `daily-summary`. O Worker usa a mesma Application e a mesma Infrastructure da API (ADR 2): recebe a mensagem e manda um comando, como a API faz no upload

O dia do resumo vem da data de emissão com o fuso que veio no XML

Cada documento é somado uma vez só. Numa mesma transação, o Worker registra o id do documento em `summarized_documents` e soma no resumo com um `INSERT ... ON CONFLICT DO UPDATE`. Se o id já estava registrado, o evento é repetido e o resumo não muda. A mensagem só é confirmada no RabbitMQ depois da transação

## Consequências

Com o Worker parado, os eventos esperam na fila e o upload continua funcionando

Eventos repetidos não alteram o resumo, e eventos do mesmo dia processados juntos não se sobrescrevem

A tabela `summarized_documents` ganha uma linha por documento e vai precisar de limpeza, como o outbox

A API e o Worker dividem o banco e o contrato do evento, então são publicados juntos. Transformar o resumo num serviço independente exigiria um banco próprio e uma cópia do contrato em cada lado
