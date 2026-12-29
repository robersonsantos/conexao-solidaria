# Conexão Solidária

[![CI](https://github.com/robersonsantos/conexao-solidaria/actions/workflows/ci.yml/badge.svg)](https://github.com/robersonsantos/conexao-solidaria/actions/workflows/ci.yml)

MVP da plataforma de campanhas e doações da ONG Esperança Solidária. Hackathon 11NETT, FIAP, Grupo 90.

O gestor da ONG cadastra campanhas, o doador faz a doação e o público acompanha o total arrecadado. A doação é
processada de forma assíncrona: a API publica um evento no RabbitMQ e um Worker atualiza o total.

![Diagrama de arquitetura](docs/arquitetura.svg)

| Componente | Papel | Tecnologia |
|---|---|---|
| [IdentidadeAPI](IdentidadeAPI) | Login JWT, perfis `GestorONG` e `Doador`, cadastro de doador | .NET 10, SQL Server |
| [CampanhasAPI](CampanhasAPI) | Campanhas, painel público, recebimento da doação | .NET 10, SQL Server, RabbitMQ |
| [DoacoesWorker](DoacoesWorker) | Consome a fila, soma o total e grava a auditoria | .NET 10, SQL Server, MongoDB |
| [k8s](k8s) | Kong, RabbitMQ, bancos, Prometheus, Grafana e Zabbix | Kubernetes, Kustomize |

Outros documentos: [justificativa dos bancos de dados (PDF)](docs/justificativa-bancos.pdf) e
[roteiro do vídeo](docs/roteiro-video.md).

## Como executar

### 1. Pré-requisitos

- Windows com [Docker Desktop](https://www.docker.com/products/docker-desktop/) e cerca de 8 GB de memória para o Docker.
- Kubernetes ligado: Docker Desktop > Settings > Kubernetes > *Enable Kubernetes*.
- Portas 8000, 3000, 8081 e 15672 livres.
- Git. O .NET SDK só é necessário para rodar os testes fora do Docker.

### 2. Subir

```powershell
git clone https://github.com/robersonsantos/conexao-solidaria.git
cd conexao-solidaria
powershell -ExecutionPolicy Bypass -File .\scripts\subir.ps1
```

O script cria `k8s/.env` com senhas aleatórias, aplica os manifestos e espera tudo ficar pronto. As imagens vêm do
GitHub Container Registry. Para gerá-las na sua máquina, acrescente `-Construir`.

<details>
<summary>Sem o script (Linux, macOS ou outro cluster)</summary>

```bash
cp k8s/.env.example k8s/.env      # troque as senhas
kubectl config use-context docker-desktop
kubectl apply -k k8s
kubectl get pods -n conexao-solidaria --watch
```

Em clusters sem suporte a `LoadBalancer`, use `kubectl port-forward -n conexao-solidaria svc/kong 8000:8000`
(e o mesmo para `grafana` 3000, `zabbix-web` 8081 e `rabbitmq-management` 15672).
</details>

### 3. Acessar

| O quê | Endereço | Credenciais em `k8s/.env` |
|---|---|---|
| Swagger da Identidade | http://localhost:8000/docs/identidade | `GESTOR_EMAIL` / `GESTOR_SENHA` |
| Swagger das Campanhas | http://localhost:8000/docs/campanhas | token obtido no login |
| Painel público | http://localhost:8000/api/transparencia/campanhas | nenhuma |
| RabbitMQ | http://localhost:15672 | `RABBITMQ_USER` / `RABBITMQ_PASSWORD` |
| Grafana | http://localhost:3000 | `admin` / `GRAFANA_PASSWORD` |
| Zabbix | http://localhost:8081 | `Admin` / `ZABBIX_PASSWORD` |

O Zabbix é configurado por uma tarefa que roda a cada 2 minutos; na primeira subida, espere esse tempo antes de entrar.

### 4. Testar o fluxo completo

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\demo.ps1               # fluxo completo
powershell -ExecutionPolicy Bypass -File .\scripts\demo.ps1 -MostrarFila  # pausa com a mensagem parada na fila
```

Ou manualmente, pelo Swagger:

1. `POST /api/autenticacao` com o gestor. Copie o `token` e use o botão *Authorize* no Swagger das Campanhas.
2. `POST /api/campanhas`:
   ```json
   {
     "titulo": "Natal Solidário",
     "descricao": "Cestas básicas e brinquedos",
     "dataInicio": "2026-12-01T00:00:00-03:00",
     "dataFim": "2027-12-31T23:59:59-03:00",
     "metaFinanceira": 10000,
     "status": "Ativa"
   }
   ```
3. `POST /api/doadores` com `nomeCompleto`, `email`, `cpf` válido e `senha`. Depois faça login com o doador.
4. Com o token do doador, `POST /api/doacoes`: `{ "idCampanha": "<id>", "valorDoacao": 150 }`. A resposta é `202`.
5. `GET /api/transparencia/campanhas` mostra o total atualizado pelo Worker.

### 5. Remover

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\derrubar.ps1   # apaga também os dados
```

## Requisitos do enunciado

| Requisito | Onde está |
|---|---|
| JWT com os perfis `GestorONG` e `Doador` | [AutenticacaoController](IdentidadeAPI/src/ConexaoSolidaria.Identidade.API/Controllers/AutenticacaoController.cs) |
| Gestão de campanhas só para `GestorONG` | [CampanhasController](CampanhasAPI/src/ConexaoSolidaria.Campanhas.API/Controllers/CampanhasController.cs) |
| Data de término futura e meta maior que zero | [Campanha](CampanhasAPI/src/ConexaoSolidaria.Campanhas.Domain/Entities/Campanha.cs) |
| Cadastro com e-mail único, CPF validado e senha em BCrypt | [Usuario](IdentidadeAPI/src/ConexaoSolidaria.Identidade.Domain/Entities/Usuario.cs) |
| Painel público só com campanhas ativas | [TransparenciaController](CampanhasAPI/src/ConexaoSolidaria.Campanhas.API/Controllers/TransparenciaController.cs) |
| Doação recusada em campanha encerrada ou cancelada | [DoacaoService](CampanhasAPI/src/ConexaoSolidaria.Campanhas.Application/Services/DoacaoService.cs) |
| A API publica `DoacaoRecebidaEvent` e não altera o total | [DoacaoPublisher](CampanhasAPI/src/ConexaoSolidaria.Campanhas.Infrastructure/Messaging/DoacaoPublisher.cs) |
| O Worker consome a fila e atualiza o total | [DoacaoRepository](DoacoesWorker/src/ConexaoSolidaria.Doacoes.Infrastructure/Repositories/DoacaoRepository.cs) |
| Kubernetes: Deployments, Services e ConfigMaps | [k8s](k8s) e a pasta `k8s` de cada serviço |
| `/health` e `/metrics`, Grafana e Zabbix | [k8s/observabilidade](k8s/observabilidade) |
| CI a cada push na `main`, com build e imagem Docker | [ci.yml](.github/workflows/ci.yml) |
| Bônus: testes de unidade no CI | pasta `tests` de cada serviço |
| Bônus: API Gateway | [kong.yml](k8s/kong/kong.yml) |

## Decisões

- **Doação sem perda e sem duplicidade.** O RabbitMQ pode entregar a mesma mensagem mais de uma vez. O Worker registra a
  doação e soma o total na mesma transação, usando o id da doação como chave: repetições não somam de novo. Falhas têm
  três novas tentativas e, depois, a mensagem vai para a fila `conexao.doacoes.processar_error`.
- **RabbitMQ fora do ar.** A API responde `503` em cerca de 5 segundos, em vez de confirmar uma doação sem ter certeza da
  publicação.
- **Banco compartilhado.** CampanhasAPI e DoacoesWorker usam o mesmo banco, porque o enunciado pede que o Worker atualize
  o total da campanha. A CampanhasAPI é a única dona do esquema e o Worker é o único que escreve no total.
- **Credenciais.** O repositório só tem valores de exemplo. O `k8s/.env` real é ignorado pelo Git e vira um Secret do Kubernetes.
- **MassTransit 8.** A versão 9 exige licença comercial, por isso a versão está fixada na 8.5.13.

## Testes de unidade

Exigem o .NET SDK 10 ou superior.

```powershell
dotnet test IdentidadeAPI/IdentidadeAPI.slnx
dotnet test CampanhasAPI/CampanhasAPI.slnx
dotnet test DoacoesWorker/DoacoesWorker.slnx
```

## Problemas comuns

| Sintoma | O que fazer |
|---|---|
| `Não foi possível acessar o contexto` | Ligue o Kubernetes no Docker Desktop |
| Pods em `Pending` ou `OOMKilled` | Aumente a memória do Docker e feche outros containers |
| `localhost:8000` não responde com os pods prontos | Outro programa está usando a porta |
| `k8s/.env não existe, mas o namespace já tem volumes` | Restaure o arquivo ou rode `derrubar.ps1` e suba de novo |
