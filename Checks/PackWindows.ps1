# Run from PowerShell 7 after a Windows build.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$folder=Join-Path $root 'Builds/Windows-0.12.0'
$guide=([System.IO.File]::ReadAllText("$root/README.md") -split '## Для разработки')[0]
$guide=$guide -replace '(?s)\*\*\[Скачать игру.*?(?=## Запуск)',''
$guide=$guide -replace '\[([^\]]+)\]\(https[^)]+\)','$1'
$guide=$guide.Replace('Builds/Windows-0.12.0/PINE & PANIC.exe','PINE & PANIC.exe').Replace('**','').Replace('## ','').Replace('# ','').Replace([string][char]96,'')
$guide | Set-Content -LiteralPath "$folder/Как играть.txt" -Encoding utf8BOM
Copy-Item -LiteralPath "$root/Docs/AudioCredits.md" -Destination "$folder/AudioCredits.md"
$licenseDir=Join-Path $folder 'Licenses'
[IO.Directory]::CreateDirectory($licenseDir)|Out-Null
foreach($file in 'Opus.txt','AMD-AntiLag2.txt','NVIDIA-NVAPI.txt'){
    Copy-Item -LiteralPath "$root/Docs/Licenses/$file" -Destination $licenseDir
}
foreach($file in 'opus.dll','PineLatency.dll'){
    $binary=Join-Path $folder "PINE & PANIC_Data/Plugins/x86_64/$file"
    if((Get-FileHash -LiteralPath $binary).Hash -ne (Get-FileHash -LiteralPath "$root/Assets/Plugins/x86_64/$file").Hash){throw "Missing or changed $file"}
}
foreach($helper in 'ResinMic.exe','Briefing.mp4'){
    $binary=Join-Path $folder "PINE & PANIC_Data/StreamingAssets/$helper"
    if((Get-FileHash $binary).Hash -ne (Get-FileHash "$root/Assets/StreamingAssets/$helper").Hash){throw "Missing or changed $helper"}
}
$items=@("AudioCredits.md","Licenses","PINE & PANIC.exe","UnityPlayer.dll","AMDUnityPlugin.dll","NVUnityPlugin.dll","nvngx_dlss.dll","UnityCrashHandler64.exe","PINE & PANIC_Data","D3D12","MonoBleedingEdge","Как играть.txt")
$archive=Join-Path $root 'Builds/PINE-and-PANIC-Windows-0.12.0.zip'
$files=@(foreach($name in $items){
    $path=Join-Path $folder $name
    if(!(Test-Path -LiteralPath $path)){throw "missing $name"}
    if(Test-Path -LiteralPath $path -PathType Leaf){Get-Item -LiteralPath $path}
    else {Get-ChildItem -LiteralPath $path -File -Recurse}
})
if ($files.Name -match '^(ResinOnline\.exe|libsodium\.dll|FishNet.*|.*Probe\.exe)$'){throw "Old network or test artifacts in build"}
$stream=[IO.File]::Open($archive,[IO.FileMode]::Create)
try {
    $z=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$false,[Text.Encoding]::UTF8)
    try{
        foreach ($f in $files){
            $name=[IO.Path]::GetRelativePath($folder,$f.FullName).Replace('\','/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,$f.FullName,$name,[IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally { $z.Dispose() }
} finally { $stream.Dispose() }
$z=[IO.Compression.ZipFile]::OpenRead($archive)
try {
    if($z.Entries.Count -ne $files.Length){throw "Missing entries"}
    foreach ($entry in $z.Entries) {
        $f=Join-Path $folder $entry.FullName
        if(!(Test-Path -LiteralPath $f) -or ((Get-Item -LiteralPath $f).Length -ne $entry.Length)){throw "bad entry $f"}
        $a=$entry.Open()
        try { $h=[Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($a)) } finally {$a.Dispose()}
        if($h -ne (Get-FileHash -LiteralPath $f).Hash){throw "Mismatch $f"}
    }
    "ZIP verified: $($z.Entries.Count) files, $((Get-Item -LiteralPath $archive).Length) bytes"
} finally {$z.Dispose()}
