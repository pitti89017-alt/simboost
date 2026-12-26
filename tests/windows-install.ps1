# Installa, usa e disinstalla a sessione aperta: solo sulla macchina usa e getta di GitHub.
$ErrorActionPreference = 'Stop'
if (-not $env:CI) { throw "Questo script gira solo nelle prove automatiche." }
$app = "$env:LOCALAPPDATA\Programs\SimBoost"
$exe = "$app\SimBoost.exe"
$data = Join-Path $env:APPDATA 'SimBoost'
$root = Join-Path $env:RUNNER_TEMP 'simboost-installa'
$balanced = '381b4222-f694-41f0-9685-ff5bb260df2e'
$high = '8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

function Assert($condition, $message) { if (-not $condition) { Get-Content "$data\registro.log" -Tail 30; throw $message } else { "OK: $message" } }
function Wait-For($condition, $seconds) { for ($i = 0; $i -lt $seconds * 2; $i++) { if (& $condition) { return $true }; Start-Sleep -Milliseconds 500 }; return $false }
function Priority($p) { $p.Refresh(); "$($p.PriorityClass)" }
function Plan { if ((powercfg /getactivescheme) -match '[0-9a-f]{8}-[0-9a-f-]{27}') { $Matches[0] } }
function Running { @(Get-Process SimBoost -ErrorAction SilentlyContinue) }
function Setup { $p = Start-Process setup\SimBoost-Setup.exe -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru
  if (-not $p.WaitForExit(180000)) { throw "L'installer non finisce" }; $p.ExitCode }
