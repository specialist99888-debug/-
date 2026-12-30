[CmdletBinding()]
param(
    [ValidateRange(2,6)][int]$Players=6,
    [ValidatePattern('^ws://127\.0\.0\.1:[0-9]{1,5}/play$')][string]$Endpoint,
    [switch]$BreakLink,
    [switch]$Graphics,
    [switch]$Cloud
)
$ErrorActionPreference='Stop'
if ([bool]$Endpoint -eq $Cloud.IsPresent){throw "Specify a loopback -Endpoint or explicitly use -Cloud"}
$root=(Resolve-Path "$PSScriptRoot/..").Path
$exe=(Resolve-Path "$root/Builds/NetProbe/PinePanicProbe.exe").Path
& "$PSScriptRoot/CheckSilentBuild.ps1" -GamePath $exe | Out-Null
$out=(New-Item -ItemType Directory -Path "$root/Logs/Clients-$([guid]::NewGuid().ToString('N').Substring(0,12))").FullName
$out|Write-Output
$instances=@{}
function Start-NorthTester([string]$Role){
    $arguments="-batchmode -nographics -noaudio -job-worker-count 1 -logFile `"$out/$Role.log`" -resinProbe $Role -qaDir `"$out`" -players $Players"
    if($Graphics -and $Role -eq 'p0'){
        $arguments=$arguments.Replace('-nographics','-watchClient yes -screen-width 1440 -screen-height 810 -shotWidth 1440 -shotHeight 810')
    }
    if($Endpoint){$arguments+=" -northQA $Endpoint"}
    if($BreakLink){$arguments+=" -dropLink yes"}
    $instances[$Role]=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $arguments -PassThru
}
function Wait-NorthTester([switch]$Invite){
    $until=[datetime]::UtcNow.AddSeconds(154)
    do{
        if($Invite -and (Test-Path -LiteralPath "$out/invite") -and (Get-Item -LiteralPath "$out/invite").Length -ge 8){return}
        $alive=$false
        foreach($role in $instances.Keys){
            $instance=$instances[$role]
            if(!$instance.HasExited){$alive=$true;continue}
            if($instance.ExitCode -ne 0 -or !(Test-Path -LiteralPath "$out/$role.result")){
                Get-Content -LiteralPath "$out/$role.log" -ErrorAction SilentlyContinue | Where-Object {$_ -match 'Ready |Restored |Exception|North transport|Verified |FAIL |Error'}|Select-Object -Last 12
                throw "Failed $role ($($instance.ExitCode))"
            }
        }
        if(!$alive){break}
        Start-Sleep -Milliseconds 250
    } while([datetime]::UtcNow -lt $until)
    if($alive -or $Invite){throw "Client group timed out"}
}
try{
    Start-NorthTester p0
    Wait-NorthTester -Invite
    for($i=1;$i -lt $Players;$i++){Start-NorthTester "p$i"}
    Wait-NorthTester
    if($BreakLink -and !(Test-Path -LiteralPath "$out/returned")){throw "Broken link was not recovered"}
    if($Graphics -and (!(Test-Path -LiteralPath "$out/Crew.png") -or !(Test-Path -LiteralPath "$out/Landing.png") -or !(Test-Path -LiteralPath "$out/FM.png"))){throw "Missing graphics samples"}
    Start-NorthTester resume
    Wait-NorthTester
    foreach($role in $instances.Keys|Sort-Object){
        $status=Get-Content -LiteralPath "$out/$role.result" -Raw
        $status
        if($status -notmatch '^PASS ' -or (Select-String -LiteralPath "$out/$role.log" -Pattern 'Exception|Crash!!!|^Error|^FAIL ' -Quiet)){throw "Client runtime error in $role"}
    }
    "PASS  $Players Unity clients, code, privacy, movement, proximity and radio Opus, FM receiver pickup, tuning, throw, recovery, succession, leave, restart, resume"
}finally{
    foreach($p in $instances.Values){
        if(!$p.HasExited -and $p.Path -eq $exe){Stop-Process -InputObject $p -Force}
    }
    # Invite and isolated test session credentials are private to the run.
    foreach($name in @("invite","seat")){if(Test-Path -LiteralPath "$out/$name"){Remove-Item -LiteralPath "$out/$name"}}
    for($i=0;$i -lt $Players;$i++){
        $d="$out/p$i/Flights"
        if(Test-Path -LiteralPath $d){
            Get-ChildItem -LiteralPath $d -File | Where-Object {$_.Name -match '^[0-9a-f]{32}\.pine(\.(tmp|bak))?$'} | ForEach-Object {Remove-Item -LiteralPath $_.FullName}
        }
    }
}
