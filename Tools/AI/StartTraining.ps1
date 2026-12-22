[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateNotNullOrEmpty()]
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]*$')]
    [string]$RunId = 'numberdrop-ppo-v1'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = [System.IO.Path]::GetFullPath(
    (Join-Path -Path $PSScriptRoot -ChildPath '..\..')
)
$venvRoot = Join-Path -Path $projectRoot -ChildPath '.venv-mlagents'
$learn = Join-Path -Path $venvRoot -ChildPath 'Scripts\mlagents-learn.exe'
$config = Join-Path -Path $projectRoot -ChildPath 'config\number_drop_ppo.yaml'
$environment = Join-Path -Path $projectRoot -ChildPath 'Builds\Training\NumberDropTraining.exe'
$runResults = Join-Path -Path $projectRoot -ChildPath (Join-Path -Path 'results' -ChildPath $RunId)

$requirements = [ordered]@{
    'entorno virtual' = $venvRoot
    'mlagents-learn' = $learn
    'configuracion PPO' = $config
    'ejecutable de entrenamiento' = $environment
}

foreach ($requirement in $requirements.GetEnumerator()) {
    if (-not (Test-Path -LiteralPath $requirement.Value)) {
        throw "Falta $($requirement.Key): $($requirement.Value)"
    }
}

if (Test-Path -LiteralPath $runResults) {
    throw "Ya existen resultados para '$RunId'. Usa .\Tools\AI\ResumeTraining.ps1 -RunId '$RunId' para continuar sin sobrescribirlos."
}

Write-Host "Iniciando entrenamiento con run-id '$RunId'." -ForegroundColor Green
Write-Host 'Detenlo de forma segura con Ctrl+C; ML-Agents guardara el estado antes de cerrar.' -ForegroundColor Cyan

Push-Location -LiteralPath $projectRoot
try {
    & $learn 'config/number_drop_ppo.yaml' `
        '--env=Builds/Training/NumberDropTraining.exe' `
        "--run-id=$RunId" `
        '--no-graphics'
    $exitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

if ($exitCode -ne 0) {
    throw "mlagents-learn termino con codigo $exitCode."
}
