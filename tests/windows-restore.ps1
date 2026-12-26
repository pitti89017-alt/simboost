# Prova su una macchina usa e getta (GitHub Actions): scrive davvero la voce RunOnce dell'utente.
$ErrorActionPreference = 'Stop'
if (-not $env:CI) { throw "Questo script gira solo nelle prove automatiche." }
$exe = Join-Path $PWD 'out/SimBoost.exe'
$runOnce = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce'
$folder = Join-Path $env:APPDATA 'SimBoost\simulazione'

function Invoke-SimBoost($argument) {
    $p = Start-Process $exe -ArgumentList $argument -PassThru
    if (-not $p.WaitForExit(120000)) { $p.Kill(); throw "$argument non ha finito in tempo" }
    if ($p.ExitCode -ne 0) { throw "$argument uscito con $($p.ExitCode)" }
}
function Get-Trigger { (Get-ItemProperty $runOnce -ErrorAction SilentlyContinue).SimBoostRestoreDemo }
function Get-Plan { (Get-Content "$folder\stato.json" -Raw | ConvertFrom-Json).piano }
function Assert($condition, $message) { if (-not $condition) { throw $message } else { "OK: $message" } }

# 1. Sessione interrotta, poi il comando registrato per il prossimo accesso.
Invoke-SimBoost '--demo-start'
$command = Get-Trigger
Assert ($command -like '*--restore') "voce di avvio registrata"
Assert ((Get-Plan) -eq 'Prestazioni elevate') "valori modificati"
Remove-ItemProperty $runOnce -Name SimBoostRestoreDemo   # come fa Windows prima di eseguirla
Start-Process cmd -ArgumentList '/c', $command -Wait
Assert ((Get-Plan) -eq 'Bilanciato') "ripristinato dal comando registrato"
Assert (-not (Get-Trigger)) "voce di avvio rimossa"

# 2. Sessione interrotta, poi l'app riaperta normalmente.
Invoke-SimBoost '--demo-start'
$app = Start-Process $exe -PassThru
for ($i = 0; $i -lt 60 -and (Get-Plan) -ne 'Bilanciato'; $i++) { Start-Sleep 1 }
Stop-Process -Id $app.Id -Force
Assert ((Get-Plan) -eq 'Bilanciato') "ripristinato alla riapertura"
Assert (-not (Get-Trigger)) "voce di avvio rimossa"
