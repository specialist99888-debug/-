[CmdletBinding()]
param([int]$Timeout=160,[switch]$IsolatedMix)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
# On a workstation only decode files to a null sink. No Unity process, audio
# endpoint, microphone, volume controls or media player is involved here.
if(!$IsolatedMix){
    $schedule=Get-Content -Raw -LiteralPath "$root/Assets/Scripts/SeverFM.cs"
    $times=@{softly=74160;canopy=19454}
    foreach($match in [regex]::Matches($schedule,'new\("([a-z]+)","[^"]+",(\d+)\)')){
        $times[$match.Groups[1].Value]=[int]$match.Groups[2].Value
    }
    $files=@(Get-ChildItem -LiteralPath "$root/Assets/Resources/SeverFM" -Filter '*.ogg' -File)
    if($times.Count -ne 12 -or $files.Count -ne $times.Count){throw "Receiver schedule or file count"}
    foreach($file in $files){
        $id=$file.BaseName
        if(!$times.ContainsKey($id)){throw "No programme for $id"}
        $channels=if($id -in 'softly','canopy'){2}else{1}
        $rate=if($channels -eq 2){44100}else{32000}
        $meta=& ffprobe -v error -select_streams a:0 -show_entries stream=codec_name,channels,sample_rate,duration -of json -i $file.FullName |ConvertFrom-Json
        if($LASTEXITCODE -or $meta.streams.Count -ne 1){throw "Unreadable $id"}
        $stream=$meta.streams[0]
        if($stream.codec_name -ne "vorbis" -or $stream.channels -ne $channels -or
           [int]$stream.sample_rate -ne $rate -or [math]::Abs(1000*[double]$stream.duration-$times[$id]) -gt 120){
            throw "Channel, rate or duration mismatch for $id"
        }
        $log=(& ffmpeg -nostdin -hide_banner -nostats -xerror -threads 1 -i $file.FullName -vn -af volumedetect -f null - 2>&1) -join "`n"
        if($LASTEXITCODE -or $log -notmatch 'max_volume: (-?[0-9.]+) dB' -or
           [double]$Matches[1] -lt -38 -or [double]$Matches[1] -ge 0){throw "Invalid peak or bad stream $id"}
        "PASS  $id  $channels ch  $rate Hz  peak $($Matches[1]) dB"
    }
    "PASS  $($files.Count) recordings verified without launching the game"
    return
}
& "$PSScriptRoot/RequireIsolatedAudio.ps1"
$exe=(Resolve-Path "$root/Builds/NetProbe/PinePanicProbe.exe").Path
& "$PSScriptRoot/CheckSilentBuild.ps1" -GamePath $exe | Out-Null
$out=(New-Item -ItemType Directory -Path "$root/Logs/Air-$((Get-Date).ToString('HHmmssfff'))").FullName
Set-Content -LiteralPath "$out/Views.txt" -Value 'audio' -Encoding UTF8
$arguments='-batchmode -job-worker-count 2 -logFile "'+$out+'/player.log" -resinShots "'+$out+'" -aircheck yes'
Write-Output $out
$game=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $arguments -PassThru
try{
    $game.PriorityClass=[Diagnostics.ProcessPriorityClass]::BelowNormal
    if(!$game.WaitForExit($Timeout*1000)){throw "Timeout $out"}
    $report=Get-Content "$out/player.log"
    $report|Where-Object {$_ -match 'AIR |HUNT |Exception|^Error|[Cc]rash!!!|[Ss]hader.*unsupported|FMOD|^Cannot|^Failed'}|Select-Object -First 55
    if($game.ExitCode -ne 0 -or !($report -match 'AIR DONE 1512 frames') -or !($report -match 'HUNT DONE 13 cases') -or ($report -match 'Exception|^Error')){throw "Inspect audio capture $out"}
}finally{
    if(!$game.HasExited -and $game.Path -eq $exe){Stop-Process -InputObject $game -Force}
}
