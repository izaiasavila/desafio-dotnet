# 7. Publicar eventos com outbox

Data: 2026-11-29

## Status

Aceito

## Contexto

Cada documento gravado gera um evento no RabbitMQ, que um consumidor usa para montar o resumo diário

O banco e o broker não participam da mesma transação. Se a API gravar o documento e cair antes de publicar, o documento fica de fora do resumo. Se publicar primeiro e a gravação falhar, o evento aponta para um documento que não existe

## Decisão

Gravar o evento na tabela `outbox_messages`, no mesmo `SaveChanges` do documento. Os dois são gravados juntos, ou nenhum é

Um serviço em segundo plano da API lê os eventos pendentes, publica cada um no RabbitMQ e só o marca como enviado depois que o broker confirma o recebimento (publisher confirms). Se nenhuma fila estiver ligada ao evento, o broker devolve a mensagem e ela continua pendente

## Consequências

Se o RabbitMQ estiver fora do ar ou sem fila para o evento, o upload continua funcionando e os eventos esperam no banco até poderem ser entregues

O evento sai depois da gravação, no próximo ciclo da busca

Se a API cair depois da confirmação do broker e antes de marcar o evento, ele é publicado de novo. Quem consome precisa aceitar o mesmo evento mais de uma vez

A tabela cresce com os eventos enviados e vai precisar de limpeza
