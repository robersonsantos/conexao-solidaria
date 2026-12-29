# Roteiro do vídeo

Limite do enunciado: **15 minutos**. As cenas seguem a ordem dos itens obrigatórios e comprovam a arquitetura e o
funcionamento, sem leitura de código.

| Cena | Item do enunciado | O que aparece |
|---|---|---|
| C01 | Abertura | Tela de título e o problema da ONG |
| C02 | a. Diagrama de arquitetura | Diagrama, com destaque no Kong e nos três microsserviços |
| C03 | a. Diagrama de arquitetura | Diagrama, com destaque no fluxo da doação: API, RabbitMQ, Worker e banco |
| C04 | a. Diagrama de arquitetura | Diagrama, com destaque nos bancos e depois na observabilidade |
| C05 | b. Pipeline de CI | Terminal: último commit e git push na main |
| C06 | b. Pipeline de CI | GitHub Actions: a execução iniciada pelo push, em andamento |
| C07 | b. Pipeline de CI | A mesma execução concluída, o job da imagem Docker e o pacote publicado |
| C08 | c. Pods no Kubernetes | Terminal: kubectl get pods e kubectl get services |
| C09 | c. Grafana em tempo real | Dashboard do Grafana com tráfego real |
| C10 | c. Observabilidade (Zabbix) | Dashboard do Zabbix com os três serviços disponíveis |
| C11 | d.i Autenticação e token JWT | Swagger da Identidade: login do gestor e token. Swagger de Campanhas: Authorize |
| C12 | d.ii Criação de campanha | Swagger de Campanhas: meta zero recusada (400) e campanha criada (201) |
| C13 | d.iii Doação (preparação) | Swagger da Identidade: cadastro e login da doadora. Authorize com o novo token |
| C14 | d.iii Payload e mensagem na fila | Terminal: Worker desligado. Swagger: payload e resposta 202. RabbitMQ: mensagem na fila e o seu conteúdo |
| C15 | d.iii Prova pela API pública | API pública com total zero. Worker religado. Fila vazia. API pública com R$ 150 |
| C16 | Encerramento | Repositório no GitHub e tela final |

## Para reproduzir

- Suba o ambiente com `scripts\subir.ps1` e espere uns 3 minutos, para o Zabbix ser configurado.
- Rode `scripts\demo.ps1` algumas vezes, para o Grafana ter dados.
- Nas cenas da doação, desligue o Worker para a mensagem ficar visível na fila e religue em seguida:

```powershell
kubectl scale deployment/doacoes-worker --replicas=0 -n conexao-solidaria
kubectl scale deployment/doacoes-worker --replicas=1 -n conexao-solidaria
```

- Não mostre o arquivo `k8s/.env` nem as senhas na gravação.
