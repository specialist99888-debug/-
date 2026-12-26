[CmdletBinding()]
param([switch]$PublicTest)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$go=Get-Command go -ErrorAction SilentlyContinue
if(!$go){throw 'Use Go for Windows AMD64 from go.dev. Run from PowerShell 7.'}
Push-Location "$root/BuildTools/Online"
try{
    if((go env GOOS) -ne 'windows' -or (go env GOARCH) -ne 'amd64'){throw 'Expected Windows AMD64 toolchain'}
    go mod verify
    if($LASTEXITCODE){throw 'Dependency verification failed'}
    go vet ./...
    if($LASTEXITCODE){throw 'Go vet failed'}
    $old=$env:RESIN_PEER_TEST
    try {
        $env:RESIN_PEER_TEST=if($PublicTest){'1'}else{'0'}
        go test -count=1 -timeout=90s -v ./...
        if($LASTEXITCODE){throw 'Peer connection tests failed'}
    }finally{$env:RESIN_PEER_TEST=$old}
    $exe="$root/Assets/StreamingAssets/ResinOnline.exe"
    go build -mod=readonly -buildvcs=false -trimpath -ldflags '-s -w' -o $exe .
    if($LASTEXITCODE){throw 'Online build failed'}
    $modules=go list -deps -f '{{if .Module}}{{if not .Module.Main}}{{.Module.Path}}|{{.Module.Version}}|{{.Module.Dir}}{{end}}{{end}}' . | Where-Object {$_}|Sort-Object -Unique
    if($LASTEXITCODE -or !$modules){throw 'Module list failed'}
    $credits=[Text.StringBuilder]::new()
    $null=$credits.AppendLine('ResinOnline / Third-party notices')
    $null=$credits.AppendLine((go version)).AppendLine([IO.File]::ReadAllText("$(go env GOROOT)/LICENSE"))
    foreach($row in $modules){
        $name,$version,$dir=$row.Split('|')
        $licenses=@(Get-ChildItem -LiteralPath $dir -File|Where-Object Name -Match '^(license|copying|notice)(\..*)?$')
        if(!$licenses.Count){throw "Check license for $name"}
        $null=$credits.AppendLine().AppendLine("$name $version")
        foreach($license in $licenses){$null=$credits.AppendLine([IO.File]::ReadAllText($license.FullName).TrimEnd())}
    }
    [IO.File]::WriteAllText("$root/Docs/Licenses/ResinOnline.txt",([regex]::Replace($credits.ToString().Replace([string][char]13,[string]::Empty),'(?m)[ \t]++[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
    Get-Item -LiteralPath $exe | Select-Object Name,Length
} finally {Pop-Location},'')).TrimEnd()+[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
    Get-Item -LiteralPath $exe | Select-Object Name,Length
} finally {Pop-Location}
