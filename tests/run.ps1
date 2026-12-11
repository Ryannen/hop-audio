# Simulates everyday situations (Sim.cs). Hop's real logic is compiled with a make-believe PC: nothing on this one is touched.
$ErrorActionPreference = 'Stop'; $src = "$PSScriptRoot\..\src"; $dir = Join-Path ([IO.Path]::GetTempPath()) ('HopSim-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $dir | Out-Null
function Get-Code($f) { [IO.File]::ReadAllText("$src\$f") }
function Edit-Code($text, $from, $to) { if (-not $text.Contains($from)) { throw "not found: $from" }; $text.Replace($from, $to) }
$w = Get-Code Audio.cs; $i = $w.IndexOf('class Ep {'); $j = $w.IndexOf('static class Audio {'); $model = "using System; using System.Collections.Generic;`n" + $w.Substring($i, $j - $i)
$route = Edit-Code (Get-Code Route.cs) 'const string Key = @"Software\Hop";' 'static readonly string Key = World.Key;'
$diary = Edit-Code (Get-Code Diary.cs) 'Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hop", "diary.txt")' 'World.DiaryFile'
$update = Edit-Code (Edit-Code (Get-Code Update.cs) 'const string Api = "https://api.github.com/repos/ryannen/hop-audio/releases?per_page=20", From' 'const string From') 'DownloadString(Api)' 'DownloadString(World.Api)'
$auto = [regex]::Replace((Get-Code Auto.cs), 'public static double Idle\(\) \{[^\n]*', 'public static double Idle() { return World.Idle; }')
$files = @{ 'Model.cs' = $model; 'Route.cs' = $route; 'Diary.cs' = $diary; 'Update.cs' = $update; 'Auto.cs' = $auto; 'Link.cs' = (Get-Code Link.cs); 'Phone.cs' = (Get-Code Phone.cs); 'Lang.cs' = (Get-Code Lang.cs); 'Sim.cs' = [IO.File]::ReadAllText("$PSScriptRoot\Sim.cs") }
foreach ($f in $files.Keys) { [IO.File]::WriteAllText("$dir\$f", $files[$f]) }
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fw\csc.exe" -nologo -target:exe -platform:x64 -codepage:65001 -nowarn:0649,0420 "-out:$dir\Sim.exe" "-r:$fw\System.Web.Extensions.dll" (Get-ChildItem $dir\*.cs).FullName
if ($LASTEXITCODE) { exit 1 }
$n = [int](& "$dir\Sim.exe"); $runs = @()
for ($i = 0; $i -lt $n; $i++) { $p = Start-Process "$dir\Sim.exe" $i -PassThru -WindowStyle Hidden -RedirectStandardOutput "$dir\$i.txt"; $null = $p.Handle; $runs += $p; if ($i % 12 -eq 11) { Start-Sleep 1 } }
$bad = 0; for ($i = 0; $i -lt $n; $i++) { if (-not $runs[$i].WaitForExit(90000)) { Stop-Process $runs[$i]; "FAIL  scenario $i did not finish"; $bad++; continue }; Get-Content "$dir\$i.txt"; if ($runs[$i].ExitCode) { $bad++ } }
"$($n - $bad) of $n"; Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
exit [int]($bad -gt 0)
