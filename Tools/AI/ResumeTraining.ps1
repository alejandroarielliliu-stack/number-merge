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
$checkpoint = Join-Path -Path $runResults -ChildPath 'NumberDrop\checkpoint.pt'

$requirements = [ordered]@{
    'entorno virtual' = $venvRoot
    'mlagents-learn' = $learn
    'configuracion PPO' = $config
    'ejecutable de entrenamiento' = $environment
    "resultados del run-id '$RunId'" = $runResults
    "checkpoint reanudable del run-id '$RunId'" = $checkpoint
}

foreach ($requirement in $requirements.GetEnumerator()) {
    if (-not (Test-Path -LiteralPath $requirement.Value)) {
        if ($requirement.Key -like 'resultados del run-id*') {
            throw "No existen resultados para '$RunId' en $runResults. Inicia primero ese entrenamiento con StartTraining.ps1."
        }

        if ($requirement.Key -like 'checkpoint reanudable*') {
            throw "No existe un checkpoint reanudable para '$RunId' en $checkpoint. Deten el entrenamiento con Ctrl+C para que ML-Agents guarde el estado antes de reanudarlo."
        }

        throw "Falta $($requirement.Key): $($requirement.Value)"
    }
}

Write-Host "Reanudando el entrenamiento '$RunId' con --resume." -ForegroundColor Green
Write-Host 'No se borraran ni sobrescribiran manualmente los resultados anteriores.' -ForegroundColor Cyan
Write-Host 'Detenlo de forma segura con Ctrl+C; ML-Agents guardara el estado antes de cerrar.' -ForegroundColor Cyan

Push-Location -LiteralPath $projectRoot
try {
    & $learn 'config/number_drop_ppo.yaml' `
        '--env=Builds/Training/NumberDropTraining.exe' `
        "--run-id=$RunId" `
        '--resume' `
        '--no-graphics'
    $exitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

if ($exitCode -ne 0) {
    throw "mlagents-learn termino con codigo $exitCode."
}
