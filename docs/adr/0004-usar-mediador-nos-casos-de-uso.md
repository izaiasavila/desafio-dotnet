# 4. Usar mediador nos casos de uso

Data: 2026-11-29

## Status

Aceito

## Contexto

A API vai ter um caso de uso por operação: receber, listar, detalhar, atualizar e excluir documentos. Todos precisam validar a entrada e registrar log, e escrever isso dentro de cada um repete o mesmo código

## Decisão

Usar o MediatR 13.1.0. Cada caso de uso vira um comando ou uma consulta com o seu handler, e a validação e o log ficam em behaviors, que rodam antes e depois de qualquer handler

É a mesma biblioteca, na mesma versão, que o [eShop](https://github.com/dotnet/eShop) usa. O eShop é a aplicação de referência da Microsoft para .NET

## Consequências

Um caso de uso novo já recebe validação e log sem código a mais

Fica uma camada entre o endpoint e o handler. O endpoint envia o comando para o mediador, e para achar quem trata cada comando é preciso procurar pelo tipo dele

O MediatR tem licença dupla desde a versão 13. Este projeto usa a licença comunitária, gratuita para empresas e pessoas com faturamento abaixo de US$ 5 milhões por ano
