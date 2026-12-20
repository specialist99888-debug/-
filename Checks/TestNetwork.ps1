param([string]$EditorData = "C:/Program Files/Unity/Hub/Editor/6000.3.24f1/Editor/Data")
$ErrorActionPreference = 'Stop'
$mono = Join-Path $EditorData 'MonoBleedingEdge/bin/mono.exe'
$compiler = Join-Path $EditorData 'DotNetSdkRoslyn/csc.dll'
$reference = Join-Path $EditorData 'NetStandard/ref/2.1.0/netstandard.dll'
$exe = Join-Path $PSScriptRoot ("ResinNetLoopback-{0}.exe" -f [Guid]::NewGuid())
try {
    dotnet $compiler -nologo -langversion:9 -nostdlib "-r:$reference" "-out:$exe" "$PSScriptRoot/../Assets/Scripts/ResinNet.cs" "$PSScriptRoot/ResinNetLoopback.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
    & $mono $exe
    if ($LASTEXITCODE -ne 0) { throw 'Loopback test failed' }
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}
