[CmdletBinding()]
param([string]$InputFile='Logs/Views.txt',[ValidateRange(640,3840)][int]$Width=1600,[ValidateRange(0,2160)][int]$Height=0,[switch]$DefaultAPI,
    [ValidateSet('auto','linear','fsr1','fsr2','dlss','stp','taa','cycle')][string]$GPU='auto',
    [ValidateRange(0,4)][int]$Preset=0,
    [ValidateSet('low','medium','high','ultra','clean','glow','lens','max')][string]$Quality='high',
    [ValidateRange(55,90)][int]$Angle=68)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$exe=(Resolve-Path "$root/Builds/NetProbe/PinePanicProbe.exe").Path
& "$PSScriptRoot/CheckSilentBuild.ps1" -GamePath $exe | Out-Null
$out=(New-Item -ItemType Directory -Path "$root/Logs/Player-$((Get-Date).ToString('HHmmssfff'))").FullName
Copy-Item -LiteralPath $InputFile -Destination "$out/Views.txt"
$lines=@(Get-Content -LiteralPath "$out/Views.txt" | Where-Object {$_ -match '^[A-Za-z0-9_-]+ '})
if(!$lines.Count){throw "No views configured"}
$lines|Set-Content -LiteralPath "$out/Views.txt" -Encoding utf8
if(!$Height){$Height=[int]($Width*9/16)}
$api=if($DefaultAPI){""}else{"-force-d3d11"}
$argsList="-batchmode -noaudio $api -screen-width $Width -screen-height $height -logFile `"$out/player.log`" -resinShots `"$out`" -shotWidth $Width -shotHeight $Height -graphicsTier $Quality -gpuMode $GPU -gpuPreset $Preset -viewAngle $Angle"
Write-Output $out
$game=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $argsList -PassThru
try {
    if(!$game.WaitForExit(35000+5000*$lines.Count)){throw 'Graphics test timeout'}
    $result=Get-Content "$out/player.log"
    if(($result -match "Exception|Shader error|GPU .+ / .+ / using single|Render Graph Execution error|^Error|[Cc]rash!!!").Count){throw "Rendering failed in $out"}
    $result | Where-Object {$_ -match 'GPU |UPSCALE|VIEW|MEASURE|Exception|^Error|[Cc]rash!!!|[Ss]hader.*unsupported'} | Select-Object -First ($lines.Count+24)
    if($game.ExitCode -ne 0 -or !($result -match 'VIEW DONE') -or @($result -match 'MEASURE').Count -ne $lines.Count){throw 'Unexpected result from player'}
} finally {
    if(!$game.HasExited -and $game.Path -eq $exe){Stop-Process -InputObject $game -Force}
}
