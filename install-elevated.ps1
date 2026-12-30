$ErrorActionPreference = "Stop"

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Start-Process powershell.exe -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    exit
}

$exe = Join-Path $env:LOCALAPPDATA "WinRust\winrust-taskview\winrust-taskview.exe"
if (-not (Test-Path $exe)) {
    throw "Executavel nao encontrado em $exe. Rode build.ps1 primeiro."
}

# Stop any non-elevated instance
Get-Process -Name "winrust-taskview" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 250

# Register elevated logon task (same RunLevel=Highest as WinRust's \topbar, 3s delay so our hook installs AFTER topbar)
$action = New-ScheduledTaskAction -Execute $exe
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
$trigger.Delay = "PT3S"
$principal = New-ScheduledTaskPrincipal -UserId "$env:USERDOMAIN\$env:USERNAME" -LogonType Interactive -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew

Register-ScheduledTask -TaskName "winrust-taskview" -TaskPath "\" -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force | Out-Null

# Start elevated instance immediately
Start-ScheduledTask -TaskName "winrust-taskview" -TaskPath "\"
Start-Sleep -Milliseconds 600

$p = Get-Process -Name "winrust-taskview" -ErrorAction SilentlyContinue
if ($p) {
    Write-Host "OK! winrust-taskview rodando elevado (PID=$($p.Id)). Agora Win+Tab abre o Task View." -ForegroundColor Green
} else {
    Write-Host "Tarefa criada, mas processo nao iniciou." -ForegroundColor Yellow
}
Start-Sleep -Seconds 2
