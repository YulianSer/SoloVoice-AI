$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$instDir = $PSScriptRoot
$stageDir = Join-Path $root 'InstallerStage'
$ico = Join-Path $root 'SoloVoice.ico'

$dotnetExe = 'dotnet'
if (Test-Path "$env:USERPROFILE\.dotnet\dotnet.exe") {
    $dotnetExe = "$env:USERPROFILE\.dotnet\dotnet.exe"
}

Write-Host "1. Building SoloVoice AI (Release win-x64)..."
& $dotnetExe build "$root\SoloVoice.csproj" -c Release

Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

Copy-Item "$root\bin\Release\net9.0-windows\win-x64\*" -Destination $stageDir -Recurse -Force
Remove-Item "$stageDir\*.pdb", "$stageDir\*.lib", "$stageDir\selfcheck_report.txt" -Force -ErrorAction SilentlyContinue

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Write-Host "2. Compiling Uninstall.exe..."
& $csc /nologo /target:winexe /optimize+ "/win32icon:$ico" "/out:$stageDir\Uninstall.exe" "$instDir\UninstallProgram.cs"

$zipPath = Join-Path $instDir 'payload.zip'
Remove-Item $zipPath -Force -ErrorAction SilentlyContinue
Compress-Archive -Path "$stageDir\*" -DestinationPath $zipPath -CompressionLevel Optimal
Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue

$setupOut = Join-Path $instDir 'SoloVoice_AI_Setup.exe'
Write-Host "3. Compiling single-file SoloVoice_AI_Setup.exe..."
& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    "/win32icon:$ico" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    "/resource:$zipPath,SoloVoiceSetup.payload.zip" `
    "/resource:$ico,SoloVoiceSetup.SoloVoice.ico" `
    "/out:$setupOut" `
    "$instDir\InstallerProgram.cs"

Remove-Item $zipPath -Force -ErrorAction SilentlyContinue
$versionedOut = Join-Path $root 'SoloVoice_AI_Setup_v1.0.15.exe'
Copy-Item $setupOut -Destination $versionedOut -Force
Write-Host "Done! Output: $setupOut and $versionedOut"
