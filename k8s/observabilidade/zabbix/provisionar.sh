#!/usr/bin/env bash
# Provisiona o Zabbix 7.0 pela API JSON-RPC. Pode ser executado quantas vezes for preciso.
set -euo pipefail

: "${ZABBIX_PASSWORD:?ZABBIX_PASSWORD não definida}"
: "${ZABBIX_DB_PASSWORD:?ZABBIX_DB_PASSWORD não definida}"

readonly API="http://zabbix-web:8081/api_jsonrpc.php"
readonly NOME="Conexão Solidária"
readonly HOST="conexao-solidaria"
readonly SERVICOS=(identidade-api campanhas-api doacoes-worker)
readonly ESPERA_MAXIMA=600
readonly VAZIO='{}'
TOKEN=""

log() { printf '%s %s\n' "$(date '+%H:%M:%S')" "$*" >&2; }

requisitar() {
  local autorizacao=()
  [[ -n "$TOKEN" ]] && autorizacao=(-H "Authorization: Bearer $TOKEN")
  jq -c --arg metodo "$1" '{jsonrpc: "2.0", method: $metodo, params: ., id: 1}' |
    curl -sS --fail --max-time 30 -H 'Content-Type: application/json-rpc' \
      ${autorizacao[@]+"${autorizacao[@]}"} --data-binary @- "$API"
}

# Lê os parâmetros (JSON) da entrada padrão e escreve o "result" na saída.
chamar() {
  local resposta
  resposta="$(requisitar "$1")" || { log "ERRO em $1: falha na requisição"; return 1; }
  if jq -e 'has("error")' <<<"$resposta" >/dev/null; then
    log "ERRO em $1: $(jq -r '.error | "\(.message) \(.data)"' <<<"$resposta")"
    return 1
  fi
  jq -c '.result' <<<"$resposta"
}

# Retorno: 0 = autenticado, 1 = credencial recusada, 2 = API ainda indisponível.
entrar() {
  local resposta
  TOKEN=""
  resposta="$(SENHA="$1" jq -n '{username: "Admin", password: env.SENHA}' | requisitar user.login 2>/dev/null)" || return 2
  if jq -e '.result | strings' <<<"$resposta" >/dev/null 2>&1; then
    TOKEN="$(jq -r '.result' <<<"$resposta")"
    return 0
  fi
  if jq -e '.error.data | strings | test("Incorrect user name or password")' <<<"$resposta" >/dev/null 2>&1; then
    return 1
  fi
  return 2
}

sair() {
  [[ -z "$TOKEN" ]] || echo '[]' | requisitar user.logout >/dev/null 2>&1 || true
}
trap sair EXIT

# A senha anterior é desconhecida quando ZABBIX_PASSWORD muda no Secret; resta o banco.
redefinir_senha_no_banco() {
  PGPASSWORD="$ZABBIX_DB_PASSWORD" psql -qX -v ON_ERROR_STOP=1 \
    -h zabbix-postgres -U zabbix -d zabbix <<'SQL'
SET client_min_messages = warning;
\getenv senha ZABBIX_PASSWORD
CREATE EXTENSION IF NOT EXISTS pgcrypto;
UPDATE users SET passwd = crypt(:'senha', gen_salt('bf', 10)), attempt_failed = 0 WHERE username = 'Admin';
SQL
}

autenticar() {
  local situacao usuario
  # A porta do servidor só abre depois que o esquema do banco está completo.
  until (exec 3<>/dev/tcp/zabbix-server/10051) 2>/dev/null; do
    ((SECONDS < ESPERA_MAXIMA)) || { log "zabbix-server não respondeu"; exit 1; }
    sleep 5
  done
  while :; do
    situacao=0
    entrar "$ZABBIX_PASSWORD" || situacao=$?
    ((situacao == 2)) || break
    ((SECONDS < ESPERA_MAXIMA)) || { log "API do Zabbix não respondeu"; exit 1; }
    sleep 5
  done
  if ((situacao == 0)); then
    return
  fi

  if entrar zabbix; then
    usuario="$(echo '{"output": ["userid"], "filter": {"username": "Admin"}}' | chamar user.get | jq -r '.[0].userid')"
    # A política recusa senhas que contenham o nome do usuário, que por padrão é "Zabbix Administrator".
    jq -n --arg id "$usuario" '{userid: $id, name: "", surname: "", current_passwd: "zabbix", passwd: env.ZABBIX_PASSWORD}' |
      chamar user.update >/dev/null || redefinir_senha_no_banco
    log "senha padrão de Admin trocada"
  else
    redefinir_senha_no_banco
    log "senha de Admin redefinida a partir do Secret"
  fi
  entrar "$ZABBIX_PASSWORD" || { log "Admin não autenticou com a senha do Secret"; exit 1; }
}

