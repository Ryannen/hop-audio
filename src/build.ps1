# Builds Hop.exe with the C# compiler that ships with Windows.
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $md = "$env:WINDIR\System32\WinMetadata"
Set-Location $PSScriptRoot
$opt = @('-nologo', '-target:winexe', '-platform:x64', '-optimize+', '-codepage:65001', '-out:..\Hop.exe', '-win32manifest:app.manifest', '-resource:ui.xaml,ui.xaml', '-resource:app.ico,app.ico')
$opt += Get-ChildItem lang\*.txt | ForEach-Object { "-resource:lang\$($_.Name),lang.$($_.BaseName)" }
if (Test-Path app.ico) { $opt += '-win32icon:app.ico' }
$refs = "$fw\WPF\PresentationFramework.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\WindowsBase.dll", "$fw\System.Xaml.dll", "$fw\System.Runtime.dll", "$fw\System.Web.Extensions.dll", "$fw\System.Runtime.InteropServices.WindowsRuntime.dll", "$md\Windows.Foundation.winmd", "$md\Windows.Devices.winmd", "$md\Windows.Storage.winmd", "$md\Windows.Media.winmd" | ForEach-Object { "-r:$_" }
& "$fw\csc.exe" @opt @refs App.cs Audio.cs Auto.cs Bt.cs BtDriver.cs Chime.cs Diary.cs Donate.cs Ear.cs Health.cs Lang.cs Link.cs Phone.cs Silence.cs Route.cs Update.cs
exit $LASTEXITCODE
