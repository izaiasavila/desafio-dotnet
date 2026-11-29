# 2. Usar camadas com inversão de dependência

Data: 2026-11-28

## Status

Aceito

## Contexto

A API recebe os XMLs, e mais adiante um consumidor de eventos vai gerar o resumo de cada documento. Os dois usam o mesmo modelo de documento e o mesmo banco, e as regras desse modelo precisam ser testadas sem banco nem fila

## Decisão

Separar a solução em quatro projetos, com as dependências apontando para o domínio: `Api -> Infrastructure -> Application -> Domain`

A Application define as interfaces de que precisa e a Infrastructure as implementa. O Domain não depende de nenhum outro projeto

## Consequências

Os testes do Domain e da Application rodam em memória

O consumidor de eventos vai usar a mesma Application e a mesma Infrastructure da API, então as regras e o acesso ao banco ficam num lugar só

São quatro projetos e várias interfaces para manter, e uma funcionalidade nova costuma passar por três ou quatro deles
