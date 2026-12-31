[CmdletBinding()]
param([string[]]$EditCases=@(),[string[]]$PlayCases=@())
# Only use a separate headless editor. Never runs the client, changes the PC
# mixer or opens a microphone. Entries are in AgentScripts, outside the build.
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
function Invoke-DistrictCommand {
    $out=& unity command --caller plugin --skill unity-pipeline @args --json
    if($LASTEXITCODE){throw "Pipeline failed $args $out"}
    $out|ConvertFrom-Json
}
function Test-DistrictCase([string]$name,[string]$method='Run'){
    if($name -notmatch '^[A-Za-z0-9_]+$'){throw 'Bad test name'}
    $reply=Invoke-DistrictCommand script run --file "AgentScripts/$name.cs" --entry "$name.$method"
    $reply|ConvertTo-Json -Depth 6|Set-Content -LiteralPath "Logs/Test-$name.txt" -Encoding UTF8
    if($reply.result -notmatch 'PASS|[0-9]/[0-9]'){throw "$name failed $($reply.result)"}
    Write-Output "$name $($reply.result)"
}
function Test-DistrictConsole {
    for($i=0;$i -lt 12;$i++){
        $status=(Invoke-DistrictCommand console status).groundTruth
        if($null -ne $status){break}
        Start-Sleep -Milliseconds 250
    }
    if($null -eq $status){throw 'Editor console unavailable'}
    if($status.compilationFailed -or $status.consoleErrors){
        (Invoke-DistrictCommand console get --level error --tail 4).entries|Select-Object message
        throw 'Editor reported errors'
    }
}
Push-Location $root
try {
    $state=Invoke-DistrictCommand editor status
    if($state.playMode -ne 'stopped' -or $state.sceneDirty -or $state.status -ne 'ready'){throw 'Need an idle editor with the saved District17 scene'}
    Test-DistrictCase SilentSession
    Test-DistrictConsole
    foreach($name in $EditCases){Test-DistrictCase $name}
    Test-DistrictConsole
    if(!$PlayCases.Count){return}
    try {
        $null=Invoke-DistrictCommand editor.playmode start
        for($i=0;$i -lt 50;$i++){
            Start-Sleep -Milliseconds 400
            $state=Invoke-DistrictCommand editor status
            if($state.playMode -eq 'playing' -and $state.frameCount -gt 3){break}
        }
        Test-DistrictCase SilentSession Arm
        foreach($name in $PlayCases){
            if((Invoke-DistrictCommand editor status).playMode -ne 'playing'){throw 'Play Mode stopped'}
            Test-DistrictCase $name
        }
        Test-DistrictCase SilentSession
        Test-DistrictConsole
    } finally {
        if((Invoke-DistrictCommand editor status).playMode -ne 'stopped'){
            $null=Invoke-DistrictCommand editor.playmode stop
        }
    }
} finally {Pop-Location}