# garantir <objeto> <campo do id> <consulta> <desejado> [campos só da criação]: imprime o id.
garantir() {
  local objeto="$1" campo="$2" consulta="$3" desejado="$4" criacao="${5:-$VAZIO}" id
  id="$(jq -c --arg campo "$campo" '. + {output: [$campo]}' <<<"$consulta" | chamar "$objeto.get" |
    jq -r --arg campo "$campo" '.[0][$campo] // empty')"
  if [[ -n "$id" ]]; then
    jq -c --arg campo "$campo" --arg id "$id" '. + {($campo): $id}' <<<"$desejado" | chamar "$objeto.update" >/dev/null
  else
    id="$(jq -c --argjson criacao "$criacao" '. + $criacao' <<<"$desejado" | chamar "$objeto.create" |
      jq -r --arg campo "${campo}s" '.[$campo][0]')"
    log "$objeto criado ($id)"
  fi
  printf '%s' "$id"
}

autenticar

# O host de exemplo aponta para um agente que não existe aqui e geraria um alerta permanente.
exemplo="$(echo '{"output": ["hostid"], "filter": {"host": "Zabbix server", "status": 0}}' | chamar host.get | jq -r '.[0].hostid // empty')"
if [[ -n "$exemplo" ]]; then
  jq -n --arg id "$exemplo" '{hostid: $id, status: 1}' | chamar host.update >/dev/null
  log "host de exemplo desativado"
fi

grupo="$(garantir hostgroup groupid \
  "$(jq -n --arg nome "$NOME" '{filter: {name: $nome}}')" \
  "$(jq -n --arg nome "$NOME" '{name: $nome}')")"

host="$(garantir host hostid \
  "$(jq -n --arg host "$HOST" '{filter: {host: $host}}')" \
  "$(jq -n --arg host "$HOST" --arg nome "$NOME" --arg grupo "$grupo" '{
    host: $host, name: $nome, status: 0, groups: [{groupid: $grupo}],
    description: "Microsserviços da plataforma, monitorados pelo endpoint /health."
  }')")"

mapa="$(garantir valuemap valuemapid \
  "$(jq -n --arg host "$host" '{hostids: $host, filter: {name: "Disponibilidade"}}')" \
  '{"name": "Disponibilidade", "mappings": [{"value": "1", "newvalue": "Disponível"}, {"value": "0", "newvalue": "Indisponível"}]}' \
  "$(jq -n --arg host "$host" '{hostid: $host}')")"

itens='[]'
for servico in "${SERVICOS[@]}"; do
  chave="conexao.saude[$servico]"
  # Falha de conexão, tempo esgotado e status diferente de 200 tornam o item "não suportado";
  # o primeiro passo converte esse estado em texto e o segundo reduz tudo a 1 ou 0.
  item="$(garantir item itemid \
    "$(jq -n --arg host "$host" --arg chave "$chave" '{hostids: $host, filter: {key_: $chave}}')" \
    "$(jq -n --arg servico "$servico" --arg chave "$chave" --arg mapa "$mapa" '{
      name: "Saúde: \($servico)", key_: $chave, type: 19, value_type: 3, status: 0,
      url: "http://\($servico):8080/health", delay: "15s", timeout: "5s",
      status_codes: "200", follow_redirects: 0, retrieve_mode: 0,
      history: "7d", trends: "30d", valuemapid: $mapa,
      preprocessing: [
        {type: 26, params: "-1", error_handler: 2, error_handler_params: "Indisponível"},
        {type: 5, params: "^Healthy\\s*$\n1", error_handler: 2, error_handler_params: "0"}
      ],
      tags: [{tag: "servico", value: $servico}]
    }')" \
    "$(jq -n --arg host "$host" '{hostid: $host}')")"
  itens="$(jq -c --arg servico "$servico" --arg item "$item" '. + [{servico: $servico, id: $item}]' <<<"$itens")"

  # Duas coletas seguidas em 0 evitam alarme falso por uma única falha.
  garantir trigger triggerid \
    "$(jq -n --arg host "$host" --arg nome "Serviço indisponível: $servico" '{hostids: $host, filter: {description: $nome}}')" \
    "$(jq -n --arg host "$HOST" --arg chave "$chave" --arg servico "$servico" '{
      description: "Serviço indisponível: \($servico)",
      expression: "max(/\($host)/\($chave),#2)=0",
      priority: 4, status: 0,
      comments: "O /health de \($servico) falhou em duas coletas seguidas (sem conexão, tempo esgotado ou dependência fora do ar).",
      tags: [{tag: "servico", value: $servico}]
    }')" >/dev/null
