# Rebuilds and restarts the app. While the AirPods are connected, sound keeps playing on them.
$root = Split-Path $PSScriptRoot; $exe = "$root\Hop.exe"; $old = "$root\Hop.$(Get-Date -Format HHmmss).old.exe"
if (Test-Path $exe) { Move-Item $exe $old } # a running program can be renamed, not overwritten
powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\build.ps1"
if ($LASTEXITCODE -ne 0) { if (Test-Path $old) { Move-Item $old $exe }; exit 1 }
# The guard goes first: otherwise it would bring hidden outputs back and the sound would jump to the speakers.
$running = @(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -like "$root\*.exe" })
foreach ($guard in $true, $false) { $running | Where-Object { ($_.CommandLine -match '--guard') -eq $guard } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue } }
Start-Process $exe
Start-Sleep 3; Remove-Item "$root\*.old.exe" -ErrorAction SilentlyContinue
