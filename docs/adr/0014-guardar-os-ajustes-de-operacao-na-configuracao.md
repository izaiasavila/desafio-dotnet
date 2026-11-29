# 14. Guardar os ajustes de operação na configuração

Data: 2026-11-29

## Status

Aceito

## Contexto

Alguns valores dependem da carga ou do ambiente, como o limite de envios por cliente e as esperas antes de processar de novo uma mensagem com falha. Outros fazem parte do contrato com quem usa o sistema: o tamanho máximo do arquivo, o tamanho máximo da página, os nomes das filas e os escopos do token

## Decisão

Os ajustes de operação ficam no `appsettings.json` do projeto que os usa, numa seção por assunto, lida por uma classe de opções do .NET. A aplicação confere os valores ao subir e não sobe com um valor inválido. Em produção, uma variável de ambiente troca o valor

O contrato fica em constantes no código

## Consequências

O valor em uso fica à vista no `appsettings.json`, e trocar não pede compilar de novo

Um ajuste novo pede a classe de opções, a seção no `appsettings.json` e a linha na tabela de configuração do README

Mudar o contrato pede uma versão nova do código, porque quebra quem já usa a API ou as filas

A espera de reconexão do Worker e o intervalo do outbox continuam fixos no código, porque nenhum ambiente precisou mudar