done

painel="$(jq -n --arg nome "$NOME" --arg grupo "$grupo" --argjson itens "$itens" '
  def campo($tipo; $nome; $valor): {type: $tipo, name: $nome, value: $valor};
  ["1976D2", "F9A825", "8E24AA"] as $cores |
  {
    name: $nome, display_period: 30, auto_start: 0, private: 0,
    pages: [{widgets: (
      [$itens | to_entries[] | {
        type: "item", name: .value.servico, x: (.key * 24), y: 0, width: 24, height: 5, view_mode: 0,
        fields: [
          campo(4; "itemid.0"; .value.id), campo(0; "rf_rate"; 10),
          campo(0; "show.0"; 2), campo(0; "show.1"; 3),
          campo(0; "value_size"; 22), campo(0; "time_size"; 9),
          campo(1; "thresholds.0.color"; "E57373"), campo(1; "thresholds.0.threshold"; "0"),
          campo(1; "thresholds.1.color"; "81C784"), campo(1; "thresholds.1.threshold"; "1")
        ]
      }]
      + [{
        type: "problems", name: "Problemas", x: 0, y: 5, width: 72, height: 6, view_mode: 0,
        fields: [campo(2; "groupids.0"; $grupo), campo(0; "rf_rate"; 10), campo(0; "show"; 1), campo(1; "reference"; "PROBL")]
      }]
      + [$itens | to_entries[] | {
        type: "svggraph", name: "Histórico: \(.value.servico)", x: (.key * 24), y: 11, width: 24, height: 5, view_mode: 0,
        fields: [
          campo(1; "reference"; "GRAF\(.key)"), campo(0; "rf_rate"; 30),
          campo(0; "ds.0.dataset_type"; 0), campo(4; "ds.0.itemids.0"; .value.id), campo(1; "ds.0.color.0"; $cores[.key]),
          campo(0; "ds.0.type"; 2), campo(0; "ds.0.width"; 2),
          campo(1; "lefty_min"; "0"), campo(1; "lefty_max"; "1"), campo(0; "legend"; 0)
        ]
      }]
    )}]
  }')"

# Atualizar o dashboard recria os widgets e atrapalha quem o está vendo; só o faz se algo mudou.
versao="$(sha256sum <<<"$painel" | cut -c1-16)"
macro="$(jq -n --arg host "$host" '{output: ["value"], hostids: $host, filter: {macro: "{$VERSAO_PAINEL}"}}' | chamar usermacro.get | jq -r '.[0].value // empty')"
existe="$(jq -n --arg nome "$NOME" '{output: ["dashboardid"], filter: {name: $nome}}' | chamar dashboard.get | jq 'length')"
if [[ "$versao" != "$macro" || "$existe" == 0 ]]; then
  garantir dashboard dashboardid "$(jq -n --arg nome "$NOME" '{filter: {name: $nome}}')" "$painel" >/dev/null
  garantir usermacro hostmacroid \
    "$(jq -n --arg host "$host" '{hostids: $host, filter: {macro: "{$VERSAO_PAINEL}"}}')" \
    "$(jq -n --arg versao "$versao" '{macro: "{$VERSAO_PAINEL}", value: $versao, description: "Controle do provisionamento automático."}')" \
    "$(jq -n --arg host "$host" '{hostid: $host}')" >/dev/null
  log "dashboard atualizado"
fi

log "provisionamento concluído"
