# 8. Identificar o documento no evento pelo id

Data: 2026-11-29

## Status

Aceito

## Contexto

Cada documento gravado gera um evento no RabbitMQ. A mensagem fica guardada na fila e aparece nos logs e no painel do broker, lugares onde nada é cifrado

A chave de acesso da NFS-e traz a inscrição federal do prestador, que é o CPF quando ele é pessoa física. A chave da NF-e de produtor rural também pode trazer CPF, e o CNPJ ou CPF do emitente tem o mesmo problema

## Decisão

O evento identifica o documento pelo id gerado na gravação e leva só o que o consumidor usa: tipo, data de emissão, UF do emitente e valor total

Nenhum campo que possa trazer CPF, nome ou endereço entra no evento. Um teste confere a lista exata de campos da mensagem publicada

## Consequências

A fila e os logs do consumidor não guardam dado pessoal

Quem precisar da chave de acesso ou do emitente busca o documento pelo id

Um campo novo no evento quebra o teste até entrar na lista, o que obriga a conferir se ele pode trazer dado pessoal
