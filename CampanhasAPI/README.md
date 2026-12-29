# Campanhas API

Gestão das campanhas da ONG, painel público de transparência e recebimento de doações da **Conexão Solidária**.

A API não grava doações: ela valida, publica `DoacaoRecebidaEvent` no RabbitMQ e responde `202`. Quem soma o valor
à campanha é o **DoacoesWorker**. As migrations das tabelas `Campanhas` e `Doacoes` ficam aqui e rodam na subida.

## Endpoints

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| GET | `/api/transparencia/campanhas` | Público | Campanhas ativas, com meta e total arrecadado |
| GET | `/api/campanhas` e `/api/campanhas/{id}` | GestorONG | Todas as campanhas / detalhe |
| POST | `/api/campanhas` | GestorONG | Cria campanha (`201`) |
| PUT | `/api/campanhas/{id}` | GestorONG | Edita campanha; nunca altera o total arrecadado |
| POST | `/api/doacoes` | Doador | Recebe a doação (`202`); `409` se a campanha não aceita doações, `503` se o broker não responder em 5 s |
| GET | `/docs/campanhas` e `/docs/campanhas/v1.json` | Público | Swagger UI e documento OpenAPI |
| GET | `/health`, `/health/live`, `/metrics` | Público | Dependências, liveness e Prometheus |

Um `503` não garante que a doação foi descartada: se o broker a recebeu mas a confirmação se perdeu, ela será
processada, e uma nova tentativa do cliente será outra doação.

## Mensageria

Exchange `conexao.doacao-recebida` (fanout, durável) → fila `conexao.doacoes.processar` (durável, sem argumentos).
A API declara a exchange, a fila e o vínculo ao publicar, então doações feitas antes da primeira subida do Worker
ficam guardadas na fila.

## Variáveis de ambiente

Todas são obrigatórias; se faltar alguma, a API não sobe.

| Variável | Conteúdo |
|---|---|
| `ConnectionStrings__Campanhas` | SQL Server, banco `ConexaoSolidaria_Campanhas` |
| `Jwt__Chave` | Chave HS256 compartilhada com a Identidade API (mínimo 32 bytes) |
| `Jwt__Emissor`, `Jwt__Audiencia` | `ConexaoSolidaria-Identidade`, `ConexaoSolidaria` |
| `RabbitMQ__Host`, `RabbitMQ__Usuario`, `RabbitMQ__Senha` | Broker |

## Como testar

```powershell
dotnet test CampanhasAPI.slnx
docker build -t ghcr.io/robersonsantos/conexao-solidaria/campanhas-api:latest .
```

Requisições de exemplo: [ConexaoSolidaria.Campanhas.API.http](src/ConexaoSolidaria.Campanhas.API/ConexaoSolidaria.Campanhas.API.http).

Nova migration (`dotnet-ef` 10.0.16; não precisa de banco nem de credencial):

```powershell
$infra = "src/ConexaoSolidaria.Campanhas.Infrastructure"
dotnet ef migrations add NomeDaMigration -p $infra -s $infra -o Data/Migrations
```
