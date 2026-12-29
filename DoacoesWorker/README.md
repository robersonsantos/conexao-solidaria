# Doações Worker

Consome `DoacaoRecebidaEvent` do RabbitMQ, soma o valor ao total da campanha e registra a auditoria no MongoDB.
Não tem API de negócio: o host web só expõe saúde e métricas.

## Fluxo

1. Recebe a mensagem da fila `conexao.doacoes.processar` (exchange `conexao.doacao-recebida`).
2. Em uma transação no SQL Server, soma o valor em `Campanhas.ValorTotalArrecadado` e grava a linha em `Doacoes`.
3. Depois do commit, grava o documento em `auditoria_doacoes`, no MongoDB.

## Garantias

- **Sem duplicidade:** o id da doação é a chave de `Doacoes`. Uma entrega repetida desfaz a soma e só refaz a auditoria.
- **Sem perda:** em caso de erro há novas tentativas após 1 s, 5 s e 15 s. Esgotadas, a mensagem vai para
  `conexao.doacoes.processar_error`, de onde pode ser reenviada pela interface do RabbitMQ.
- **MongoDB fora do ar:** o total é atualizado mesmo assim. Se a queda durar mais que as tentativas, a mensagem fica na
  fila de erro e, ao ser reenviada, completa a auditoria sem somar de novo.
- Uma doação aceita com a campanha ativa é somada mesmo que a campanha seja encerrada antes do processamento.

As tabelas pertencem à CampanhasAPI, que aplica as migrations. Aqui não há migrations.

## Endpoints

| Rota | Conteúdo |
|---|---|
| `/health` | SQL Server, MongoDB e RabbitMQ |
| `/health/live` | Só o processo |
| `/metrics` | Prometheus, com `conexao_doacoes_processadas_total` e `conexao_valor_arrecadado_reais_total` |

## Variáveis de ambiente

Todas são obrigatórias; se faltar alguma, o Worker não sobe.

| Variável | Conteúdo |
|---|---|
| `ConnectionStrings__Campanhas` | SQL Server, banco `ConexaoSolidaria_Campanhas` |
| `MongoDb__ConnectionString`, `MongoDb__Database` | MongoDB da auditoria |
| `RabbitMQ__Host`, `RabbitMQ__Usuario`, `RabbitMQ__Senha` | Broker |

## Como testar

```powershell
dotnet test DoacoesWorker.slnx
docker build -t ghcr.io/robersonsantos/conexao-solidaria/doacoes-worker:latest .
```
