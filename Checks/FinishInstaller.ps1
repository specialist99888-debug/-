[CmdletBinding()]
param([string]$Folder,[switch]$Review)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
if(!$Folder){$Folder=Get-Content "$root/Logs/InstallerLast.txt" -First 1}
$Folder=(Resolve-Path -LiteralPath $Folder).Path
if(!(Split-Path $Folder -Parent).Equals((Resolve-Path "$root/Logs").Path) -or ((Split-Path $Folder -Leaf) -notmatch '^Installer-\d{8}-\d{9}$')){throw 'Wrong test path'}
$data=Get-Content -Raw -LiteralPath "$Folder/Manifest.json"|ConvertFrom-Json
if($data.sample -and !$Review){throw 'Sample packages are only for QA'}
if($data.version -notmatch '^\d+\.\d+\.\d+$' -or ($data.code -notmatch '^\{[a-f0-9-]{36}\}$') -or $data.hash -ne (Get-FileHash -LiteralPath "$Folder/Forest.msi").Hash){throw 'Wrong payload'}
$art=Join-Path $root 'BuildTools\Art'
$src=Join-Path $root 'BuildTools\Installer'
$out=Join-Path $root "Builds\PINE-and-PANIC-Setup-$($data.version).exe"
$payload=@"
using System.Reflection;
[assembly: AssemblyTitle("PINE & PANIC  /  Установка")]
[assembly: AssemblyCompany("Pine District")]
[assembly: AssemblyProduct("PINE & PANIC")]
[assembly: AssemblyVersion("$($data.version).0")]
[assembly: AssemblyFileVersion("$($data.version).0")]
namespace PineDistrict{
    internal static class Payload{
        public const string Code="$($data.code)",Hash="$($data.hash)",Version="$($data.version)";
        public const int Longest=$([int]$data.longest),Count=$([int]$data.files);
        public const long Bytes=$([long]$data.bytes)L;
    }
}
"@
$payload|Set-Content -LiteralPath "$Folder/Payload.cs" -Encoding utf8
function Build-Launcher([string]$Path,[switch]$QA){
    $opts=@('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Core.dll',
        "/win32icon:$art\NightWatch.ico","/win32manifest:$src\App.manifest","/resource:$Folder\Forest.msi,Forest.msi","/resource:$Folder\game.files,game.files","/resource:$art\WetShift.png,Poster","/out:$Path")
    if($QA){$opts+='/define:QA'}
    & "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" @opts "$Folder\Payload.cs" "$src\Trail.cs"
    if($LASTEXITCODE -ne 0){throw "Compilation failed $LASTEXITCODE"}
}
if(!$Review){Build-Launcher $out}
Build-Launcher "$Folder\Survey.exe" -QA
& "$PSScriptRoot/TestInstaller.ps1" -Folder $Folder -Review:$Review
if(!$Review){Get-FileHash -LiteralPath $out|Format-List Path,Hash}
