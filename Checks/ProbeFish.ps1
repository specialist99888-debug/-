[CmdletBinding()]
param([ValidateRange(2,6)][int]$Players=2,[switch]$Online,[switch]$MicStall,[switch]$Relay,[switch]$Reject,[switch]$Cycle,[string]$GatewayPath="")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$exe=(Resolve-Path "$root/Builds/NetProbe/BlackResinProbe.exe").Path
if($Cycle -and $Players -ne 6){throw 'Use -Players 6 to test a full room'}
$render='-nographics -noaudio'
$testCycle=if($Cycle){'yes'}else{'no'}
if($Online -and $Relay){throw 'Use one transport per test'}
$via=if($Online){'online'}elseif($Relay){'relay'}else{'direct'}
$logDir=(New-Item -ItemType Directory -Path "$root/Logs/Probe-$via-$((Get-Date).ToString('HHmmssfff'))").FullName
$port=Get-Random -Minimum 38120 -Maximum 48100
$micMode=if($MicStall){'synthetic'}else{'normal'}
$fake=Join-Path $root 'Logs/ResinMicSynthetic.exe'
if(!(Test-Path -LiteralPath $fake)){& "$PSScriptRoot/BuildMic.ps1" -Variant Synthetic}
Copy-Item -LiteralPath $fake -Destination "$root/Builds/NetProbe/ResinMicSynthetic.exe"
$jobs=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-ResinProbe([string]$role){
    $arguments="-batchmode $render -job-worker-count 1 -logFile `"$logDir/$role.log`" -micProbe $micMode -resinProbe $role -via $via -players $Players -cycle $testCycle -qaPort $port -qaDir `"$logDir`""
    $game=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $arguments -PassThru
    $jobs.Add($game)
    return $game
}
function Wait-ProbeFlag([string]$file,[System.Diagnostics.Process]$process,[int]$seconds){
    $watch=[Diagnostics.Stopwatch]::StartNew()
    while(!(Test-Path -LiteralPath "$logDir/$file")){
        if($process.HasExited -or $watch.Elapsed.TotalSeconds -gt $seconds){throw "No $file in $logDir"}
        Start-Sleep -Milliseconds 180
    }
}
Write-Output $logDir
try {
    if($Relay){
        if(!$GatewayPath){$GatewayPath="$root/Builds/GatewayProbe/ResinRelay.exe"}
        $gateway=(Resolve-Path -LiteralPath $GatewayPath).Path
        $proxy=Start-Process -FilePath $gateway -WindowStyle Hidden -ArgumentList "--port $port" -RedirectStandardOutput "$logDir/relay.log" -PassThru
        $jobs.Add($proxy)
    }
    $server=Start-ResinProbe 'host'
    Wait-ProbeFlag 'invite' $server 35
    if($Reject){
        $invalid=Start-ResinProbe 'reject'
        Wait-ProbeFlag 'reject.result' $invalid 38
        $invalid.WaitForExit(3000)|Out-Null
        $msg=Get-Content -LiteralPath "$logDir/reject.result"
        Write-Output $msg
        if($msg -notmatch '^PASS'){throw 'Join refusal failed'}
    }
    $clients=@()
    for($i=1;$i -lt $Players;$i++){
        $clients+=Start-ResinProbe "guest$i"
        Start-Sleep -Milliseconds 290
    }
    if($Cycle){
        Wait-ProbeFlag 'full' $server 38
        $extra=Start-ResinProbe 'extra'
        Wait-ProbeFlag 'extra.result' $extra 33
        $extra.WaitForExit(3000)|Out-Null
        $msg=Get-Content -LiteralPath "$logDir/extra.result"
        Write-Output $msg
        if($msg -notmatch '^PASS'){throw 'Full room did not refuse entry'}
    }
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do{
        Start-Sleep -Milliseconds 300
        $results=@(Get-ChildItem "$logDir/*.result" | Where-Object {$_.BaseName -notin 'reject','extra'} | Get-Content)
        if($results -match '^FAIL'){break}
    }while(($results.Count -lt $Players) -and $watch.Elapsed.TotalSeconds -lt 92)
    if($Cycle){(Select-String -Path "$logDir/host.log" -Pattern "REJOINED").Line}
    $results
    if($results.Count -ne $Players -or $results -match '^FAIL'){throw "FishNet test failed in $logDir"}
    foreach($game in @($server)+$clients){
        if(!$game.WaitForExit(5000) -or $game.ExitCode -ne 0){throw "Unexpected exit in $logDir"}
    }
    $issues=Select-String -Path "$logDir/*.log" -Pattern 'Exception|NullReference|Could not load|^Error|[Cc]rash!!!' | Where-Object {$_.Line -notmatch 'UnityEngine.StackTraceUtility'}
    if($issues){$issues|Select-Object -First 5;throw 'Check logs'}
}finally{
    foreach($p in $jobs){
        if(!$p.HasExited -and ($p.Path -eq $exe -or ($Relay -and $p.Path -eq $gateway))){Stop-Process -InputObject $p -Force}
    }
    if(Test-Path -LiteralPath "$logDir/invite"){Remove-Item -LiteralPath "$logDir/invite"}
}
