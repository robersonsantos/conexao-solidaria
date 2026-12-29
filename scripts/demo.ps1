<#
.SYNOPSIS
    Demonstra o fluxo completo da Conexão Solidária pelo gateway (Kong).
.DESCRIPTION
    Login do gestor, criação de campanha, cadastro e login de um doador, doação e consulta pública
    até o total arrecadado mudar. Cada execução usa uma campanha e um doador novos.
.PARAMETER MostrarFila
    Desliga o Worker antes da doação e faz uma pausa, para mostrar a mensagem parada na fila do
    RabbitMQ. Depois religa o Worker e confirma o total. Se o script for interrompido, o Worker é religado.
.PARAMETER PausaSegundos
    Com -MostrarFila, espera este tempo em vez de aguardar a tecla ENTER.
.PARAMETER Valor
    Valor da doação, em reais.
.PARAMETER Gateway
    Endereço do Kong.
.PARAMETER Contexto
    Contexto do kubectl, usado só com -MostrarFila. O contexto atual nunca é usado nem alterado.
.EXAMPLE
    .\scripts\demo.ps1
.EXAMPLE
    .\scripts\demo.ps1 -MostrarFila
#>
[CmdletBinding()]
param(
    [string]$Contexto = 'docker-desktop',
    [switch]$MostrarFila,
    [ValidateRange(0, 3600)][int]$PausaSegundos = 0,
    [ValidateRange(0.01, 999999999.99)][decimal]$Valor = 150.00,
    [string]$Gateway = 'http://localhost:8000'
)

$ErrorActionPreference = 'Stop'

$Namespace = 'conexao-solidaria'
$Fila = 'conexao.doacoes.processar'
$ArquivoEnv = Join-Path (Split-Path -Parent $PSScriptRoot) 'k8s\.env'
$Aleatorio = New-Object Random
$PtBr = [Globalization.CultureInfo]::GetCultureInfo('pt-BR')

function Write-Etapa([string]$Texto) { Write-Host "`n==> $Texto" -ForegroundColor Cyan }

function Show-Objeto { $input | Format-List | Out-String | ForEach-Object { Write-Host $_.Trim() } }

function Format-Reais([decimal]$Numero) { 'R$ ' + $Numero.ToString('N2', $PtBr) }

function Invoke-Kubectl {
    # No PowerShell 5.1, com 'Stop', um simples aviso do kubectl no stderr encerraria o script.
    $ErrorActionPreference = 'Continue'
    & kubectl --context $Contexto @args
    if ($LASTEXITCODE -ne 0) { throw "Falhou (código $LASTEXITCODE): kubectl $($args -join ' ')" }
}

function Invoke-Api([string]$Metodo, [string]$Caminho, $Corpo, [string]$Token, [switch]$Silencioso) {
    $parametros = @{ Method = $Metodo; Uri = "$Gateway$Caminho"; UseBasicParsing = $true; TimeoutSec = 30 }
    if ($Token) { $parametros.Headers = @{ Authorization = "Bearer $Token" } }
    if ($Corpo) {
        # Em bytes: o PowerShell 5.1 enviaria os acentos de um texto em ISO-8859-1.
        $parametros.Body = [Text.Encoding]::UTF8.GetBytes(($Corpo | ConvertTo-Json))
        $parametros.ContentType = 'application/json; charset=utf-8'
    }

    try { $resposta = Invoke-WebRequest @parametros }
    catch {
        $detalhe = $_.ErrorDetails.Message
        if (-not $detalhe) { $detalhe = $_.Exception.Message }
        throw "$Metodo $Caminho falhou: $detalhe"
    }

    if (-not $Silencioso) { Write-Host "$Metodo $Caminho -> $([int]$resposta.StatusCode)" -ForegroundColor DarkGray }
    $resposta.Content | ConvertFrom-Json
}

function Get-ValorEnv([string]$Chave) {
    $linha = Get-Content -LiteralPath $ArquivoEnv -Encoding UTF8 | Where-Object { $_ -match "^\s*$Chave=" } | Select-Object -Last 1
    if (-not $linha) { throw "$Chave não encontrada em $ArquivoEnv." }
    ($linha -split '=', 2)[1].Trim()
}

function New-Cpf {
    do { $digitos = @(1..9 | ForEach-Object { $Aleatorio.Next(10) }) } while (@($digitos | Select-Object -Unique).Count -eq 1)
    foreach ($quantidade in 9, 10) {
        $soma = 0
        for ($i = 0; $i -lt $quantidade; $i++) { $soma += $digitos[$i] * ($quantidade + 1 - $i) }
        $resto = $soma % 11
        if ($resto -lt 2) { $digitos += 0 } else { $digitos += 11 - $resto }
    }
    -join $digitos
}

function Get-PayloadJwt([string]$Token) {
    $parte = $Token.Split('.')[1].Replace('-', '+').Replace('_', '/')
    $parte = $parte.PadRight($parte.Length + (4 - $parte.Length % 4) % 4, '=')
    [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($parte)) | ConvertFrom-Json
}

function Get-CampanhaPublica([string]$Id) {
    # O PowerShell 5.1 entrega a lista JSON como um único objeto; os parênteses a desmembram.
    $campanhas = (Invoke-Api GET '/api/transparencia/campanhas' -Silencioso)
    $campanhas | Where-Object { $_.id -eq $Id }
}

