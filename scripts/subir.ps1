<#
.SYNOPSIS
    Sobe toda a solução Conexão Solidária no Kubernetes do Docker Desktop.
.DESCRIPTION
    Cria k8s/.env com senhas aleatórias (se ainda não existir), aplica "kubectl apply -k k8s",
    espera todos os componentes ficarem prontos e mostra os endereços de acesso.
.PARAMETER Contexto
    Contexto do kubectl. O contexto atual do kubeconfig nunca é usado nem alterado.
.PARAMETER Construir
    Constrói as imagens dos três serviços localmente, em vez de baixá-las do GitHub Container
    Registry, e reinicia os deployments para que usem as imagens novas.
.PARAMETER TempoLimiteSegundos
    Tempo máximo de espera por componente.
.EXAMPLE
    .\scripts\subir.ps1
.EXAMPLE
    .\scripts\subir.ps1 -Construir
#>
[CmdletBinding()]
param(
    [string]$Contexto = 'docker-desktop',
    [switch]$Construir,
    [ValidateRange(30, 3600)][int]$TempoLimiteSegundos = 600
)

$ErrorActionPreference = 'Stop'

$Namespace = 'conexao-solidaria'
$Raiz = Split-Path -Parent $PSScriptRoot
$PastaK8s = Join-Path $Raiz 'k8s'
$ArquivoEnv = Join-Path $PastaK8s '.env'
$ArquivoExemplo = Join-Path $PastaK8s '.env.example'
$Registro = 'ghcr.io/robersonsantos/conexao-solidaria'
$Servicos = [ordered]@{
    'identidade-api' = 'IdentidadeAPI'
    'campanhas-api'  = 'CampanhasAPI'
    'doacoes-worker' = 'DoacoesWorker'
}

function Write-Etapa([string]$Texto) { Write-Host "`n==> $Texto" -ForegroundColor Cyan }

function Invoke-Kubectl {
    # No PowerShell 5.1, com 'Stop', um simples aviso do kubectl no stderr encerraria o script.
    $ErrorActionPreference = 'Continue'
    & kubectl --context $Contexto @args
    if ($LASTEXITCODE -ne 0) { throw "Falhou (código $LASTEXITCODE): kubectl $($args -join ' ')" }
}

function New-Senha([int]$Tamanho = 32) {
    $alfabeto = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789'
    $gerador = [Security.Cryptography.RandomNumberGenerator]::Create()
    $byte = New-Object byte[] 1
    try {
        do {
            $senha = New-Object Text.StringBuilder
            while ($senha.Length -lt $Tamanho) {
                $gerador.GetBytes($byte)
                # 248 = 4 x 62: descartar o resto mantém todos os caracteres igualmente prováveis.
                if ($byte[0] -lt 248) { [void]$senha.Append($alfabeto[$byte[0] % 62]) }
            }
            $texto = $senha.ToString()
        } until ($texto -cmatch '[A-Z]' -and $texto -cmatch '[a-z]' -and $texto -match '[0-9]')
    }
    finally { $gerador.Dispose() }
    # O "_" atende à exigência de caractere especial e é seguro em URLs e connection strings.
    $texto.Insert([int]($Tamanho / 2), '_')
}

function Get-ChavesEnv([string]$Caminho) {
    Get-Content -LiteralPath $Caminho -Encoding UTF8 |
        Where-Object { $_ -match '^\s*([A-Za-z_][A-Za-z0-9_]*)=\S' } |
        ForEach-Object { ($_ -split '=', 2)[0].Trim() }
}

function New-ArquivoEnv {
    $volumes = Invoke-Kubectl get pvc -n $Namespace --ignore-not-found -o name
    if ($volumes) {
        throw ("k8s/.env não existe, mas o namespace $Namespace já tem volumes criados com outras senhas. " +
            'Restaure o k8s/.env original ou apague o ambiente com scripts/derrubar.ps1 e rode este script de novo.')
    }

    $linhas = @(
        '# Gerado por scripts/subir.ps1 com senhas aleatórias. Não versionar.'
        "SA_PASSWORD=$(New-Senha)"
        "JWT_KEY=$(New-Senha 64)"
        'RABBITMQ_USER=conexao'
        "RABBITMQ_PASSWORD=$(New-Senha)"
        'MONGO_USER=conexao'
        "MONGO_PASSWORD=$(New-Senha)"
        'GESTOR_EMAIL=gestor@conexaosolidaria.org'
        "GESTOR_SENHA=$(New-Senha 20)"
        "GRAFANA_PASSWORD=$(New-Senha 20)"
        "ZABBIX_PASSWORD=$(New-Senha 20)"
        "ZABBIX_DB_PASSWORD=$(New-Senha)"
    )
    [IO.File]::WriteAllText($ArquivoEnv, ($linhas -join "`n") + "`n", (New-Object Text.UTF8Encoding($false)))
}

