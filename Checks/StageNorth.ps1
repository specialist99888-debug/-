[CmdletBinding()]
param([string]$Label='Build dedicated Linux worlds and session directory')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$stage=Join-Path $root "Logs/NorthStage"
$null=New-Item -ItemType Directory -Force -Path $stage
$world=Join-Path $root 'Builds/WorldLinux'
if(!(Test-Path -LiteralPath "$world/PineWorld.x86_64") -or !(Test-Path -LiteralPath "$world/UnityPlayer.so") -or !((Get-Content "$root/Logs/WorldBuild.txt" -Raw) -match 'Succeeded 0 errors')){throw 'Build WorldBuild.Linux first'}
Push-Location "$root/BuildTools/North"
try{
  go mod verify
  if ($LASTEXITCODE){throw 'Modules'}
  go vet ./...
  if ($LASTEXITCODE){throw 'Vet'}
  go test -count=1 .
  if ($LASTEXITCODE){throw 'Test'}
  $env:GOOS="linux";$env:GOARCH="amd64";$env:CGO_ENABLED="0"
  go build -mod=readonly -buildvcs=false -trimpath -ldflags '-s -w' -o "$stage/North" .
  if ($LASTEXITCODE){throw 'Cross build'}
  $module=go list -m -f '{{.Dir}}' github.com/coder/websocket
  if ($LASTEXITCODE){throw 'Missing module'}
  $licenses="North server"+[char]10+(go version)+[char]10+[IO.File]::ReadAllText("$(go env GOROOT)/LICENSE")+[char]10+"github.com/coder/websocket"+[char]10+[IO.File]::ReadAllText("$module/LICENSE.txt")
  [IO.File]::WriteAllText("$stage/THIRD_PARTY.txt",$licenses)
  tar.exe -czf "$stage/world.tar.gz" --exclude 'PineWorld_Data/StreamingAssets' -C "$world" PineWorld.x86_64 UnityPlayer.so PineWorld_Data
  if($LASTEXITCODE){throw 'Archive'}
  if((tar.exe -tzf "$stage/world.tar.gz") -match '(StreamingAssets|DoNotShip|\.pdb$|\.mp4$|\.exe$|\.pem$|\.env$)'){throw 'Review worker archive'}
  $paths=@('North','THIRD_PARTY.txt','world.tar.gz')
  foreach($file in Get-ChildItem -File|Where-Object {$_.Extension -in '.go','.sum','.mod' -or $_.Name -eq 'Dockerfile'}){
    Copy-Item -LiteralPath $file.FullName -Destination "$stage/$($file.Name)" -Force
    $paths+=$file.Name
  }
  # The deployment branch contains a compact standalone service, not player media or Unity caches.
  $env:GIT_INDEX_FILE="$stage/idx"
  git read-tree --empty
  if($LASTEXITCODE){throw 'Service index'}
  foreach($name in $paths){
    $hash=git -c core.safecrlf=false hash-object -w -- "$stage/$name"
    if($LASTEXITCODE -or !$hash){throw 'Stage'}
    git -C "$root" update-index --add --cacheinfo "100644,$hash,$name"
    if($LASTEXITCODE){throw 'Service item'}
  }
  $tree=git write-tree
  if($LASTEXITCODE){throw 'Tree'}
  $before=git rev-parse --verify -q refs/heads/north
  if(!$before){$commit=git -c user.name=Codex -c user.email=codex@localhost commit-tree $tree -m $Label}
  else{$commit=git -c user.name=Codex -c user.email=codex@localhost commit-tree $tree -p $before -m $Label}
  if(!$commit -or $LASTEXITCODE){throw 'Commit'}
  git update-ref refs/heads/north $commit $before
  if($LASTEXITCODE){throw 'Reference'}
  git ls-tree -l $commit
  Write-Output "Staged $commit. Push north explicitly after review."
} finally {
  $env:GIT_INDEX_FILE=$null
  $env:GOOS=$null;$env:GOARCH=$null;$env:CGO_ENABLED=$null
  Pop-Location
}
