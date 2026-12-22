[CmdletBinding()]
param()

$numberDropProjectRoot = [System.IO.Path]::GetFullPath(
    (Join-Path -Path $PSScriptRoot -ChildPath '..\..')
)
$numberDropVenvRoot = Join-Path -Path $numberDropProjectRoot -ChildPath '.venv-mlagents'
$numberDropActivate = Join-Path -Path $numberDropVenvRoot -ChildPath 'Scripts\Activate.ps1'
$numberDropPython = Join-Path -Path $numberDropVenvRoot -ChildPath 'Scripts\python.exe'
$numberDropLearn = Join-Path -Path $numberDropVenvRoot -ChildPath 'Scripts\mlagents-learn.exe'
$numberDropTensorBoard = Join-Path -Path $numberDropVenvRoot -ChildPath 'Scripts\tensorboard.exe'
$numberDropConfig = Join-Path -Path $numberDropProjectRoot -ChildPath 'config\number_drop_ppo.yaml'
$numberDropEnvironment = Join-Path -Path $numberDropProjectRoot -ChildPath 'Builds\Training\NumberDropTraining.exe'

$numberDropRequirements = [ordered]@{
    'entorno virtual' = $numberDropVenvRoot
    'script de activacion' = $numberDropActivate
    'Python del entorno' = $numberDropPython
    'mlagents-learn' = $numberDropLearn
    'TensorBoard' = $numberDropTensorBoard
    'configuracion PPO' = $numberDropConfig
    'ejecutable de entrenamiento' = $numberDropEnvironment
}

foreach ($numberDropRequirement in $numberDropRequirements.GetEnumerator()) {
    if (-not (Test-Path -LiteralPath $numberDropRequirement.Value)) {
        throw "Falta $($numberDropRequirement.Key): $($numberDropRequirement.Value)"
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    Write-Warning "Para conservar el entorno y el comando 'deactivate' en esta terminal, usa: . .\Tools\AI\ActivateTrainingEnvironment.ps1"
}

Set-Location -LiteralPath $numberDropProjectRoot
. $numberDropActivate

Write-Host ''
Write-Host 'Entorno de entrenamiento activado.' -ForegroundColor Green
Write-Host "Proyecto: $numberDropProjectRoot"
& $numberDropPython --version
if ($LASTEXITCODE -ne 0) {
    throw 'No se pudo ejecutar Python dentro del entorno virtual.'
}

& $numberDropPython -c "from importlib.metadata import version; print('mlagents ' + version('mlagents')); print('mlagents-envs ' + version('mlagents-envs')); print('torch ' + version('torch')); print('tensorboard ' + version('tensorboard')); print('setuptools ' + version('setuptools'))"
if ($LASTEXITCODE -ne 0) {
    throw 'No se pudieron consultar las versiones instaladas.'
}

Write-Host ''
Write-Host 'La terminal esta preparada. Usa deactivate para salir del entorno.' -ForegroundColor Cyan

Remove-Variable numberDropProjectRoot, numberDropVenvRoot, numberDropActivate,
    numberDropPython, numberDropLearn, numberDropTensorBoard, numberDropConfig,
    numberDropEnvironment, numberDropRequirements, numberDropRequirement -ErrorAction SilentlyContinue
