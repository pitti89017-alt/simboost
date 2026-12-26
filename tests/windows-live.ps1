# Modifiche vere su processi finti e sul piano energetico: solo sulla macchina usa e getta di GitHub.
$ErrorActionPreference = 'Stop'
if (-not $env:CI) { throw "Questo script gira solo nelle prove automatiche." }
$exe = Join-Path $PWD 'out/SimBoost.exe'
$data = Join-Path $env:APPDATA 'SimBoost'
$root = Join-Path $env:RUNNER_TEMP 'simboost-prova'
$balanced = '381b4222-f694-41f0-9685-ff5bb260df2e'
$high = '8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c'
$runOnce = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce'

function Assert($condition, $message) { if (-not $condition) { Get-Content "$data\registro.log" -Tail 30; throw $message } else { "OK: $message" } }
function Wait-For($condition, $seconds) { for ($i = 0; $i -lt $seconds * 2; $i++) { if (& $condition) { return $true }; Start-Sleep -Milliseconds 500 }; return $false }
function Priority($p) { $p.Refresh(); "$($p.PriorityClass)" }
function Plan { if ((powercfg /getactivescheme) -match '[0-9a-f]{8}-[0-9a-f-]{27}') { $Matches[0] } }

# La macchina di GitHub avvia i passi a priorità ridotta: i processi finti devono nascere Normal.
(Get-Process -Id $PID).PriorityClass = 'Normal'

# Copie di powershell.exe fanno da gioco e da programma in background.
New-Item -ItemType Directory -Force "$root\Sim", "$root\bg", $data | Out-Null
$shell = "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe"
Copy-Item $shell "$root\Sim\sim.exe"
Copy-Item $shell "$root\bg\bg.exe"
@{ version = 1; realMode = $true; usbSuspend = $true; manualGames = @(@{ name = 'Sim'; installDir = "$root\Sim"; source = 'A mano' })
   executables = @{ "$root\Sim".ToLowerInvariant() = "$root\Sim\sim.exe" }
   categoryChoices = @{ "$root\bg\bg.exe" = 'Slow' } } | ConvertTo-Json -Depth 5 | Set-Content "$data\config.json"
# Valore USB (corrente) del piano Prestazioni elevate, se questa macchina ha la voce.
function Usb { $t = (powercfg /query $high 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226) -join "`n"
    $v = [regex]::Matches($t, '0x[0-9a-fA-F]{8}'); if ($v.Count -ge 2) { [int]$v[$v.Count - 2].Value } else { 'assente' } }
powercfg /setacvalueindex $high 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1
$usbBefore = Usb
"MISURA USB prima: $usbBefore"
powercfg /setactive $balanced
if ($LASTEXITCODE -ne 0) { throw "Non riesco a impostare il piano Bilanciato" }

# Il programma in background avvia un figlio quando trova il file segnale.
$child = "while (-not (Test-Path '$root\go')) { Start-Sleep -Milliseconds 300 }; " +
         "(Start-Process '$root\bg\bg.exe' -ArgumentList '-NoProfile','-Command','Start-Sleep 600' -PassThru -WindowStyle Hidden).Id | Set-Content '$root\child.txt'; Start-Sleep 600"
$bg = Start-Process "$root\bg\bg.exe" -ArgumentList '-NoProfile', '-Command', $child -PassThru -WindowStyle Hidden
$app = Start-Process $exe -PassThru

# Consumo a riposo, senza gioco.
Start-Sleep 30
$app.Refresh(); $before = $app.TotalProcessorTime
Start-Sleep 60
$app.Refresh()
"MISURA a riposo: CPU {0:N2}% di un core, RAM {1:N0} MB (working set), {2:N0} MB privati" -f (($app.TotalProcessorTime - $before).TotalSeconds / 60 * 100), ($app.WorkingSet64 / 1MB), ($app.PrivateMemorySize64 / 1MB)
Assert ((Priority $bg) -eq 'Normal' -and (Plan) -eq $balanced) "senza gioco non cambia nulla"

$game = Start-Process "$root\Sim\sim.exe" -ArgumentList '-NoProfile', '-Command', 'Start-Sleep 600' -PassThru -WindowStyle Hidden
Assert (Wait-For { (Priority $bg) -eq 'BelowNormal' } 30) "programma in background rallentato"
Assert (Wait-For { (Priority $game) -eq 'AboveNormal' } 15) "gioco in Above Normal"
Assert (Wait-For { (Plan) -eq $high } 15) "piano Prestazioni elevate"
if ($usbBefore -ne 'assente') { Assert (Wait-For { (Usb) -eq 0 } 15) "sospensione USB disattivata" }
Assert (Wait-For { ((powercfg /requests) -join "`n") -match 'SimBoost' } 15) "schermo e sistema segnalati in uso"
New-Item "$root\go" -ItemType File | Out-Null
Assert (Wait-For { Test-Path "$root\child.txt" } 15) "figlio avviato"
Start-Sleep 8
$kid = Get-Process -Id (Get-Content "$root\child.txt")
Assert ((Priority $kid) -eq 'BelowNormal') "il figlio eredita la priorità ridotta"
$journal = Get-Content "$data\journal.json" -Raw
"MISURA voci EcoQoS nel journal: $(([regex]::Matches($journal, '"ecoqos"')).Count)"

Stop-Process -Id $game.Id -Force
Assert (Wait-For { (Priority $bg) -eq 'Normal' -and (Plan) -eq $balanced } 60) "ripristino alla chiusura del gioco"
Assert ((Priority $kid) -eq 'Normal') "ripristinato anche il figlio"
Assert (Wait-For { ((powercfg /requests) -join "`n") -notmatch 'SimBoost' } 10) "richiesta di schermo acceso rimossa"
Assert ((Get-Content "$data\registro.log" -Raw) -match 'Traffico di rete') "resoconto della sessione scritto"
if ($usbBefore -ne 'assente') { Assert ((Usb) -eq $usbBefore) "sospensione USB ripristinata" }

# App uccisa a metà sessione, poi il comando registrato per il prossimo accesso.
$game = Start-Process "$root\Sim\sim.exe" -ArgumentList '-NoProfile', '-Command', 'Start-Sleep 600' -PassThru -WindowStyle Hidden
Assert (Wait-For { (Priority $bg) -eq 'BelowNormal' -and (Plan) -eq $high } 30) "seconda sessione"
Stop-Process -Id $app.Id -Force
$command = (Get-ItemProperty $runOnce).SimBoostRestore
Assert ($command -like '*--restore') "voce di avvio presente dopo l'uccisione dell'app"
Start-Process cmd -ArgumentList '/c', $command -Wait
Assert ((Priority $bg) -eq 'Normal' -and (Plan) -eq $balanced) "ripristino dopo l'uccisione dell'app"
Assert (-not (Get-ItemProperty $runOnce -ErrorAction SilentlyContinue).SimBoostRestore) "voce di avvio rimossa"

Get-Content "$data\registro.log" -Tail 15
$game, $bg, $kid | Stop-Process -Force -ErrorAction SilentlyContinue
Remove-Item "$data\config.json"
