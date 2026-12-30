[CmdletBinding()]
param(
    [ValidateRange(640,3840)][int]$Width=1920,
    [ValidateRange(360,2160)][int]$Height=1080,
    [ValidateRange(60,2000)][int]$Samples=360,
    [ValidateSet('normal','plain','raw','unlit')][string]$Mode='normal',
    [ValidateSet('auto','linear','fsr1','fsr2','dlss','stp','taa')][string]$GPU='auto',
    [ValidateRange(0,4)][int]$Preset=0,
    [ValidateSet('default','low','medium','high','ultra')][string]$Quality='default',
    [string]$Route='Checks/GraphicsRoute.txt',
    [string]$Build='NetProbe',
    [ValidateSet('hdr','ldr')][string]$Buffer='hdr',
    [ValidateRange(0,6)][int]$Crew=0,
    [switch]$DriverPacing,
    [switch]$DX11
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$exe=(Resolve-Path "$root/Builds/$Build/PinePanicProbe.exe").Path
& "$PSScriptRoot/CheckSilentBuild.ps1" -GamePath $exe | Out-Null
$out=(New-Item -ItemType Directory -Path "$root/Logs/Bench-$Quality-$Width-$((Get-Date).ToString('HHmmssfff'))").FullName
$lines=@(Get-Content -LiteralPath $Route |Where-Object {$_ -match '^[A-Za-z0-9_-]+ '})
if(!$lines.Count){throw 'Empty benchmark route'}
$lines|Set-Content -LiteralPath "$out/Views.txt" -Encoding utf8
$api=if($DX11){'-force-d3d11'}else{''}
$argsList="-batchmode -noaudio $api -screen-width $Width -screen-height $Height -logFile `"$out/player.log`" -resinShots `"$out`" -shotWidth $Width -shotHeight $Height -samples $Samples -benchMode $Mode -graphicsTier $Quality -gpuMode $GPU -gpuPreset $Preset -party $Crew -benchBuffer $Buffer"
if($DriverPacing){$argsList+=' -driverPacing yes'}
Write-Output $out
$game=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $argsList -PassThru
try {
    if(!$game.WaitForExit(55000+80*$Samples*$lines.Count)){throw 'Benchmark timeout'}
    $result=Get-Content "$out/player.log"
    $result | Where-Object {$_ -match '^PACING|^BUFFER|^GPU |UPSCALE|VIEW|^BENCH|Exception|^Error|[Cc]rash!!!|[Ss]hader.*unsupported'} | Select-Object -First 30
    if($DriverPacing -and !($result -match '^PACING complete calls=[1-9]')){throw 'No successful low latency driver samples'}
    if($game.ExitCode -ne 0 -or !($result -match 'VIEW DONE') -or @($result -match '^BENCH').Count -ne $lines.Count){throw 'Check benchmark log'}
} finally {
    if(!$game.HasExited -and $game.Path -eq $exe){Stop-Process -InputObject $game -Force}
}
