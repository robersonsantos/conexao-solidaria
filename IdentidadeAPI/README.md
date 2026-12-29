# Identidade API — Conexão Solidária

Autentica gestores e doadores (JWT HS256) e faz o cadastro público de doadores. É o único serviço que
guarda senhas (hash BCrypt) e CPF.

```
src/ConexaoSolidaria.Identidade.Domain          Usuario e regras de CPF, e-mail e senha
src/ConexaoSolidaria.Identidade.Application     DTOs, interfaces e serviços
src/ConexaoSolidaria.Identidade.Infrastructure  EF Core (SQL Server), migrations, BCrypt e JWT
src/ConexaoSolidaria.Identidade.API             Controllers, tratamento de erros e Program.cs
tests/                                          NUnit + NSubstitute
k8s/                                            Deployment e Service
```

## Endpoints

| Método | Rota | Acesso | Respostas |
|---|---|---|---|
| POST | `/api/autenticacao` | Público | 200 com o token, 400, 401 |
| POST | `/api/doadores` | Público | 201, 400, 409 para e-mail repetido |
| GET | `/api/doadores/me` | Doador | 200 com CPF mascarado, 401, 403 |
| GET | `/health` · `/health/live` | Público | Com banco · só o processo |
| GET | `/metrics` | Público | Formato Prometheus |
| GET | `/docs/identidade` · `/docs/identidade/v1.json` | Público | Swagger UI · OpenAPI |

## Variáveis de ambiente

Todas são obrigatórias: a API não sobe se faltar alguma.

| Variável | Conteúdo |
|---|---|
| `ConnectionStrings__Identidade` | Conexão com o SQL Server |
| `Jwt__Chave` | Chave de assinatura, no mínimo 32 bytes |
| `Jwt__Emissor`, `Jwt__Audiencia` | `ConexaoSolidaria-Identidade`, `ConexaoSolidaria` |
| `Jwt__ExpiracaoHoras` | Validade do token, de 1 a 24 |
| `Gestor__Nome`, `Gestor__Email`, `Gestor__Senha` | Gestor criado na primeira subida |

As migrations e o gestor são aplicados na subida, sem duplicar em reinícios. Mudar `Gestor__Senha` depois
**não** altera a senha de um gestor já criado.

## Como testar

```powershell
dotnet test IdentidadeAPI.slnx
docker build -t ghcr.io/robersonsantos/conexao-solidaria/identidade-api:latest .
```

Com as variáveis definidas, `dotnet run --project src\ConexaoSolidaria.Identidade.API` sobe em
`http://localhost:8080`. As chamadas de exemplo estão em
[IdentidadeAPI.http](src/ConexaoSolidaria.Identidade.API/IdentidadeAPI.http).
