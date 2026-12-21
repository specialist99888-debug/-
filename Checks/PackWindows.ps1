# Run from PowerShell 7 after a Windows build.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$folder=Join-Path $root 'Builds/Windows-0.3'
$guide=([System.IO.File]::ReadAllText("$root/README.md") -split '## Для разработки')[0]
$guide=$guide.Replace('Builds/Windows-0.3/BlackResin.exe','BlackResin.exe').Replace('**','').Replace('## ','').Replace('# ','').Replace([string][char]96,'')
$guide | Set-Content -LiteralPath "$folder/Как играть.txt" -Encoding utf8BOM
Copy-Item -LiteralPath "$root/Docs/AudioCredits.md" -Destination "$folder/AudioCredits.md"
$items=@("AudioCredits.md","BlackResin.exe","UnityPlayer.dll","UnityCrashHandler64.exe","BlackResin_Data","D3D12","MonoBleedingEdge","Как играть.txt")
$archive=Join-Path $root 'Builds/BlackResin-Windows-0.3.zip'
$files=@(foreach($name in $items){
    $path=Join-Path $folder $name
    if(!(Test-Path -LiteralPath $path)){throw "missing $name"}
    if(Test-Path -LiteralPath $path -PathType Leaf){Get-Item -LiteralPath $path}
    else {Get-ChildItem -LiteralPath $path -File -Recurse}
})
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