function Test-Gateway {
    $limite = (Get-Date).AddSeconds(60)
    do {
        try {
            $resposta = Invoke-WebRequest -Uri 'http://localhost:8000/api/transparencia/campanhas' -UseBasicParsing -TimeoutSec 5
            if ($resposta.StatusCode -eq 200) { return $true }
        }
        catch { Write-Verbose $_.Exception.Message }
        Start-Sleep -Seconds 2
    } while ((Get-Date) -lt $limite)
    $false
}

$comandos = @('kubectl')
if ($Construir) { $comandos += 'docker' }
foreach ($comando in $comandos) {
    if (-not (Get-Command $comando -ErrorAction SilentlyContinue)) { throw "Comando '$comando' não encontrado. Instale o Docker Desktop." }
}

Write-Etapa "Verificando o cluster ($Contexto)"
try { Invoke-Kubectl get nodes }
catch { throw "Não foi possível acessar o contexto '$Contexto'. Habilite o Kubernetes no Docker Desktop e tente de novo." }

Write-Etapa 'Verificando as credenciais'
if (Test-Path -LiteralPath $ArquivoEnv) { Write-Host 'Usando o k8s/.env existente.' }
else {
    New-ArquivoEnv
    Write-Host 'k8s/.env criado com senhas aleatórias.'
}
$presentes = @(Get-ChavesEnv $ArquivoEnv)
$ausentes = @(Get-ChavesEnv $ArquivoExemplo | Where-Object { $presentes -notcontains $_ })
if ($ausentes) { throw "Faltam valores em k8s/.env: $($ausentes -join ', '). Veja k8s/.env.example." }

$existentes = @()
if ($Construir) {
    foreach ($servico in $Servicos.Keys) {
        Write-Etapa "Construindo a imagem $servico"
        & docker build --tag "$Registro/${servico}:latest" (Join-Path $Raiz $Servicos[$servico])
        if ($LASTEXITCODE -ne 0) { throw "Falha ao construir a imagem $servico." }
    }
    $existentes = @(Invoke-Kubectl get deployments -n $Namespace --ignore-not-found -o name)
}

Write-Etapa 'Aplicando os manifestos'
Invoke-Kubectl apply -k $PastaK8s

# A tag "latest" não muda, então quem já estava no ar só usa a imagem nova depois de reiniciar.
foreach ($servico in $Servicos.Keys) {
    if ($existentes -contains "deployment.apps/$servico") {
        Invoke-Kubectl rollout restart "deployment/$servico" -n $Namespace
    }
}

Write-Etapa 'Aguardando os componentes (a primeira subida pode levar alguns minutos)'
$componentes = @(Invoke-Kubectl get 'deployments,statefulsets,daemonsets' -n $Namespace -o name)
try {
    foreach ($componente in $componentes) {
        Invoke-Kubectl rollout status $componente -n $Namespace "--timeout=${TempoLimiteSegundos}s"
    }
}
catch {
    Invoke-Kubectl get pods -n $Namespace
    throw "$($_.Exception.Message)`nVeja a causa com: kubectl --context $Contexto -n $Namespace describe pod <nome>"
}

Write-Etapa 'Pods'
Invoke-Kubectl get pods -n $Namespace

if (Test-Gateway) { Write-Host "`nTudo no ar." -ForegroundColor Green }
else { Write-Warning 'Os pods estão prontos, mas http://localhost:8000 não respondeu. Verifique se outro programa usa a porta 8000.' }

Write-Host @"

  API de Identidade    http://localhost:8000/docs/identidade
  API de Campanhas     http://localhost:8000/docs/campanhas
  Transparência        http://localhost:8000/api/transparencia/campanhas
  RabbitMQ             http://localhost:15672   (RABBITMQ_USER / RABBITMQ_PASSWORD)
  Grafana              http://localhost:3000    (admin / GRAFANA_PASSWORD)
  Zabbix               http://localhost:8081    (Admin / ZABBIX_PASSWORD)

  Usuários e senhas estão em: $ArquivoEnv
  Gestor da ONG: GESTOR_EMAIL / GESTOR_SENHA
  Demonstração completa: .\scripts\demo.ps1
"@
