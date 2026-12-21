[CmdletBinding()]
param([switch]$CheckDevice)
$ErrorActionPreference='Stop'
if(!$CheckDevice){throw "Local microphone counter requires explicit consent and -CheckDevice"}
# A dedicated counter compiled without the PCM copying/output branch.
# Only packet count and timings can cross the stdout pipe.
& "$PSScriptRoot/BuildMic.ps1" -Variant Counter | Out-Null
$info=[Diagnostics.ProcessStartInfo]::new((Resolve-Path "$PSScriptRoot/../Logs/ResinMicCounter.exe").Path,"--check")
$info.UseShellExecute=$false
$info.CreateNoWindow=$true
$info.WindowStyle='Hidden'
$info.RedirectStandardInput=$true
$info.RedirectStandardOutput=$true
$watch=[Diagnostics.Stopwatch]::StartNew()
$counter=[Diagnostics.Process]::Start($info)
try {
    $stream=$counter.StandardInput.BaseStream
    $stream.WriteByte(33)
    $stream.Flush()
    while(!$counter.WaitForExit(60)){
        if($watch.ElapsedMilliseconds -gt 4100){throw "Counter timed out"}
        try { $stream.WriteByte(43); $stream.Flush() } catch [IO.IOException]{break}
    }
    if(!$counter.WaitForExit(100)){throw 'Counter unavailable'}
    $report=$counter.StandardOutput.ReadToEnd()
    if($report -match '^frames=\d+ first_ms=\d+ elapsed_ms=\d+$'){$report}
    if($counter.ExitCode -ne 0 -or $report -notmatch '^frames=100 '){throw "No complete stream, exit $($counter.ExitCode)"}
} finally {
    if(!$counter.HasExited){$counter.Kill()}
    $counter.Dispose()
}
