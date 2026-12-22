$ErrorActionPreference = "Stop"

$projectRoot = Resolve-Path "$PSScriptRoot\..\.."
Set-Location $projectRoot

$trainerExe = ".\Builds\Training\NumberDropTraining.exe"
$ancestor = "numberdrop-ppo-v1"

if (-not (Test-Path $trainerExe)) {
    throw "No existe el ejecutable de entrenamiento: $trainerExe"
}

if (-not (Test-Path ".\results\$ancestor\NumberDrop\checkpoint.pt")) {
    throw "No existe el checkpoint del ancestro $ancestor."
}

$runs = @(
    @{
        Name = "population-g1-b"
        Config = ".\config\population\g1-b.yaml"
        Seed = 2202
        InitializeFrom = $ancestor
    },
    @{
        Name = "population-g1-c"
        Config = ".\config\population\g1-c.yaml"
        Seed = 3303
        InitializeFrom = $ancestor
    },
    @{
        Name = "population-g1-d"
        Config = ".\config\population\g1-d.yaml"
        Seed = 4404
        InitializeFrom = $null
    }
)

foreach ($run in $runs) {
    $runId = $run.Name
    $modelPath = ".\results\$runId\NumberDrop.onnx"

    if (Test-Path $modelPath) {
        Write-Host ""
        Write-Host "Saltando ${runId}: ya existe un ONNX final."
        continue
    }

    if (-not (Test-Path $run.Config)) {
        throw "No existe la configuraciÃ³n: $($run.Config)"
    }

    Write-Host ""
    Write-Host "============================================"
    Write-Host "Iniciando $runId"
    Write-Host "ConfiguraciÃ³n: $($run.Config)"
    Write-Host "Seed: $($run.Seed)"
    Write-Host "============================================"

    $arguments = @(
        $run.Config
        "--env=$trainerExe"
        "--run-id=$runId"
        "--seed=$($run.Seed)"
        "--no-graphics"
    )

    if ($run.InitializeFrom) {
        $arguments += "--initialize-from=$($run.InitializeFrom)"
    }

    & mlagents-learn @arguments

    if ($LASTEXITCODE -ne 0) {
        throw "$runId terminÃ³ con cÃ³digo de error $LASTEXITCODE."
    }

    if (-not (Test-Path $modelPath)) {
        throw "$runId terminÃ³, pero no se encontrÃ³ $modelPath."
    }

    Write-Host "$runId completado correctamente."
}

Write-Host ""
Write-Host "GeneraciÃ³n 1 terminada."