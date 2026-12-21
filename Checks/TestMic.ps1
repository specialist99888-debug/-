param([string]$EditorData="C:/Program Files/Unity/Hub/Editor/6000.3.24f1/Editor/Data")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
& "$PSScriptRoot/BuildMic.ps1" -Variant Synthetic
$exe=Join-Path $root 'Logs/TestMic.exe'
$fake=Join-Path $root 'Logs/ResinMicSynthetic.exe'
dotnet "$EditorData/DotNetSdkRoslyn/csc.dll" -nologo -langversion:9 -nostdlib "-r:$EditorData/NetStandard/ref/2.1.0/netstandard.dll" "-out:$exe" "$root/Assets/Scripts/MicPipe.cs" "$PSScriptRoot/TestMic.cs"
if ($LASTEXITCODE -ne 0){throw 'Compilation failed'}
& "$EditorData/MonoBleedingEdge/bin/mono.exe" $exe $fake
if ($LASTEXITCODE -ne 0){throw 'Mic tests failed'}