function Measure-Idle($label) {
  Start-Sleep 30
  $p = (Running)[0]; $p.Refresh(); $before = $p.TotalProcessorTime
  Start-Sleep 60
  $p.Refresh()
  $private = (Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)").WorkingSetPrivate
  "MISURA a riposo ($label): CPU {0:N2}% di un core; RAM {1:N0} MB working set privato (colonna Memoria di Gestione attività), {2:N0} MB working set totale, {3:N0} MB privati" -f `
    (($p.TotalProcessorTime - $before).TotalSeconds / 60 * 100), ($private / 1MB), ($p.WorkingSet64 / 1MB), ($p.PrivateMemorySize64 / 1MB)
}

(Get-Process -Id $PID).PriorityClass = 'Normal'
Assert ((Setup) -eq 0 -and (Test-Path $exe)) "installato"
# Immagine della copia installata: solo lì compare la domanda sugli aggiornamenti.
Remove-Item "$data\config.json" -ErrorAction SilentlyContinue
$p = Start-Process $exe -ArgumentList '--screenshot', "$root\foto" -PassThru
if (-not $p.WaitForExit(180000)) { $p.Kill(); throw "Immagine non pronta" }
$b = [Convert]::ToBase64String([IO.File]::ReadAllBytes("$root\foto\scheda-01.png"))
for ($i = 0; $i -lt $b.Length; $i += 4000) { "IMG installata.png $($b.Substring($i, [Math]::Min(4000, $b.Length - $i)))" }
foreach ($file in 'PresentMon.exe', 'PresentMon-LICENSE.txt', 'Tutorial SimBoost.md', 'PROVE-MANUALI.md') { Assert (Test-Path "$app\$file") "c'è $file" }

# Avvio come all'accesso: solo icona.
Remove-Item "$data\config.json" -ErrorAction SilentlyContinue
$first = Start-Process $exe -ArgumentList '--tray' -PassThru
Measure-Idle 'solo icona'
$first.Refresh()
Assert ($first.MainWindowHandle -eq 0) "nessuna finestra con --tray"
# Un secondo avvio mostra la finestra di quello aperto.
Start-Process $exe -Wait
Assert (Wait-For { $first.Refresh(); $first.MainWindowHandle -ne 0 } 15) "il secondo avvio mostra la finestra"
Assert ((Running).Count -eq 1) "una sola copia"
Measure-Idle 'finestra aperta'
$p = Start-Process $exe -ArgumentList '--quit' -PassThru -Wait
Assert ($p.ExitCode -eq 0 -and (Running).Count -eq 0) "--quit chiude l'app (codice $($p.ExitCode), processi rimasti $((Running).Count))"
# Ripetuto: quando --quit torna, l'app deve essere già uscita del tutto (l'installer ne sostituisce i file).
foreach ($i in 1..10) {
  Start-Process $exe -ArgumentList '--tray'
  Start-Sleep 4
  $p = Start-Process $exe -ArgumentList '--quit' -PassThru -Wait
  $left = (Running).Count
  Assert ($p.ExitCode -eq 0 -and $left -eq 0) "chiusura $i di 10 (codice $($p.ExitCode), processi rimasti $left)"
}

# Aggiornamento come lo avvia l'app: chiude quella aperta e la riapre nell'icona.
$old = Start-Process $exe -ArgumentList '--tray' -PassThru
Start-Sleep 5
$p = Start-Process setup\SimBoost-Setup.exe -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/RIAPRI=tray' -PassThru
if (-not $p.WaitForExit(180000)) { throw "L'aggiornamento non finisce" }
Assert ($p.ExitCode -eq 0 -and (Wait-For { $now = Running; $now.Count -eq 1 -and $now[0].Id -ne $old.Id } 30)) "aggiornamento con riapertura"
$now = (Running)[0]; Start-Sleep 5; $now.Refresh()
Assert ($now.MainWindowHandle -eq 0) "riaperta solo nell'icona"
Assert ((Start-Process $exe -ArgumentList '--quit' -PassThru -Wait).ExitCode -eq 0) "chiusa di nuovo"

# Disinstallazione a sessione aperta, con l'avvio automatico acceso.
New-Item -ItemType Directory -Force "$root\Sim", "$root\bg", $data | Out-Null
$shell = "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe"
Copy-Item $shell "$root\Sim\sim.exe"
Copy-Item $shell "$root\bg\bg.exe"
@{ version = 1; realMode = $true; firstRunDone = $true; manualGames = @(@{ name = 'Sim'; installDir = "$root\Sim"; source = 'A mano' })
   executables = @{ "$root\Sim".ToLowerInvariant() = "$root\Sim\sim.exe" }
   categoryChoices = @{ "$root\bg\bg.exe" = 'Slow' } } | ConvertTo-Json -Depth 5 | Set-Content "$data\config.json"
powercfg /setactive $balanced
$bg = Start-Process "$root\bg\bg.exe" -ArgumentList '-NoProfile', '-Command', 'Start-Sleep 600' -PassThru -WindowStyle Hidden
Start-Process $exe -ArgumentList '--tray'
Start-Sleep 10
# Il gioco parte dopo: deve essere riconosciuto anche con il controllo leggero a riposo.
$game = Start-Process "$root\Sim\sim.exe" -ArgumentList '-NoProfile', '-Command', 'Start-Sleep 600' -PassThru -WindowStyle Hidden
Assert (Wait-For { (Priority $bg) -eq 'BelowNormal' -and (Plan) -eq $high } 30) "sessione attiva dall'app installata"
Set-ItemProperty $run SimBoost "`"$exe`" --tray"
Assert ((Setup) -eq 0) "aggiornamento sopra l'app aperta"
Assert ((Running).Count -eq 0 -and (Priority $bg) -eq 'Normal' -and (Plan) -eq $balanced) "l'aggiornamento chiude l'app e ripristina"

Start-Process $exe -ArgumentList '--tray'
Assert (Wait-For { (Priority $bg) -eq 'BelowNormal' -and (Plan) -eq $high } 30) "di nuovo in sessione"
$p = Start-Process "$app\unins000.exe" -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait
Assert (Wait-For { -not (Test-Path $exe) } 60) "programma rimosso"
Assert ((Running).Count -eq 0) "app chiusa"
Assert ((Priority $bg) -eq 'Normal' -and (Plan) -eq $balanced) "impostazioni ripristinate alla disinstallazione"
Assert (-not (Get-ItemProperty $run -ErrorAction SilentlyContinue).SimBoost) "avvio automatico rimosso"
Assert (-not (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -ErrorAction SilentlyContinue).SimBoostRestore) "nessuna voce di ripristino rimasta"

$game, $bg | Stop-Process -Force -ErrorAction SilentlyContinue
Remove-Item "$data\config.json"
