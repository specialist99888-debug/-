[CmdletBinding()]
param([string]$Editor="C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$vswhere="\Microsoft Visual Studio\Installer\vswhere.exe"
$vs=& (Join-Path ([Environment]::GetFolderPath("ProgramFilesX86")) $vswhere) -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'Install Visual Studio C++ x64 build tools and Windows SDK'}
$envFile=Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'

# Fetch only official SDK sources at pinned revisions. A player download
# includes the plugin and notices. No SDK or compiler needed for play.
function Get-GraphicsSdk([string]$Repo,[string]$Revision){
    $folder=Join-Path $root ('Logs/'+$Repo.Split('/')[1])
    if(!(Test-Path -LiteralPath $folder)){
        git init -q $folder
        if($LASTEXITCODE){throw 'Cannot prepare local SDK cache'}
        git -C $folder -c credential.interactive=false fetch --depth 1 "https://github.com/$Repo.git" $Revision
        if($LASTEXITCODE){throw "Cannot fetch $Repo"}
        git -C $folder checkout -q --detach FETCH_HEAD
        if($LASTEXITCODE){throw "Cannot read $Repo"}
    }
    if((git -C $folder rev-parse HEAD) -ne $Revision -or (git -C $folder status --porcelain)){throw "Check SDK version in $folder"}
}
Push-Location $root
try {
    [IO.Directory]::CreateDirectory((Join-Path $root 'Logs'))|Out-Null
    $headers=Join-Path $Editor 'Data/PluginAPI'
    if(!(Test-Path -LiteralPath "$headers/IUnityGraphicsD3D12.h")){throw "Missing Unity plugin headers in $headers"}
    Get-GraphicsSdk 'GPUOpen-LibrariesAndSDKs/AntiLag2-SDK' '390aa4a8c8655d0ae6e90079db2c85e103a96da3'
    Get-GraphicsSdk 'NVIDIA/nvapi' '51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e'
    $argsCL='/nologo /std:c++17 /EHsc /O2 /W4 /WX /MT /LD /utf-8 /DUNICODE /D_UNICODE /D_WIN32_WINNT=0x0A00 /I"'+$headers+'" /I"Logs\AntiLag2-SDK" /I"Logs\nvapi" /Fo"Logs\PineLatency.obj" /Fe"Logs\PineLatency.dll" "BuildTools\Latency\PineLatency.cpp" "Logs\nvapi\amd64\nvapi64.lib" user32.lib advapi32.lib /link /Brepro /INCREMENTAL:NO /IMPLIB:Logs\PineLatency.lib'
    & "$env:ComSpec" /d /s /c ('call "'+$envFile+'" >nul && cl '+$argsCL)
    if($LASTEXITCODE -ne 0){throw 'Graphics plugin build failed'}
    Copy-Item -LiteralPath 'Logs/PineLatency.dll' -Destination 'Assets/Plugins/x86_64/PineLatency.dll'
    Get-Item -LiteralPath 'Assets/Plugins/x86_64/PineLatency.dll'|Select-Object Name,Length
} finally {Pop-Location}
