[CmdletBinding()]
param([ValidateRange(2,6)][int]$Players=2,[switch]$Relay,[switch]$Reject)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$exe=(Resolve-Path "$root/Builds/NetProbe/BlackResinProbe.exe").Path
$via=if($Relay){'relay'}else{'direct'}
$logDir=(New-Item -ItemType Directory -Path "$root/Logs/Probe-$via-$((Get-Date).ToString('HHmmssfff'))").FullName
$port=Get-Random -Minimum 38120 -Maximum 48100
$jobs=[System.Collections.Generic.List[System.Diagnostics.Process]]::new()
function Start-ResinProbe([string]$role){
    $arguments="-batchmode -nographics -job-worker-count 1 -logFile `"$logDir/$role.log`" -resinProbe $role -via $via -players $Players -qaPort $port -qaDir `"$logDir`""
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
        $gateway=(Resolve-Path "$root/Builds/GatewayProbe/ResinRelay.exe").Path
        $proxy=Start-Process -FilePath $gateway -WindowStyle Hidden -ArgumentList "--port $port" -RedirectStandardOutput "$logDir/relay.log" -PassThru
        $jobs.Add($proxy)
    }
    $server=Start-ResinProbe 'host'
    Wait-ProbeFlag 'invite' $server 25
    if($Reject){
        $invalid=Start-ResinProbe 'reject'
        Wait-ProbeFlag 'reject.result' $invalid 17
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
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do{
        Start-Sleep -Milliseconds 300
        $results=@(Get-ChildItem "$logDir/*.result" | Where-Object BaseName -ne 'reject' | Get-Content)
        if($results -match '^FAIL'){break}
    }while(($results.Count -lt $Players) -and $watch.Elapsed.TotalSeconds -lt 51)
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
