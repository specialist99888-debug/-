[CmdletBinding()]
param([switch]$Publish,[string]$RuntimeVersion="10.0.12")
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$folder=Join-Path $root 'Builds/Relay-0.4'
$paths=@('README.md')
foreach($rid in 'win-x64','linux-x64'){
    $dest=Join-Path $folder $rid
    if($Publish){
        dotnet publish "$root/BuildTools/Gateway/ResinRelay.csproj" -c Release -r $rid --self-contained true "-p:RuntimeFrameworkVersion=$RuntimeVersion" -p:PublishSingleFile=true -p:PublishTrimmed=true -p:DebugType=None -p:IncludeNativeLibrariesForSelfExtract=true --artifacts-path "$root/Library/RelayPublish" -o $dest --nologo
        if($LASTEXITCODE -ne 0){throw "publish $rid"}
    }
    $binary=if($rid -eq 'win-x64'){'ResinRelay.exe'}else{'ResinRelay'}
    $paths+="$rid/$binary"
    if(!(Test-Path -LiteralPath "$dest/$binary")){throw "Publish with -Publish first"}
    $packages=if($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{"$env:USERPROFILE/.nuget/packages"}
    foreach($notice in 'LICENSE.TXT','THIRD-PARTY-NOTICES.TXT'){
        Copy-Item -LiteralPath "$packages/microsoft.netcore.app.runtime.$rid/$RuntimeVersion/$notice" -Destination "$dest/Dotnet-$notice"
        $paths+="$rid/Dotnet-$notice"
    }
}
Copy-Item -LiteralPath "$root/BuildTools/Gateway/README.md" -Destination "$folder/README.md"
$archive=Join-Path $root 'Builds/PINE-and-PANIC-Relay-0.4.zip'
$stream=[IO.File]::Open($archive,[IO.FileMode]::Create)
try {
    $z=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$false,[Text.Encoding]::UTF8)
    try{
        foreach ($name in $paths){
            $entry=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,"$folder/$name",$name,[IO.Compression.CompressionLevel]::Optimal)
            if($name -eq "linux-x64/ResinRelay"){$entry.ExternalAttributes=(0x81ed -shl 16)}
        }
    }finally{$z.Dispose()}
}finally{$stream.Dispose()}
$z=[IO.Compression.ZipFile]::OpenRead($archive)
try {
    if($z.Entries.Count -ne $paths.Count){throw 'Missing entries'}
    foreach ($entry in $z.Entries){
        $a=$entry.Open()
        try{$h=[Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($a))}finally{$a.Dispose()}
        if($h -ne (Get-FileHash -LiteralPath "$folder/$($entry.FullName)").Hash){throw "Mismatch $($entry.FullName)"}
    }
    "Relay ZIP verified: $($z.Entries.Count) files, $((Get-Item -LiteralPath $archive).Length) bytes"
}finally{$z.Dispose()}
