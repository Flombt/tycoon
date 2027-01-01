param([Parameter(Mandatory=$true)][string]$Jeu)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Jeu).Path
if ([IO.Path]::GetFileName($exe) -ne 'Snowlift Valley.exe') {
    throw 'Indiquer le lecteur Windows Snowlift Valley.exe.'
}
$dll = Join-Path (Split-Path -Parent $exe) 'Snowlift Valley_Data/Managed/Snowlift.dll'
$version = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.Substring(0,20).ToLowerInvariant()
$bank = "version-$version"
Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -ArgumentList @('-snowlift-banc', $bank)
Write-Output "Partie de recette : $bank (sauvegarde distincte pour cette version)."