function Wait-Total([string]$Id, [decimal]$Esperado, [int]$Segundos = 90) {
    $limite = (Get-Date).AddSeconds($Segundos)
    $ultimo = $null
    do {
        $campanha = Get-CampanhaPublica $Id
        if (-not $campanha) { throw 'A campanha não aparece no painel de transparência.' }
        $total = [decimal]$campanha.valorTotalArrecadado
        if ($total -ne $ultimo) { Write-Host "  Total arrecadado: $(Format-Reais $total)" }
        $ultimo = $total
        if ($total -eq $Esperado) { return $campanha }
        Start-Sleep -Seconds 1
    } while ((Get-Date) -lt $limite)
    throw "O total não chegou a $(Format-Reais $Esperado) em $Segundos s. Veja: kubectl --context $Contexto -n $Namespace logs deployment/doacoes-worker"
}

function Restore-Worker {
    # Processo .NET em vez de "& kubectl": depois de um Ctrl+C, o PowerShell pode cancelar
    # comandos do pipeline mesmo dentro do finally.
    $info = New-Object Diagnostics.ProcessStartInfo 'kubectl', "--context $Contexto -n $Namespace scale deployment/doacoes-worker --replicas=1"
    $info.UseShellExecute = $false
    $processo = [Diagnostics.Process]::Start($info)
    $processo.WaitForExit()
    if ($processo.ExitCode -ne 0) {
        [Console]::Error.WriteLine("ATENÇÃO: não foi possível religar o Worker. Rode: kubectl --context $Contexto -n $Namespace scale deployment/doacoes-worker --replicas=1")
    }
}

if (-not (Test-Path -LiteralPath $ArquivoEnv)) { throw 'k8s/.env não encontrado. Rode scripts/subir.ps1 primeiro.' }

Write-Etapa '1. Login do gestor da ONG'
$gestor = Invoke-Api POST '/api/autenticacao' @{ email = (Get-ValorEnv 'GESTOR_EMAIL'); senha = (Get-ValorEnv 'GESTOR_SENHA') }
Write-Host "Perfil: $($gestor.perfil)"

Write-Etapa '2. Criação da campanha (exige GestorONG)'
$identificador = '{0:yyyyMMddHHmmss}{1:D4}' -f (Get-Date), $Aleatorio.Next(10000)
$agora = [DateTimeOffset]::Now
$campanha = Invoke-Api POST '/api/campanhas' @{
    titulo         = "Natal Solidário $identificador"
    descricao      = 'Arrecadação para cestas básicas e brinquedos.'
    dataInicio     = $agora.AddMinutes(-5).ToString('o')
    dataFim        = $agora.AddDays(30).ToString('o')
    metaFinanceira = 10000
    status         = 'Ativa'
} $gestor.token
$campanha | Show-Objeto

Write-Etapa '3. Cadastro do doador (público)'
$email = "doador.$identificador@exemplo.com"
$senha = 'Demo_' + [Guid]::NewGuid().ToString('N')
$doador = Invoke-Api POST '/api/doadores' @{ nomeCompleto = 'Maria da Conceição Araújo'; email = $email; cpf = (New-Cpf); senha = $senha }
$doador | Show-Objeto

Write-Etapa '4. Login do doador'
$login = Invoke-Api POST '/api/autenticacao' @{ email = $email; senha = $senha }
Write-Host 'Conteúdo (payload) do token JWT:'
Get-PayloadJwt $login.token | Show-Objeto

Write-Etapa '5. Total antes da doação (consulta pública)'
$antes = Get-CampanhaPublica $campanha.id
if (-not $antes) { throw 'A campanha não aparece no painel de transparência.' }
$totalAntes = [decimal]$antes.valorTotalArrecadado
Write-Host "Total arrecadado: $(Format-Reais $totalAntes)"

$pedido = @{ idCampanha = $campanha.id; valorDoacao = $Valor }

if ($MostrarFila) {
    try {
        Write-Etapa '6. Desligando o Worker para mostrar a fila'
        Invoke-Kubectl -n $Namespace scale deployment/doacoes-worker --replicas=0
        Invoke-Kubectl -n $Namespace wait --for=delete pod -l app=doacoes-worker --timeout=90s

        Write-Etapa "7. Doação de $(Format-Reais $Valor) com o Worker desligado"
        Invoke-Api POST '/api/doacoes' $pedido $login.token | Show-Objeto

        Write-Host "Mensagens em $Fila (nome, prontas):"
        # Entre aspas: sem elas, o PowerShell consumiria o "--" ao chamar a função.
        Invoke-Kubectl -n $Namespace exec deployment/rabbitmq -c rabbitmq '--' rabbitmqctl --quiet list_queues name messages_ready
        $durante = Get-CampanhaPublica $campanha.id
        Write-Host "Total arrecadado: $(Format-Reais ([decimal]$durante.valorTotalArrecadado)) (ainda sem a doação)"

        Write-Host "`nVeja a mensagem em http://localhost:15672/#/queues/%2F/$Fila" -ForegroundColor Yellow
        Write-Host "Usuário e senha: RABBITMQ_USER e RABBITMQ_PASSWORD em $ArquivoEnv"
        if ($PausaSegundos -gt 0) { Start-Sleep -Seconds $PausaSegundos }
        else { [void](Read-Host 'Pressione ENTER para religar o Worker') }
    }
    finally {
        Write-Host "`n==> Religando o Worker" -ForegroundColor Cyan
        Restore-Worker
    }
    Invoke-Kubectl -n $Namespace rollout status deployment/doacoes-worker --timeout=300s
}
else {
    Write-Etapa "6. Doação de $(Format-Reais $Valor)"
    Invoke-Api POST '/api/doacoes' $pedido $login.token | Show-Objeto
}

Write-Etapa 'Consulta pública (GET /api/transparencia/campanhas) até o Worker processar a doação'
$final = Wait-Total $campanha.id ($totalAntes + $Valor)
$final | Show-Objeto
Write-Host 'Doação processada: o total foi atualizado de forma assíncrona pelo Worker.' -ForegroundColor Green
