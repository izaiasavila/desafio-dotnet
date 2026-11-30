# 6. Cifrar o XML guardado

Data: 2026-11-29

## Status

Aceito

Alterado em parte pelo [ADR 16](0016-mostrar-o-xml-e-mais-dados-do-documento.md): o detalhe passou a decifrar o XML para ler número, série e nomes, e o XML sai em `GET /api/documents/{id}/xml`

## Contexto

O XML de um documento fiscal traz CPF ou CNPJ, nome, endereço e os valores da operação. CPF, nome e endereço de pessoa física são dados pessoais, e a LGPD exige medidas de segurança para eles. Sem cifra, quem tiver acesso ao banco lê tudo direto da tabela

Esses dados não podem ser tirados do arquivo, porque o XML assinado precisa ficar inteiro para valer como documento fiscal

## Decisão

Cifrar o XML com AES-256-GCM antes de gravar

Cada gravação usa um nonce novo, então o mesmo XML gera um conteúdo cifrado diferente a cada vez. Por isso o hash do reenvio é calculado sobre o XML original

O conteúdo cifrado fica numa tabela própria, para que consultas e listagens não carreguem o XML, e só é decifrado quando alguém pede

Se o conteúdo foi alterado ou cifrado com outra chave, a leitura dá erro. Como o tipo e a chave de acesso entram na cifra como dado associado, um conteúdo copiado de outro documento também dá erro

A chave de cifra fica fora do repositório, no user-secrets ou numa variável de ambiente, e a aplicação não sobe sem ela

## Consequências

Uma cópia do banco não expõe os documentos sem a chave de cifra

Rodar a API passa a exigir uma chave de cifra configurada, e essa chave precisa de backup: sem ela, os XMLs guardados não podem ser lidos

Trocar a chave exige cifrar de novo todos os XMLs guardados
