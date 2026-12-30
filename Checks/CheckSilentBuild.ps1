# Inspect the built game without loading UnityPlayer, driving a GPU, or opening audio.
# This also rejects old copies of the test player before unattended test runs.
[CmdletBinding()]
param([string]$GamePath,[switch]$Retail)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
if(!$GamePath){$GamePath="$root/Builds/NetProbe/PinePanicProbe.exe"}
$exe=Get-Item -LiteralPath $GamePath
$folder=Join-Path $exe.DirectoryName ($exe.BaseName+'_Data')
$cecil=Get-ChildItem "$root/Library/PackageCache/com.unity.nuget.mono-cecil@*/Mono.Cecil.dll" | Select-Object -First 1
Add-Type -Path $cecil.FullName
$asm=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$folder/Managed/Assembly-CSharp.dll")
try{
    function Assert-OrderedCalls([string]$TypeName,[string]$Name,[string[]]$Sequence) {
        $method=$asm.MainModule.GetType($TypeName).Methods.Where({$_.Name -eq $Name})|Select-Object -First 1
        if(!$method){throw "Missing $TypeName.$Name"}
        $ops=$method.Body.Instructions
        $pos=0
        foreach($expected in $Sequence){
            while($pos -lt $ops.Count -and !$ops[$pos].ToString().Contains($expected)){$pos++}
            if($pos -ge $ops.Count){throw "No silent guard $expected in $TypeName.$Name. Rebuild before testing."}
            $pos++
        }
    }
    Assert-OrderedCalls Shift Awake @('PineAudio::get_Silent','AudioListener::set_volume','AudioListener::set_pause','PineAudio::get_Silent','AddComponent<UnityEngine.AudioListener>')
    Assert-OrderedCalls PineAudio .ctor @('PineAudio::get_Silent','brfalse','ret','PineAudio::Source')
    Assert-OrderedCalls VoiceLine Open @('Application::get_isBatchMode','PineAudio::get_Silent','ret','AddComponent<UnityEngine.AudioSource>')
    Assert-OrderedCalls Shift PlayBriefing @('Application::get_isBatchMode','VideoPlayer::set_audioOutputMode','VideoPlayer::set_controlledAudioTrackCount')
    if($Retail){
        Assert-OrderedCalls PineAudio get_Silent @('Application::get_isBatchMode','ret')
        if($asm.MainModule.GetType('Shift').Methods.Name -contains 'BeginOfflineMix'){throw 'Test capture present in retail game'}
    }else{
        Assert-OrderedCalls PineAudio get_Silent @('PineAudio::OfflineExport','ldc.i4.0','ceq','ret')
        Assert-OrderedCalls Shift BeginOfflineMix @('Application::get_isBatchMode','NoAudioObjects','waveOutGetNumDevs','brtrue','AudioRenderer::Start','PineAudio::OfflineExport','AddComponent<UnityEngine.AudioListener>')
        Assert-OrderedCalls Shift EndOfflineMix @('AudioListener::set_pause','AudioListener::set_volume','AudioRenderer::Stop')
        Assert-OrderedCalls Shift ViewInit @('AudioListener::get_pause','NoAudioObjects')
        Assert-OrderedCalls Shift ProbeTick @('AudioListener::get_pause','NoAudioObjects')
        Assert-OrderedCalls VoiceLine Decode @('Application::get_isBatchMode','MixInMemory','ret','VoiceOutput::audioQueue','AudioSource::Play')
    }
    "PASS  $($exe.Name)  Silent automation verified from compiled code. No playback."
}finally{$asm.Dispose()}
