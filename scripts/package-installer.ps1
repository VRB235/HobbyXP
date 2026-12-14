# Publica HobbyXP y compila el instalador Inno Setup (HobbyXP-Setup-x.y.z.exe).
# El asistente copia el exe a una carpeta local (sin marca de descarga). SmartScreen
# puede pedir confirmación una vez sobre el Setup; el HobbyXP.exe instalado ya no hereda esa marca.
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")

function Find-Iscc {
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LocalAppData\Programs\Inno Setup 6\ISCC.exe"
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { return $candidate }
    }

    $command = Get-Command iscc -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    return $null
}

function Get-AppVersion {
    param([string]$CsprojPath)
    [xml]$project = Get-Content -Path $CsprojPath
    $version = @($project.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ }) | Select-Object -First 1
    if (-not $version) { throw "No se encontró <Version> en $CsprojPath." }
    return [string]$version
}

if (-not $SkipPublish) {
    & (Join-Path $PSScriptRoot "package-portable.ps1") -Configuration $Configuration -Runtime $Runtime
    if ($LASTEXITCODE -ne 0) { throw "package-portable.ps1 falló." }
}

$publishDir = Join-Path $repoRoot "artifacts\publish\$Runtime"
$exePath = Join-Path $publishDir "HobbyXP.exe"
if (-not (Test-Path $exePath)) {
    throw "No está $exePath. Ejecute el script sin -SkipPublish."
}

$iscc = Find-Iscc
if (-not $iscc) {
    throw @"
No se encontró ISCC.exe (Inno Setup 6).
Instálelo y vuelva a ejecutar este script:
  winget install --id JRSoftware.InnoSetup -e
"@
}

$version = Get-AppVersion (Join-Path $repoRoot "src\HobbyXP\HobbyXP.csproj")
$iss = Join-Path $repoRoot "installer\HobbyXP.iss"

Write-Host "Compilando instalador $version con $iscc ..."
& $iscc "/DMyAppVersion=$version" $iss
if ($LASTEXITCODE -ne 0) { throw "ISCC falló (código $LASTEXITCODE)." }

$setup = Join-Path $repoRoot "artifacts\installer\HobbyXP-Setup-$version.exe"
if (-not (Test-Path $setup)) { throw "ISCC terminó sin generar $setup." }

Unblock-File -Path $setup -ErrorAction SilentlyContinue
Write-Host ""
Write-Host "Instalador listo: $setup"
Write-Host "Ejecútelo una vez. HobbyXP queda en el menú Inicio (y en el escritorio si lo marca)."
Write-Host "Los datos siguen en %LocalAppData%\HobbyXP\ y no se borran al desinstalar."
