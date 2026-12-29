# Roteiro do vídeo

Limite do enunciado: **15 minutos**. Este roteiro soma cerca de 13. Mostre o funcionamento; não leia código.

## Antes de gravar

- Rode `scripts\subir.ps1` e espere uns 3 minutos, para o Zabbix ser configurado.
- Rode `scripts\demo.ps1` duas ou três vezes, para o Grafana ter dados.
- Deixe abertos e já logados: GitHub Actions, os dois Swaggers, RabbitMQ, Grafana e Zabbix.
- Deixe um terminal na pasta do projeto. Não mostre o arquivo `k8s/.env` na gravação.
- Tenha um CPF válido de teste.

## Cenas

| Tempo | Item do enunciado | O que mostrar | O que dizer |
|---|---|---|---|
| 0:00 a 0:45 | Abertura | README no GitHub | Grupo 79, o problema da ONG e o objetivo do MVP |
| 0:45 a 3:00 | **a.** Diagrama | `docs/arquitetura.svg` | Duas APIs e um Worker. A API publica o evento e não altera o total. SQL Server para o que exige transação, MongoDB para a auditoria. Prometheus, Grafana e Zabbix |
| 3:00 a 4:45 | **b.** Pipeline de CI | Actions: faça um push simples e abra a execução; se demorar, mostre a anterior já concluída. Abra o job da imagem e o pacote no GHCR | Todo push na `main` compila, testa e gera a imagem Docker |
| 4:45 a 5:30 | **c.** Pods | `kubectl --context docker-desktop get pods -n conexao-solidaria` | Todos os componentes no Kubernetes |
| 5:30 a 7:00 | **c.** Observabilidade | Dashboard do Grafana, depois o do Zabbix | Requisições, CPU e memória por pod, fila e doações em tempo real. O Zabbix verifica a saúde dos serviços |
| 7:00 a 8:00 | **d.i** JWT | Swagger da Identidade: login do gestor. No Swagger das Campanhas, *Authorize* | O token traz o perfil `GestorONG` |
| 8:00 a 9:00 | **d.ii** Campanha | `POST /api/campanhas`. Repita com meta zero para mostrar o `400` | Regras de negócio validadas |
| 9:00 a 9:45 | Doador | Cadastro e login do doador | CPF validado, senha com BCrypt |
| 9:45 a 12:15 | **d.iii** Doação | No terminal, `scripts\demo.ps1 -MostrarFila`. Na pausa, abra a fila `conexao.doacoes.processar` no RabbitMQ e mostre a mensagem. Volte e pressione ENTER | O payload enviado, a mensagem na fila com o total ainda zerado, e o total atualizado pelo Worker |
| 12:15 a 12:45 | **d.iii** Prova | `GET /api/transparencia/campanhas` no navegador e o Grafana com a doação | Consulta pública, sem login |
| 12:45 a 13:15 | Encerramento | README | Resumo e bônus: testes no CI e API Gateway |

## Depois de gravar

- Confira se nenhuma senha aparece no vídeo.
- Publique e copie o link para o relatório de entrega.
