# 11. Autenticar com JWT

Data: 2026-11-29

## Status

Aceito

## Contexto

A API recebe documentos fiscais e vai listar, alterar e excluir. Sem autenticação, qualquer um que alcance a API pode ler ou excluir documentos

Cada instalação atende um tenant só: um escritório de contabilidade, com os documentos de todos os clientes dele

## Decisão

Exigir um token JWT nos endpoints de documentos e do resumo. O token é emitido por um provedor de identidade, configurado pela `Authority` e pela `Audience`, e a API só o valida

O escopo do token define a permissão: `documents:read` para consultar, `documents:write` para enviar e alterar, e `documents:delete` para excluir. Sem token a resposta é 401, e sem o escopo é 403

Em desenvolvimento, o token vem do `dotnet user-jwts`, que faz parte do SDK

## Consequências

Quem chama a API precisa pedir um token ao provedor antes

Todo usuário com `documents:read` vê todos os documentos da instalação. Atender vários escritórios na mesma instalação exige separar os dados por tenant
