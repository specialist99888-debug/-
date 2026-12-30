[CmdletBinding()]
param([switch]$FileSound,[string]$InputFile='Checks/Takes.txt',[ValidateRange(640,1920)][int]$Width=1280,[ValidateRange(0,2160)][int]$Height=0,[int]$Timeout=320)
$ErrorActionPreference='Stop'
if($FileSound){& "$PSScriptRoot/RequireIsolatedAudio.ps1"}
$root=(Resolve-Path "$PSScriptRoot/..").Path
$exe=(Resolve-Path "$root/Builds/NetProbe/PinePanicProbe.exe").Path
& "$PSScriptRoot/CheckSilentBuild.ps1" -GamePath $exe | Out-Null
$out=(New-Item -ItemType Directory -Path "$root/Logs/Reel-$((Get-Date).ToString('HHmmssfff'))").FullName
$lines=@(Get-Content -LiteralPath $InputFile|Where-Object {$_ -match '^[A-Za-z0-9_-]+ '})
if(!$lines.Count){throw 'No review takes'}
$lines | Set-Content -LiteralPath "$out/Views.txt" -Encoding utf8
if(!$Height){$height=[int]($Width*9/16)}
$expected=0
foreach($line in $lines){$expected+=[int]($line.Split(' ')[1])}
$audio=if($FileSound){'-fileSound yes'}else{'-noaudio'}
$arguments="-batchmode $audio -job-worker-count 2 -logFile `"$out/player.log`" -resinShots `"$out`" -shotWidth $Width -shotHeight $height -reel yes"
Write-Output $out
$game=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $arguments -PassThru
try{
    $game.PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
    if(!$game.WaitForExit($Timeout*1000)){throw "timeout $out"}
    $report=Get-Content "$out/player.log"
    $report|Where-Object {$_ -match 'FILM|TAKE |DOWN |END |JOB |PLATE |Exception|^Error|[Cc]rash!!!|[Ss]hader.*unsupported'}|Select-Object -First 70
    if($game.ExitCode -ne 0 -or !($report -match "FILM DONE $expected ") -or (Get-Item "$out/frames.rgb").Length -ne $expected*$Width*$height*3L){throw "Unexpected result $out"}
}finally{
    if(!$game.HasExited -and $game.Path -eq $exe){Stop-Process -InputObject $game -Force}
}
