[CmdletBinding()]
param([ValidateSet("Game","Synthetic","Counter")][string]$Variant="Game")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$vswhere="\Microsoft Visual Studio\Installer\vswhere.exe"
$vs=& (Join-Path ([Environment]::GetFolderPath("ProgramFilesX86")) $vswhere) -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'Install Visual Studio C++ x64 build tools and Windows SDK'}
$envFile=Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$def=""
$target="Assets\StreamingAssets\ResinMic"
if($Variant -eq "Synthetic"){$target="Logs\ResinMicSynthetic";$def="/DRESIN_SYNTHETIC"}
if($Variant -eq "Counter"){$target="Logs\ResinMicCounter";$def="/DRESIN_LOCAL_CHECK"}
Push-Location $root
try {
    [IO.Directory]::CreateDirectory((Join-Path $root 'Logs'))|Out-Null
    [IO.Directory]::CreateDirectory((Join-Path $root 'Assets/StreamingAssets'))|Out-Null
    $argsCL='/nologo /std:c++17 /EHsc /O2 /W4 /WX /MT /utf-8 /DUNICODE /D_UNICODE /D_WIN32_WINNT=0x0A00 '+$def+' /Fo"Logs\Mic'+$Variant+'.obj" /Fe"'+$target+'.exe" "BuildTools\Voice\ResinMic.cpp" ole32.lib uuid.lib /link /Brepro /INCREMENTAL:NO'
    & "$env:ComSpec" /d /s /c ('call "'+$envFile+'" >nul && cl '+$argsCL)
    if($LASTEXITCODE -ne 0){throw "Mic $Variant build failed"}
    Get-Item -LiteralPath "$target.exe" | Select-Object Name,Length
} finally {Pop-Location}
