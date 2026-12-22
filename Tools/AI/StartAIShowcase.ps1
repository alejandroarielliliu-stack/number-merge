[CmdletBinding()]
param(
    [ValidateSet("ppo10m", "ppo8m", "heuristic", "advanced", "random")]
    [string]$Policy = "ppo10m",

    [ValidateSet(1, 2, 5)]
    [int]$Speed = 1,

    [switch]$Instant,
    [switch]$DiagnosticsOff
)

$ErrorActionPreference = "Stop"

$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = (Resolve-Path -LiteralPath (
    Join-Path $scriptDirectory "..\.."
)).Path
$showcaseExe = Join-Path $projectRoot (
    "Builds\AIShowcase\NumberDropAIShowcase.exe"
)

if (-not (Test-Path -LiteralPath $showcaseExe -PathType Leaf)) {
    throw (
        "No existe el player AI Showcase en '$showcaseExe'. " +
        "Constrúyelo desde Unity con Number Drop > AI > Build AI Showcase Player."
    )
}

$arguments = @(
    "-screen-fullscreen", "0",
    "--numberdrop-showcase-policy", $Policy,
    "--numberdrop-showcase-speed", $Speed.ToString(
        [System.Globalization.CultureInfo]::InvariantCulture
    )
)
if ($Instant) {
    $arguments += "--numberdrop-showcase-instant"
}
if ($DiagnosticsOff) {
    $arguments += "--numberdrop-showcase-diagnostics-off"
}

$process = Start-Process `
    -FilePath $showcaseExe `
    -ArgumentList $arguments `
    -WorkingDirectory $projectRoot `
    -WindowStyle Normal `
    -PassThru

Write-Host (
    "AI Showcase iniciado. PID: {0}. Política: {1}. Velocidad: X{2}." -f
    $process.Id,
    $Policy,
    $Speed
)
Write-Host "Introduce una semilla en la ventana y pulsa INICIAR."
