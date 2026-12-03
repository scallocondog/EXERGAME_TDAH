# Arma el instalador de MoviMente (docs/build-windows.md):
#   1. Build de Windows con Unity en modo consola (el editor tiene que estar cerrado),
#      o el que ya está en unity/Builds/Windows con -SinUnity.
#   2. Instalador con Inno Setup 6 en instalador/salida/.
# Uso: powershell -ExecutionPolicy Bypass -File instalador\construir.ps1 [-SinUnity]
param(
    [switch]$SinUnity,
    [string]$Unity = $env:MOVIMENTE_UNITY
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$proyecto = Join-Path $repo 'unity'
$build = Join-Path $proyecto 'Builds\Windows'
$resultado = Join-Path $proyecto 'Builds\ultimo-build.txt'

if (-not $SinUnity) {
    $version = (Select-String -Path (Join-Path $proyecto 'ProjectSettings\ProjectVersion.txt') -Pattern 'm_EditorVersion: (.+)').Matches[0].Groups[1].Value.Trim()
    if (-not $Unity) { $Unity = "D:\Unity\Editors\$version\Editor\Unity.exe" }
    if (-not (Test-Path $Unity)) { throw "No encuentro Unity $version en $Unity. Fija MOVIMENTE_UNITY con la ruta a Unity.exe." }
    if (Get-Process -Name Unity -ErrorAction SilentlyContinue) {
        throw 'El editor de Unity está abierto. Ciérralo, o usa "MoviMente > Construir para Windows" y corre esto con -SinUnity.'
    }

    Write-Host "Build de Windows con Unity $version (tarda unos minutos)..."
    $log = Join-Path $proyecto 'Builds\build.log'
    New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
    $p = Start-Process -FilePath $Unity -Wait -PassThru -ArgumentList @(
        '-batchmode', '-nographics', '-projectPath', "`"$proyecto`"", '-buildTarget', 'Win64',
        '-executeMethod', 'MoviMente.EditorTools.ConstruirWindows.Construir', '-logFile', "`"$log`"")
    $texto = if (Test-Path $resultado) { Get-Content $resultado -Raw } else { '(sin resultado)' }
    if ($p.ExitCode -ne 0 -or -not $texto.StartsWith('ok')) { throw "Falló el build de Unity: $texto. Log: $log" }
    Write-Host $texto
}

foreach ($necesario in @('MoviMente.exe', 'servidor\node\node.exe', 'servidor\server\src\index.js', 'servidor\controller\public\index.html')) {
    if (-not (Test-Path (Join-Path $build $necesario))) { throw "Falta $necesario en $build" }
}
if (Get-ChildItem (Join-Path $build 'servidor') -Recurse -Include '*.pem', '.env' -ErrorAction SilentlyContinue) {
    throw 'El build trae un certificado o un .env: no se empaqueta.'
}

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
          "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
          "$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'No encuentro Inno Setup 6 (ISCC.exe). Se baja de https://jrsoftware.org/isdl.php' }

$appVersion = (Select-String -Path (Join-Path $proyecto 'ProjectSettings\ProjectSettings.asset') -Pattern '^\s*bundleVersion: (.+)$').Matches[0].Groups[1].Value.Trim()
Write-Host "Instalador $appVersion con $iscc..."
& $iscc "/DAppVersion=$appVersion" (Join-Path $PSScriptRoot 'MoviMente.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup terminó con código $LASTEXITCODE" }
Get-Item (Join-Path $PSScriptRoot "salida\MoviMente-Setup-$appVersion.exe") | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
