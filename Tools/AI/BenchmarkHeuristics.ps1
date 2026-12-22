[CmdletBinding()]
param(
    [ValidateRange(1, 100000)]
    [int]$Games = 200,

    [ulong]$SeedStart = 5000000,

    [ValidateSet("Normal", "Hard")]
    [string]$Difficulty = "Normal",

    [string]$Output
)

$ErrorActionPreference = "Stop"
$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = (Resolve-Path -LiteralPath (Join-Path $scriptDirectory "..\..")).Path
$benchmarkProject = Join-Path $scriptDirectory (
    "HeuristicBenchmark\NumberDrop.HeuristicBenchmark.csproj"
)

if (-not (Test-Path -LiteralPath $benchmarkProject -PathType Leaf)) {
    throw "No existe el proyecto de benchmark en '$benchmarkProject'."
}

if ([string]::IsNullOrWhiteSpace($Output)) {
    $stamp = [DateTime]::UtcNow.ToString("yyyyMMdd-HHmmss")
    $Output = Join-Path $projectRoot (
        "Artifacts\AI\advanced-heuristic\benchmark-$stamp.json"
    )
} elseif (-not [System.IO.Path]::IsPathRooted($Output)) {
    $Output = Join-Path $projectRoot $Output
}

if (Test-Path -LiteralPath $Output) {
    throw "El benchmark no sobrescribe resultados existentes: '$Output'."
}

Write-Host (
    "Comparando heuristic y advanced sobre {0} semillas desde {1}..." -f
    $Games,
    $SeedStart
)

& dotnet run `
    --project $benchmarkProject `
    --configuration Release `
    -- `
    --games $Games `
    --seed-start $SeedStart `
    --difficulty $Difficulty `
    --output $Output

if ($LASTEXITCODE -ne 0) {
    throw "El benchmark terminó con código $LASTEXITCODE."
}

Write-Host "Resultado guardado en: $Output"
