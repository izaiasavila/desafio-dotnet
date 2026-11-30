# 15. Limitar os envios por cliente

Data: 2026-11-29

## Status

Aceito

## Contexto

Cada envio lê o XML, cifra e grava o documento e o evento no banco. Um sistema com defeito que reenvia o mesmo lote sem parar ocupa o banco, e os envios dos outros clientes ficam mais lentos

## Decisão

Limitar o envio de documentos por cliente, identificado pela claim `sub` do token. O limite começa em 100 envios por minuto, contados em janelas fixas de um minuto, e fica em `RateLimiting:UploadsPerMinute` (ADR 14)

Acima do limite, a API responde 429 com o cabeçalho `Retry-After`, que diz em quantos segundos o cliente pode enviar de novo. As consultas não têm limite

## Consequências

O cliente que passa do limite recebe 429 antes de chegar ao banco, e os outros continuam enviando

Um escritório que importa um lote grande pode passar do limite. Ele espera o `Retry-After`, ou o limite sobe na configuração

A janela fixa deixa passar até o dobro do limite quando os envios se concentram na virada do minuto

Cada instância da API conta os próprios envios. Com várias instâncias, um limite único pede um contador compartilhado, como o Redis
