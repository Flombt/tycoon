param(
    [string]$Unity,
    [switch]$Launch
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$versionLine = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -TotalCount 1
$version = ($versionLine -split ':', 2)[1].Trim()
if (!$Unity) {
    $Unity = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
}
if (!(Test-Path -LiteralPath $Unity -PathType Leaf)) {
    throw "Unity $version introuvable. Fournis le chemin de Unity.exe avec -Unity."
}

$output = Join-Path $project 'Builds/Windows'
$logs = Join-Path $project 'Validation'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$log = Join-Path $logs 'Windows.log'
$argv = "-batchmode -nographics -quit -buildTarget Win64 -projectPath `"$project`" -executeMethod TycoonBuild.Windows -tycoon-output `"$output`" -logFile `"$log`""
$build = Start-Process -FilePath $Unity -ArgumentList $argv -PassThru -Wait -WindowStyle Hidden
if ($build.ExitCode -ne 0) { throw "Échec de compilation Unity ($($build.ExitCode)). Journal $log" }

$player = Join-Path $output 'Tycoon.exe'
Write-Output $player
if ($Launch) {
    Start-Process -FilePath $player -WorkingDirectory $output -ArgumentList '-screen-fullscreen 0 -screen-width 486 -screen-height 864'
}
