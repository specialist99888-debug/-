[CmdletBinding()]
param([Parameter(Mandatory)][string]$Directory,[string]$Output='Builds/PINE-and-PANIC-0.5.0-Gameplay.mp4')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$dir=(Resolve-Path -LiteralPath $Directory).Path
if((Split-Path -Parent $dir) -ne (Resolve-Path "$root/Logs").Path -or (Split-Path -Leaf $dir) -notmatch '^Reel-[0-9]+$'){throw 'Use the output directory from Checks/Reel.ps1'}
$report=Get-Content -LiteralPath "$dir/player.log" -Encoding utf8
$mode=$report|Where-Object {$_ -match '^FILM \d+ '}|Select-Object -First 1
if($mode -notmatch '^FILM (\d+) (\d+) (\d+) audio=(True|False) rate=(\d+) mode=(\w+)'){throw "Missing render details. $mode"}
$w=[int]$Matches[1];$h=[int]$Matches[2];$fps=[int]$Matches[3];$hasSound=$Matches[4] -eq "True";$rate=[int]$Matches[5]
if($hasSound -and $Matches[6] -ne "Stereo"){throw "Expected stereo audio"}
$done=$report|Where-Object {$_ -match '^FILM DONE '}|Select-Object -First 1
if($done -notmatch '^FILM DONE (\d+) frames, (\d+) audio bytes'){throw 'Incomplete reel'}
$frames=[int]$Matches[1];$bytes=[long]$Matches[2]
if((Get-Item "$dir/frames.rgb").Length -ne $frames*3L*$w*$h -or (Get-Item "$dir/audio.f32").Length -ne $bytes){throw 'File sizes do not match'}
$seconds=$frames/$fps
if($hasSound -and [Math]::Abs($bytes/(8*$rate)-$seconds) -gt .045){throw 'Audio drift'}
if(@($report -match '^DOWN True').Count -ne @($report -match '^TAKE target[0-5] ').Count){throw 'Missing creature animation'}
if(@($report -match '^END resource[0-4] cargo=1 task=-1 ').Count -ne @($report -match '^TAKE resource[0-4] ').Count){throw 'Unfinished resource job'}
if($report -match '^DOWN False|^Exception|^Error|[a-z]Exception:'){throw 'Playback failure'}
foreach($line in $report){
    if($line -match '^JOB (-?\d+) expected (-?\d+)' -and $Matches[1] -ne $Matches[2]){throw $line}
}
if($report -match '^TAKE armour ' -and @($report -match '^PLATE Armour hp=4800$').Count -ne 3){throw 'Expected three shots to hit intact armour'}
$names=@{
    walk='Красный ящик    /    0.5.0';resource0='Рубка леса';resource1='Живая смола';resource3='Чёрная смола'
    resource2='Разбор механизма';resource4='Биопроба';machine1='Подъём аккумулятора';machine7='Установка аккумулятора'
    machine5='Затвор дамбы';saw='Старая лесопилка';machine8='Готовые доски';dress='Перевязка';pump='Помповый дробовик'
    rifle='Магазинная винтовка';target0='Дозорный';target1='Щелкун';target2='Топляк';target3='Моль'
    target4='Подражатель';armour='Хозяин    /    3 попадания в броню';target5='Хозяин    /    Осталось 9 из 4800 ОЗ'
}
$takes=@(foreach($row in $report){if($row -match '^TAKE ([^ ]+) start=(\d+) '){[pscustomobject]@{Id=$Matches[1];Start=[int]$Matches[2]}}})
if(!$takes.Count -or $takes[0].Start -ne 0){throw 'Bad take list'}
function Get-CueTime([int]$n){[TimeSpan]::FromSeconds($n/$fps).ToString('h\:mm\:ss\.ff',[Globalization.CultureInfo]::InvariantCulture)}
$ass=@(
'[Script Info]'
'ScriptType: v4.00+'
'PlayResX: 1280'
'PlayResY: 720'
'ScaledBorderAndShadow: yes'
'[V4+ Styles]'
'Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding'
'Style: Clip,Segoe UI,25,&H00EBF6FF,&H00FFFFFF,&H2719100E,&H2719100E,-1,0,0,0,100,100,0,0,3,9,0,7,40,36,36,1'
'[Events]'
'Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text'
)
for($i=0;$i -lt $takes.Count;$i++){
    $id=$takes[$i].Id
    $first=Get-CueTime $takes[$i].Start
    $last=if($i+1 -lt $takes.Count){Get-CueTime $takes[$i+1].Start}else{Get-CueTime $frames}
    $label=$names[$id]
    if(!$label){throw "Missing title $id"}
    $section=switch -Regex ($id){
        '^target' {'ПОСЛЕДНИЙ УДАР';break}
        '^resource' {'ДОБЫЧА';break}
        '^(saw|machine)' {'ОБЪЕКТЫ';break}
        '^(pump|rifle|dress)' {'СНАРЯЖЕНИЕ';break}
        '^armour' {'НОЧЬ';break}
        default {'УЧАСТОК 17'}
    }
    $ass+="Dialogue: 0,$first,$last,Clip,,0,0,0,,{\fad(70,80)\c&H27AEFF&}$section{\c&HEBF6FF&}    $label"
}
$ass|Set-Content -LiteralPath "$dir/Labels.ass" -Encoding utf8BOM
$relative='Logs/'+(Split-Path -Leaf $dir)+'/Labels.ass'
$end=($seconds-.38).ToString('0.000',[Globalization.CultureInfo]::InvariantCulture)
Push-Location $root
try {
    $audioInput=@();$audioOutput=@('-an')
    if($hasSound){
        $audioInput=@('-f','f32le','-ar',$rate,'-ac',2,'-i',"$dir/audio.f32")
        $audioOutput=@('-af',"afade=t=in:st=0:d=0.1,afade=t=out:st=$($end):d=0.38,alimiter=limit=0.96:level=false:latency=true",'-c:a','aac','-b:a','192k')
    }
    ffmpeg -hide_banner -loglevel error -nostdin -y -f rawvideo -pixel_format rgb24 -video_size "$($w)x$h" -framerate $fps -i "$dir/frames.rgb" @audioInput -vf "vflip,ass=$relative,fade=t=out:st=$($end):d=0.38,format=yuv420p" -c:v libx264 -threads 3 -crf 17 -preset fast @audioOutput -movflags +faststart -shortest $Output
    if($LASTEXITCODE -ne 0){throw 'Encoding failed'}
    $file=ffprobe -v error -show_streams -show_format -of json -i $Output|ConvertFrom-Json
    if($file.streams[0].nb_frames -ne $frames -or ($hasSound -and $file.streams[1].codec_name -ne 'aac') -or (!$hasSound -and $file.streams.Count -ne 1) -or [math]::Abs([double]$file.format.duration-$seconds) -gt .06){throw 'Invalid output'}
    $file.streams|Select-Object codec_name,width,height,channels,sample_rate,nb_frames,duration|Format-Table
    "PASS $Output. $frames frames, $($takes.Count) takes, $($file.format.size) bytes"
}finally{Pop-Location}
