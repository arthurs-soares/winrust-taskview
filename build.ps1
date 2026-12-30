$ErrorActionPreference = "Stop"

$srcDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = Join-Path $env:LOCALAPPDATA "WinRust\winrust-taskview"
$modsDir = Join-Path $env:APPDATA "WinRust\mods"
$exePath = Join-Path $installDir "winrust-taskview.exe"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe nao encontrado em $csc"
}

# Stop running instance (works even if elevated via WM_EXIT_APP) before overwriting exe
if (Test-Path $exePath) {
    Start-Process -FilePath $exePath -ArgumentList "--exit" -Wait -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 250
}
Get-Process -Name "winrust-taskview" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 150

New-Item -ItemType Directory -Force -Path $installDir | Out-Null
New-Item -ItemType Directory -Force -Path $modsDir | Out-Null

$csFile = Join-Path $srcDir "TaskView.cs"
& $csc /nologo /target:winexe /optimize+ /debug- /platform:x64 /out:$exePath `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    $csFile

if ($LASTEXITCODE -ne 0) {
    throw "Falha na compilacao (codigo $LASTEXITCODE)"
}

Copy-Item -Force (Join-Path $srcDir "winrust-taskview.txt") (Join-Path $modsDir "winrust-taskview.txt")
Write-Host "Compilado: $exePath"
Write-Host "Mod instalado: $(Join-Path $modsDir 'winrust-taskview.txt')"
