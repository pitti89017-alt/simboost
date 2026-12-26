# Prova vera di cattura: una pagina animata in Edge e PresentMon avviato da SimBoost.
$ErrorActionPreference = 'Stop'
$page = Join-Path $env:RUNNER_TEMP 'anima.html'
'<body style="margin:0"><canvas id="c" width="800" height="600"></canvas><script>let x=0,g=c.getContext("2d");(function f(){x=(x+5)%800;g.fillStyle="#000";g.fillRect(0,0,800,600);g.fillStyle="#0f0";g.fillRect(x,200,100,100);requestAnimationFrame(f)})()</script></body>' |
  Set-Content $page
$edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$browser = Start-Process $edge -ArgumentList '--no-first-run', "--user-data-dir=$env:RUNNER_TEMP\edge", "file:///$($page -replace '\\','/')" -PassThru
try {
  Start-Sleep 8
  $ok = $false
  # Sulla macchina di prova non c'è scheda video: se Edge non presenta, si prova il compositore di Windows.
  foreach ($target in 'msedge.exe', 'dwm.exe') {
    $result = "$env:RUNNER_TEMP\misura-$target.txt"
    $p = Start-Process out/SimBoost.exe -ArgumentList '--measure', $target, '10', $result -PassThru
    if (-not $p.WaitForExit(90000)) { $p.Kill(); throw "La cattura non finisce" }
    "Prova $target : $(Get-Content $result -Raw)"
    if (Test-Path "$result.csv") { "Colonne: $(Get-Content "$result.csv" -TotalCount 1)"; "Righe: $((Get-Content "$result.csv").Count)" }
    if ($p.ExitCode -eq 0) { $ok = $true; break }
  }
  if (-not $ok) { throw "Nessun fotogramma catturato" }
  "OK: cattura vera letta da SimBoost"
}
finally { Stop-Process -Id $browser.Id -Force -ErrorAction SilentlyContinue }
