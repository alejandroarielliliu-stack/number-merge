$ErrorActionPreference = "Stop"

$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
Set-Location $root

$unity = "C:\Program Files\Unity\Hub\Editor\6000.5.4f1\Editor\Unity.exe"

if (-not (Test-Path $unity)) {
    throw "Unity no encontrado: $unity"
}

$assetModel = Join-Path $root "Assets\Scripts\AI\Models\NumberDrop.onnx"
$trainingScene = Join-Path $root "Assets\Scenes\NumberDropTraining.unity"

if (-not (Test-Path $assetModel)) {
    throw "Modelo original no encontrado: $assetModel"
}

if (-not (Test-Path $trainingScene)) {
    throw "Escena no encontrada: $trainingScene"
}

$outputRoot = Join-Path $root "Artifacts\AI\population-g1\evaluation"
$buildRoot = Join-Path $root "Builds\PopulationG1"
$backupRoot = Join-Path $outputRoot "_backup"

New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null
New-Item -ItemType Directory -Force -Path $buildRoot | Out-Null
New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null

$modelBackup = Join-Path $backupRoot "PPO-10M-original.onnx"
$sceneBackup = Join-Path $backupRoot "NumberDropTraining-original.unity"

Copy-Item $assetModel $modelBackup -Force
Copy-Item $trainingScene $sceneBackup -Force

$models = [ordered]@{
    "ppo10" = $modelBackup
    "g1-a" = Join-Path $root "results\population-g1-a\NumberDrop.onnx"
    "g1-b" = Join-Path $root "results\population-g1-b\NumberDrop.onnx"
    "g1-c" = Join-Path $root "results\population-g1-c\NumberDrop.onnx"
    "g1-d" = Join-Path $root "results\population-g1-d\NumberDrop.onnx"
}

foreach ($entry in $models.GetEnumerator()) {
    if (-not (Test-Path $entry.Value)) {
        throw ("Modelo no encontrado: {0} -> {1}" -f $entry.Key, $entry.Value)
    }
}

try {
    foreach ($entry in $models.GetEnumerator()) {
        $name = $entry.Key
        $model = $entry.Value

        Write-Host ""
        Write-Host "============================================"
        Write-Host ("Preparando evaluacion de {0}" -f $name)
        Write-Host "============================================"

        $candidateBuildDir = Join-Path $buildRoot $name
        $exe = Join-Path $candidateBuildDir "NumberDropEvaluation.exe"

        $buildLog = Join-Path $outputRoot ($name + "-build.log")
        $evaluationLog = Join-Path $outputRoot ($name + "-evaluation.log")
        $json = Join-Path $outputRoot ($name + ".json")

        Remove-Item $candidateBuildDir -Recurse -Force -ErrorAction SilentlyContinue
        Remove-Item $buildLog -Force -ErrorAction SilentlyContinue
        Remove-Item $evaluationLog -Force -ErrorAction SilentlyContinue
        Remove-Item $json -Force -ErrorAction SilentlyContinue

        New-Item -ItemType Directory -Force -Path $candidateBuildDir | Out-Null

        $unityArguments = @(
            "-batchmode"
            "-nographics"
            "-quit"
            "-projectPath"
            $root
            "-executeMethod"
            "NumberDrop.Editor.NumberDropPopulationEvaluationBuild.Build"
            "-numberDropEvaluationModel"
            $model
            "-numberDropEvaluationBuildOutput"
            $exe
            "-numberDropEvaluationGames"
            "20"
            "-numberDropEvaluationSeedStart"
            "100000"
            "-logFile"
            $buildLog
        )

        $unityArgumentString = ($unityArguments | ForEach-Object {
            if ($_ -match "\s") {
                '"' + ($_ -replace '"', '\"') + '"'
            }
            else {
                $_
            }
        }) -join " "

        $unityProcess = Start-Process `
            -FilePath $unity `
            -ArgumentList $unityArgumentString `
            -Wait `
            -PassThru

        if ($unityProcess.ExitCode -ne 0) {
            throw ("Unity fallo construyendo {0}. Revisa: {1}" -f $name, $buildLog)
        }

        if (-not (Test-Path $exe)) {
            throw ("No se genero el ejecutable para {0}" -f $name)
        }

        Write-Host "Build terminada. Ejecutando 200 partidas..."

        $evaluationArguments = @(
            "-batchmode"
            "-nographics"
            "--numberdrop-evaluation-output"
            $json
            "--numberdrop-evaluation-quit"
            "-logFile"
            $evaluationLog
        )

        $evaluationArgumentString = ($evaluationArguments | ForEach-Object {
            if ($_ -match "\s") {
                '"' + ($_ -replace '"', '\"') + '"'
            }
            else {
                $_
            }
        }) -join " "

        $evaluationProcess = Start-Process `
            -FilePath $exe `
            -ArgumentList $evaluationArgumentString `
            -Wait `
            -PassThru

        if ($evaluationProcess.ExitCode -ne 0) {
            throw ("La evaluacion de {0} termino con error" -f $name)
        }

        if (-not (Test-Path $json)) {
            throw ("La evaluacion de {0} no genero JSON. Revisa: {1}" -f $name, $evaluationLog)
        }

        $report = Get-Content $json -Raw | ConvertFrom-Json
        $summary = $report.trained

        Write-Host (
            "{0}: media={1:N2}, mediana={2:N1}, P10={3:N1}, turnos={4:N2}" -f
            $name,
            $summary.meanScore,
            $summary.medianScore,
            $summary.scorePercentile10,
            $summary.meanTurns
        )
    }
}
finally {
    Write-Host ""
    Write-Host "Restaurando modelo y escena originales..."

    if (Test-Path $modelBackup) {
        Copy-Item $modelBackup $assetModel -Force
    }

    if (Test-Path $sceneBackup) {
        Copy-Item $sceneBackup $trainingScene -Force
    }
}

$rows = foreach ($entry in $models.GetEnumerator()) {
    $name = $entry.Key
    $json = Join-Path $outputRoot ($name + ".json")

    if (Test-Path $json) {
        $report = Get-Content $json -Raw | ConvertFrom-Json
        $summary = $report.trained

        [pscustomobject]@{
            Model = $name
            Games = $summary.completedGames
            MeanScore = [math]::Round($summary.meanScore, 2)
            MedianScore = [math]::Round($summary.medianScore, 2)
            Percentile10 = [math]::Round($summary.scorePercentile10, 2)
            Percentile90 = [math]::Round($summary.scorePercentile90, 2)
            MeanTurns = [math]::Round($summary.meanTurns, 2)
        }
    }
}

$sortProperties = @(
    @{ Expression = "MedianScore"; Descending = $true }
    @{ Expression = "Percentile10"; Descending = $true }
    @{ Expression = "MeanScore"; Descending = $true }
)

$ranked = $rows | Sort-Object -Property $sortProperties

$summaryCsv = Join-Path $outputRoot "population-g1-summary.csv"
$ranked | Export-Csv $summaryCsv -NoTypeInformation -Encoding UTF8

Write-Host ""
Write-Host "============================================"
Write-Host "RESULTADOS DE GENERACION 1"
Write-Host "============================================"

$ranked | Format-Table -AutoSize

Write-Host ""
Write-Host "Resumen guardado en:"
Write-Host $summaryCsv