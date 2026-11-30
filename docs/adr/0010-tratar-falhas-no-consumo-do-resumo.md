# 10. Tratar falhas no consumo do resumo

Data: 2026-11-29

## Status

Aceito

Alterado em parte pelo [ADR 14](0014-guardar-os-ajustes-de-operacao-na-configuracao.md): as esperas passaram para a configuração, com 10 segundos, 1 minuto e 5 minutos como padrão

## Contexto

Quando o Worker falha ao processar uma mensagem, ele a devolve para a fila `daily-summary` e o RabbitMQ a entrega de novo na hora. Se a falha não passar sozinha, esse ciclo nunca acaba. Descartar a mensagem não resolve: o evento já saiu do outbox e o documento ficaria fora do resumo

Se o RabbitMQ estiver fora do ar na subida, o Worker para

## Decisão

A primeira falha espera 10 segundos, a segunda 1 minuto e a terceira 5 minutos, cada uma numa fila de espera sem consumidor. O Worker publica a mensagem na fila de espera e só depois confirma a que recebeu. Quando o tempo acaba, o RabbitMQ devolve a mensagem para a `daily-summary`

Na quarta falha, ou logo na primeira se o evento não puder ser lido, a mensagem vai para a fila `daily-summary.dlq`. Ela fica lá até alguém corrigir a causa e movê-la de volta

Só o consumo tenta de novo. O acesso ao banco não repete por conta própria, senão as tentativas de cada camada se multiplicam

Na subida, o Worker tenta conectar ao RabbitMQ até conseguir. Se a conexão cair depois, o RabbitMQ.Client reconecta sozinho

## Consequências

Durante a espera a mensagem fica no RabbitMQ. O Worker segue com as outras mensagens e, se reiniciar, não perde essa

Uma falha que dura mais de 6 minutos deixa as mensagens na DLQ até alguém movê-las

Se o Worker cair entre publicar na fila de espera e confirmar, a mensagem chega duas vezes. A idempotência do ADR 9 cobre esse caso

Ainda não há alarme para mensagens na DLQ
