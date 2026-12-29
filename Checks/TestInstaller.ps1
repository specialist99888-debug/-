# Windows Installer administrative extraction, no system installation or shortcuts.
[CmdletBinding()]
param([string]$Folder,[switch]$Review)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
if(!$Folder){$Folder=Get-Content "$root/Logs/InstallerLast.txt" -First 1}
$i=(Resolve-Path -LiteralPath $Folder).Path
if(!(Split-Path $i -Parent).Equals((Resolve-Path "$root/Logs").Path) -or ((Split-Path $i -Leaf) -notmatch '^Installer-\d{8}-\d{9}$')){throw 'Wrong test path'}
$data=Get-Content -Raw -LiteralPath "$i/Manifest.json"|ConvertFrom-Json
if($data.hash -ne (Get-FileHash -LiteralPath "$i/Forest.msi").Hash){throw 'Package checksum'}
$wi=New-Object -ComObject WindowsInstaller.Installer
$db=$wi.OpenDatabase("$i\Forest.msi",0)
function Get-Fields([string]$sql){
    $q=$db.OpenView($sql.Replace('§',[string][char]96))
    [void]$q.Execute()
    while($row=$q.Fetch()){$row.StringData(1)}
    [void]$q.Close()
}
if(@(Get-Fields 'SELECT §File§ FROM §File§').Count -ne $data.files){throw 'MSI file table'}
if(@(Get-Fields 'SELECT §Property§ FROM §Property§ WHERE §Property§=''ALLUSERS''').Count){throw 'Machine-wide package'}
if((Get-Fields 'SELECT §Value§ FROM §Property§ WHERE §Property§=''ProductCode''') -ne $data.code){throw 'Code'}
if((Get-Fields 'SELECT §Value§ FROM §Property§ WHERE §Property§=''ProductVersion''') -ne $data.version){throw 'Version'}
if((Get-Fields 'SELECT §Condition§ FROM §Component§ WHERE §Component§=''DeskLink''') -ne 'PPDESKTOP=1'){throw 'Desktop condition'}
if((Get-Fields 'SELECT §Icon_§ FROM §Shortcut§') -join ',' -ne 'Watch.ico,Watch.ico'){throw 'Icon'}
if((Get-Fields 'SELECT §Target§ FROM §Shortcut§') -join ',' -ne '[INSTALLFOLDER]PINE & PANIC.exe,[INSTALLFOLDER]PINE & PANIC.exe'){throw 'Shortcut target'}
if(@(Get-Fields 'SELECT §ActionProperty§ FROM §Upgrade§').Count -ne 2){throw 'Upgrade or downgrade'}
if(@(Get-Fields 'SELECT §Root§ FROM §Registry§'|Where-Object {$_ -ne 1}).Count){throw 'Registry root'}
if((Get-Fields 'SELECT §Name§ FROM §_Tables§') -contains 'CustomAction'){throw 'Review unexpected custom actions'}
[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($db)
$db=$null; [GC]::Collect();[GC]::WaitForPendingFinalizers()
$audit=Join-Path $i ('Audit'+(Get-Date -Format 'HHmmssfff'))
$log=$audit+'.log'
$arguments='/a "'+$i+'\Forest.msi" /qn TARGETDIR="'+$audit+'" /L*v "'+$log+'"'
$start=Start-Process -FilePath "$env:SystemRoot/System32/msiexec.exe" -WindowStyle Hidden -ArgumentList $arguments -PassThru -Wait
if($start.ExitCode){Get-Content -LiteralPath $log | Where-Object {$_ -match 'error |ошибка |return value 3|Action ended|Завершение действия|MainEngineThread'}|Select-Object -Last 13;throw "Extraction $($start.ExitCode)"}
$dest="$audit\Programs\PineAndPanic"
$files=@(Get-ChildItem -LiteralPath $dest -File -Recurse)
if($files.Count -ne $data.files){throw "Extracted $($files.Count) of $($data.files)"}
$preview=(New-Item -ItemType Directory -Path "$i/Preview$(Get-Date -Format HHmmssfff)").FullName
$arg='"'+$preview+'" "'+$dest+'"'
if(!$Review){$arg+=' "'+$root+'\Builds\PINE-and-PANIC-Setup-'+$data.version+'.exe"'}
$p=Start-Process -FilePath "$i\Survey.exe" -WindowStyle Hidden -ArgumentList $arg -PassThru -Wait
if($p.ExitCode){if(Test-Path "$preview\Review.txt"){Get-Content -LiteralPath "$preview\Review.txt"};throw "Review $($p.ExitCode)"}
if((Get-FileHash -LiteralPath "$preview\Checked.msi").Hash -ne $data.hash){throw 'Embedded package'}
$preview|Set-Content -LiteralPath "$i/Preview.txt" -Encoding utf8
$dest|Set-Content -LiteralPath "$i/Extracted.txt" -Encoding utf8
"MSI, icons, folder selection, cancellation, payload extraction and verification PASS ($($files.Count) files)"
"Preview $preview"
