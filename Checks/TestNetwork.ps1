[CmdletBinding()]
param([switch]$UnitOnly,[switch]$Directory,[ValidateSet("2","3","4","5","6")][string]$Players)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$go=if(Get-Command go -ErrorAction SilentlyContinue){"go"}else{(Resolve-Path "$root/Logs/OnlineSDK/go/bin/go.exe").Path}
if(!$UnitOnly -and !(Test-Path -LiteralPath "$root/Builds/WorldWindows/PineWorld.exe")){throw "Build WorldBuild.Windows first"}
if($Players -and !(Test-Path -LiteralPath "$root/Builds/NetProbe/PinePanicProbe.exe")){throw "Build ProbeBuild.Run first"}
if($Players){& "$PSScriptRoot/CheckSilentBuild.ps1" | Out-Null}
$previous=@{}
foreach($name in 'NORTH_TEST','NORTH_NETPROBE','NORTH_PUBLIC_TEST'){$previous[$name]=[Environment]::GetEnvironmentVariable($name)}
Push-Location "$root/BuildTools/North"
try{
    $env:NORTH_TEST=if($UnitOnly){"0"}else{"1"}
    $env:NORTH_NETPROBE=$Players
    $env:NORTH_PUBLIC_TEST=if($Directory){"1"}else{"0"}
    & $go test -count=1 -v -timeout 260s .
    if($LASTEXITCODE){throw "North test failed"}
}finally{
    Pop-Location
    foreach($name in $previous.Keys){[Environment]::SetEnvironmentVariable($name,$previous[$name])}
}
