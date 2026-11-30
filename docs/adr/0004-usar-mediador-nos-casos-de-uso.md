# 4. Usar mediador nos casos de uso

Data: 2026-11-29

## Status

Aceito

## Contexto

A API vai ter um caso de uso por operação: receber, listar, detalhar, atualizar e excluir documentos. Todos precisam registrar log, e escrever isso dentro de cada um repete o mesmo código

## Decisão

Usar o MediatR 12.5.0. Cada caso de uso vira um comando ou uma consulta com o seu handler, e o log fica num behavior, que roda antes e depois de qualquer handler

É a mesma biblioteca que o [eShop](https://github.com/dotnet/eShop) usa. O eShop é a aplicação de referência da Microsoft para .NET

A 12.5.0 é a última versão com licença Apache-2.0. A partir da 13, o MediatR pede uma chave de licença em produção e avisa no log quando ela falta

## Consequências

Um caso de uso novo já recebe log sem código a mais

Fica uma camada entre o endpoint e o handler. O endpoint envia o comando para o mediador, e para achar quem trata cada comando é preciso procurar pelo tipo dele

Essa versão não recebe mais novidades. Subir para a 13 pede uma chave, gratuita para empresas e pessoas com faturamento abaixo de US$ 5 milhões por ano
