[CmdletBinding()]
param(
    [ValidateRange(1, 65535)]
    [int]$Port = 6006
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = [System.IO.Path]::GetFullPath(
    (Join-Path -Path $PSScriptRoot -ChildPath '..\..')
)
$venvRoot = Join-Path -Path $projectRoot -ChildPath '.venv-mlagents'
$tensorBoard = Join-Path -Path $venvRoot -ChildPath 'Scripts\tensorboard.exe'
$config = Join-Path -Path $projectRoot -ChildPath 'config\number_drop_ppo.yaml'
$environment = Join-Path -Path $projectRoot -ChildPath 'Builds\Training\NumberDropTraining.exe'
$results = Join-Path -Path $projectRoot -ChildPath 'results'

$requirements = [ordered]@{
    'entorno virtual' = $venvRoot
    'TensorBoard' = $tensorBoard
    'configuracion PPO' = $config
    'ejecutable de entrenamiento' = $environment
    'carpeta de resultados' = $results
}

foreach ($requirement in $requirements.GetEnumerator()) {
    if (-not (Test-Path -LiteralPath $requirement.Value)) {
        if ($requirement.Key -eq 'carpeta de resultados') {
            throw "Todavia no existe la carpeta de resultados: $results. Inicia primero un entrenamiento."
        }

        throw "Falta $($requirement.Key): $($requirement.Value)"
    }
}

$address = "http://127.0.0.1:$Port/"
Write-Host "TensorBoard leera: $results"
Write-Host "Abre esta direccion: $address" -ForegroundColor Green
Write-Host 'Deten TensorBoard con Ctrl+C.' -ForegroundColor Cyan

Push-Location -LiteralPath $projectRoot
try {
    & $tensorBoard '--logdir=results' '--host=127.0.0.1' "--port=$Port"
    $exitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

if ($exitCode -ne 0) {
    throw "TensorBoard termino con codigo $exitCode."
}
