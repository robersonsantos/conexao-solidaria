<#
.SYNOPSIS
    Remove a solução Conexão Solidária do Kubernetes, INCLUINDO os dados.
.DESCRIPTION
    Apaga o namespace conexao-solidaria e os volumes dele. Pede confirmação; para uso
    automatizado, passe -Confirm:$false. O arquivo k8s/.env e as imagens Docker são mantidos.
.PARAMETER Contexto
    Contexto do kubectl. O contexto atual do kubeconfig nunca é usado nem alterado.
.EXAMPLE
    .\scripts\derrubar.ps1
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'High')]
param([string]$Contexto = 'docker-desktop')

$ErrorActionPreference = 'Stop'
$Namespace = 'conexao-solidaria'

function Invoke-Kubectl {
    # No PowerShell 5.1, com 'Stop', um simples aviso do kubectl no stderr encerraria o script.
    $ErrorActionPreference = 'Continue'
    & kubectl --context $Contexto @args
    if ($LASTEXITCODE -ne 0) { throw "Falhou (código $LASTEXITCODE): kubectl $($args -join ' ')" }
}

if (-not (Invoke-Kubectl get namespace $Namespace --ignore-not-found -o name)) {
    Write-Host "O namespace $Namespace não existe no contexto $Contexto. Nada a fazer."
    return
}

$alvo = "namespace $Namespace no contexto $Contexto"
if (-not $PSCmdlet.ShouldProcess($alvo, 'Apagar TODOS os componentes e dados (campanhas, doações, usuários, filas)')) {
    Write-Host 'Nada foi removido.'
    return
}

Write-Host 'Removendo (pode levar cerca de um minuto)...'
Invoke-Kubectl delete namespace $Namespace --timeout=300s
Write-Host 'Ambiente removido. O k8s/.env foi mantido e será usado na próxima subida.' -ForegroundColor Green
