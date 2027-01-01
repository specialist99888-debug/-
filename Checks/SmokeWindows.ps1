[CmdletBinding()]
param([string]$GamePath="",[switch]$Graphics,[switch]$VerifyOnly)
if($VerifyOnly -and $Graphics){throw 'Choose binary verification or a graphics launch'}
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
if(!$GamePath){$GamePath="$root/Builds/Windows-0.12.0/PINE & PANIC.exe"}
$exe=(Resolve-Path -LiteralPath $GamePath).Path
& "$PSScriptRoot/CheckSilentBuild.ps1" -GamePath $exe -Retail | Out-Null
$data=Join-Path (Split-Path -Parent $exe) 'PINE & PANIC_Data'
$cecil=Get-ChildItem "$root/Library/PackageCache/com.unity.nuget.mono-cecil@*/Mono.Cecil.dll" | Select-Object -First 1
Add-Type -Path $cecil.FullName
$asm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$data/Managed/Assembly-CSharp.dll")
try{
    $types=@($asm.MainModule.Types)
    foreach($type in 'NorthSession','FlightBook','Mira','SeverFM','SeverCabinet','ChestArt','GuestTravel','MovementWire','CrewVoice','MicPipe','VoiceOutput','SpeechCodec','Shift','Contract','PictureOptions','PineGPU','PineUpscaler','PinePacing','WildArt','BearArt','TrapArt','BriarArt','PawTrail'){
        if(!($types.Name -contains $type)){throw "No $type"}
    }
    # PreviewDisplay is the fifteen-second display confirmation used in the public build.
    $request=$asm.MainModule.GetType('NorthSession/Request')
    $init=$request.Methods.Where({$_.Name -eq '.ctor'})[0].Body.Instructions
    $mark=$init.Where({$_.OpCode.Name -eq 'stfld' -and $_.Operand.Name -eq 'grove'})
    if($mark.Count -ne 1 -or $mark[0].Previous.OpCode.Name -ne 'ldc.i4.1'){throw 'Woodland capability not enabled by default'}
    $contract=$asm.MainModule.GetType('Contract')
    foreach($name in 'ReadFieldFrame','ReadForestFrame','RecorderStep','ForestLoss','get_Prowling'){
        if($contract.Methods.Name -notcontains $name){throw "Missing contract logic $name"}
    }
    $testMethods=@($types|ForEach-Object {$_.Methods}|Where-Object Name -Match '^(Probe|ViewTick|ViewInit|ViewSetup|Preview(?!Display$)|Reel|Direct$|FilmReady|FilmTick|BenchTick|PrepareBench|EndSample|AirTest|RadioCheck|StartRadioCheck|BeginOfflineMix|EndOfflineMix|waveOutGetNumDevs|StartHuntMix|CheckHuntMix|CheckEncounterMix|HuntMixFrame|PlaceThreat)')
    if($testMethods.Count){throw "Unexpected test driver in release: $($testMethods.Name)"}
    if($asm.MainModule.GetTypeReferences().FullName -contains 'UnityEngine.Microphone'){throw 'Synchronous Unity microphone left in player'}
    if($asm.MainModule.GetType('ResinNet').Methods.Name -contains 'Host'){throw 'Legacy transport in release'}
    if(!($asm.MainModule.AssemblyReferences.Name -contains 'UnityEngine.VideoModule')){throw 'Missing video support'}
    if(($asm.MainModule.AssemblyReferences.Name -contains 'FishNet.Runtime') -or ($types.Name -contains 'FishSession') -or ($types.Name -contains 'WorldPipe')){throw 'Wrong build type or old multiplayer'}
    if($asm.MainModule.GetTypeReferences().FullName -notcontains 'System.Net.WebSockets.ClientWebSocket'){throw 'Missing North WebSocket transport'}
    if($asm.MainModule.AssemblyReferences.Name -notcontains 'UnityEngine.IMGUIModule'){throw 'Missing player UI'}
    if($asm.MainModule.GetType('NorthSession').Fields.Where({$_.Name -eq "Server"}).Constant -ne "wss://pine-and-panic-north.onrender.com/play"){throw 'Unexpected endpoint'}
}finally{$asm.Dispose()}
foreach($lib in 'Opus','PineLatency'){
    if(!(Test-Path -LiteralPath "$data/Plugins/x86_64/$lib.dll")){throw "Missing $lib"}
}
foreach($lib in 'AMDUnityPlugin','NVUnityPlugin','nvngx_dlss'){
    if(!(Test-Path -LiteralPath (Join-Path (Split-Path -Parent $exe) "$lib.dll"))){throw "Missing $lib"}
}
foreach($name in 'ResinMic.exe','Briefing.mp4'){
    $helper=Join-Path $data "StreamingAssets/$name"
    if((Get-FileHash -LiteralPath $helper).Hash -ne (Get-FileHash "$root/Assets/StreamingAssets/$name").Hash){throw "Missing or changed $name"}
}
if($VerifyOnly){
    "PASS  Release binaries, libraries, network, briefing, absence of the test driver. No player was launched."
    return
}
$log=Join-Path $root "Logs/Smoke0120-$((Get-Date).ToString('HHmmssfff')).log"
$render=if($Graphics){''}else{'-nographics'}
$game=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList "-batchmode -noaudio $render -job-worker-count 2 -logFile `"$log`"" -PassThru
try {
    if($game.WaitForExit(9700)){throw "Exited with code $($game.ExitCode). See $log"}
    $report=Get-Content $log
    $errors=@($report|Where-Object {$_ -match 'Exception|IMGUI module is stripped|not supported on this GPU|Could not load|^Error|[Cc]rash!!!|script .* missing|failed to load|^Shader error'})
    if($errors.Count){$errors|Select-Object -First 12;throw "Launch errors in $log"}
    if(!($report -match 'UnloadTime:')){throw "Did not load in time, see $log"}
    $report|Where-Object {$_ -match 'engine version|Direct3D|Renderer:|UnloadTime'}
    "PASS Release player loaded. North WSS + Opus, no test driver and no legacy TCP backend. $log"
}finally{if(!$game.HasExited -and $game.Path -eq $exe){Stop-Process -InputObject $game -Force}}
