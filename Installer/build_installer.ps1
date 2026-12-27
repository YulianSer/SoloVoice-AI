$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$instDir = $PSScriptRoot
$stageDir = Join-Path $root 'InstallerStage'
$ico = Join-Path $root 'SoloVoice.ico'

# Single source of truth: read <Version> directly from SoloVoice.csproj
[xml]$csprojXml = Get-Content "$root\SoloVoice.csproj"
$appVersion = ($csprojXml.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1).Trim()
if ([string]::IsNullOrWhiteSpace($appVersion)) {
    throw "Could not read <Version> from SoloVoice.csproj!"
}

$verCsPath = Join-Path $instDir 'InstallerVersion.cs'
@"
using System.Reflection;

[assembly: AssemblyVersion("$appVersion.0")]
[assembly: AssemblyFileVersion("$appVersion.0")]

namespace SoloVoiceCommon
{
    internal static class BuildInfo
    {
        public const string AppVersion = "$appVersion";
    }
}
"@ | Set-Content -Path $verCsPath -Encoding UTF8

$dotnetExe = 'dotnet'
if (Test-Path "$env:USERPROFILE\.dotnet\dotnet.exe") {
    $dotnetExe = "$env:USERPROFILE\.dotnet\dotnet.exe"
}

Write-Host "1. Building SoloVoice AI v$appVersion (Release win-x64)..."
& $dotnetExe build "$root\SoloVoice.csproj" -c Release

Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

Copy-Item "$root\bin\Release\net9.0-windows\win-x64\*" -Destination $stageDir -Recurse -Force
Remove-Item "$stageDir\*.pdb", "$stageDir\*.lib", "$stageDir\selfcheck_report.txt" -Force -ErrorAction SilentlyContinue

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Write-Host "2. Compiling Uninstall.exe (v$appVersion)..."
& $csc /nologo /target:winexe /optimize+ "/win32icon:$ico" "/out:$stageDir\Uninstall.exe" "$instDir\UninstallProgram.cs" "$verCsPath"

$zipPath = Join-Path $instDir 'payload.zip'
Remove-Item $zipPath -Force -ErrorAction SilentlyContinue
Compress-Archive -Path "$stageDir\*" -DestinationPath $zipPath -CompressionLevel Optimal
Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue

$setupOut = Join-Path $instDir 'SoloVoice_AI_Setup.exe'
Write-Host "3. Compiling single-file SoloVoice_AI_Setup.exe (v$appVersion)..."
& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    "/win32icon:$ico" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    "/resource:$zipPath,SoloVoiceSetup.payload.zip" `
    "/resource:$ico,SoloVoiceSetup.SoloVoice.ico" `
    "/out:$setupOut" `
    "$instDir\InstallerProgram.cs" "$verCsPath"

Remove-Item $zipPath -Force -ErrorAction SilentlyContinue
$versionedName = "SoloVoice_AI_Setup_v$appVersion.exe"
$versionedOut = Join-Path $root $versionedName
Copy-Item $setupOut -Destination $versionedOut -Force

$sha256 = (Get-FileHash -Path $versionedOut -Algorithm SHA256).Hash.ToLowerInvariant()
$shaFile = "$versionedOut.sha256"
"$sha256 *$versionedName" | Set-Content -Path $shaFile -NoNewline -Encoding ASCII
Write-Host "Done! Output: $setupOut, $versionedOut (SHA-256: $sha256)"
