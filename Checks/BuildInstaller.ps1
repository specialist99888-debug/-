# Windows PowerShell 7 x64, Windows Installer automation, MakeCab, .NET Framework 4.8.
# Work only from the checked release ZIP. No debug directories enter the installer.
[CmdletBinding()]
param([string]$Version="0.10.0",[switch]$Sample,[switch]$PackageOnly)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
$zip=Join-Path $root "Builds/PINE-and-PANIC-Windows-$Version.zip"
$art=Join-Path $root 'BuildTools/Art'
if($Version -notmatch '^\d+\.\d+\.\d+$' -or !(Test-Path -LiteralPath $zip)){throw 'Build and validate the player zip first'}
if(!$Sample -and !(Select-String -Quiet -SimpleMatch "PlayerSettings.bundleVersion=""$Version"";" -LiteralPath "$root/AgentScripts/Prepare.cs")){throw 'Wrong player version'}
$folder=(New-Item -ItemType Directory -Path "$root/Logs/Installer-$(Get-Date -Format yyyyMMdd-HHmmssfff)").FullName
Set-Content -LiteralPath "$root/Logs/InstallerLast.txt" -Value $folder -Encoding utf8
$database=Join-Path $folder 'Forest.msi'
$wi=New-Object -ComObject WindowsInstaller.Installer
$db=$wi.OpenDatabase($database,3)
function Get-PackageId([string]$name){
    $hash=[Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes("pine.district.windows.X64.$name"))
    return [guid]::new([byte[]]$hash[0..15]).ToString("B").ToUpperInvariant()
}
$upgrade=Get-PackageId 'PinePanic'
$product=Get-PackageId "Game.$Version"
if($Sample){$product=Get-PackageId "Review.$Version"; $upgrade=Get-PackageId 'Review'}
$gameName='PINE & PANIC'
# Author the MSI with Windows Installer's own archive format. Nullable
# columns are uppercase. The database and summary stream both use Cyrillic.
[Text.Encoding]::RegisterProvider([Text.CodePagesEncodingProvider]::Instance)
$cyrillic=[Text.Encoding]::GetEncoding(1251,[Text.EncoderFallback]::ExceptionFallback,[Text.DecoderFallback]::ExceptionFallback)
function Import-InstallTable([string]$Name,[string]$Columns,[string]$Types,[string]$Primary,$Rows){
    $count=$Columns.Split(' ').Count
    $table=[Collections.Generic.List[string]]::new()
    $table.Add($Columns.Replace(' ',"`t"))
    $table.Add($Types.Replace(' ',"`t"))
    $table.Add($Name+"`t"+$Primary.Replace(' ',"`t"))
    foreach($row in $Rows){
        $line=$row.Replace('~',"`t")
        if($line.Split("`t").Count -ne $count){throw "Wrong column count in $Name <$row>"}
        $table.Add($line)
    }
    [IO.File]::WriteAllLines("$folder/$Name.idt",$table,$cyrillic)
    try{$db.Import($folder,"$Name.idt")}
    catch{throw "Cannot import $Name. $($_.Exception.Message) $($wi.LastErrorRecord().FormatText())"}
}
function Set-InstallStream([string]$Table,[string]$Key,[string]$Id,[string]$File){
    $q=$db.OpenView(("INSERT INTO §{0}§ (§{1}§, §Data§) VALUES (?, ?)" -f $Table,$Key).Replace('§',[string][char]96))
    $record=$wi.CreateRecord(2)
    $record.StringData(1)=$Id
    $record.SetStream(2,$File)
    $q.Execute($record)
    $q.Close()
}
[IO.File]::WriteAllText("$folder/Code.idt","`r`n`r`n1251`t_ForceCodepage`r`n",[Text.Encoding]::ASCII)
$db.Import($folder,'Code.idt')
$summary=$db.SummaryInformation(14)
$summary.Property(1)=1251
$summary.Property(2)='Installation Database'
$summary.Property(3)=$gameName
$summary.Property(4)='Pine District'
$summary.Property(5)='PINE & PANIC, Game'
$summary.Property(7)='x64;1049'
$summary.Property(9)=[guid]::NewGuid().ToString('B').ToUpperInvariant()
$summary.Property(14)=500
$summary.Property(15)=10
$summary.Property(18)='Pine District'
$summary.Property(19)=2
$summary.Persist()
$summary=$null
$plans=[Collections.Generic.List[string]]::new()
$directories=[Collections.Generic.List[string]]::new()
$components=[Collections.Generic.List[string]]::new()
$features=[Collections.Generic.List[string]]::new()
$fileTable=[Collections.Generic.List[string]]::new()
$checksums=[Collections.Generic.List[string]]::new()
$descriptions=[Collections.Generic.List[string]]::new()
$reg=[Collections.Generic.List[string]]::new()
$directories.AddRange([string[]]@('TARGETDIR~~SourceDir','LocalAppDataFolder~TARGETDIR~.', 'ProgramsRoot~LocalAppDataFolder~Programs', 'INSTALLFOLDER~ProgramsRoot~PINEGAME|PineAndPanic','ProgramMenuFolder~TARGETDIR~.','DesktopFolder~TARGETDIR~.'))
$paths=@{''='INSTALLFOLDER'}
$plans.AddRange([string[]]@('.OPTION EXPLICIT','.Set CabinetNameTemplate=Content.cab','.Set Cabinet=on','.Set CompressionType=MSZIP','.Set Compress=on','.Set MaxDiskSize=0','.Set MaxCabinetSize=0','.Set DiskDirectoryTemplate=.', '.Set FolderSizeThreshold=52428800'))
$size=0L
$maxLength=0
$filesCount=0
$names=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$z=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    foreach($entry in $z.Entries | Sort-Object FullName){
        $file=$entry.FullName
        if($file -match '(^[\\/]|:|\\|[\r\n~|]|(^|/)\.{1,2}(/|$)|/$)' -or !$names.Add($file)){throw "Invalid zip path $file"}
        $maxLength=[Math]::Max($maxLength,$file.Length)
        $parent='INSTALLFOLDER'
        $rel=''
        $namesInPath=$file.Split('/')
        for($d=0;$d -lt $namesInPath.Count-1;$d++){
            $part=$namesInPath[$d]; $rel+="/$part"
            if(!$paths.ContainsKey($rel)){
                $id='D{0:D6}' -f $paths.Count
                $paths[$rel]=$id
                $directories.Add("$id~$parent~$id|$part")
            }
            $parent=$paths[$rel]
        }
        $filesCount++
        $id='F{0:D6}' -f $filesCount
        $c='C{0:D6}' -f $filesCount
        $name=$namesInPath[-1]
        $size+=$entry.Length
        $dest="$folder/$id"
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest)
        $plans.Add("$id $id")
        $versionInfo=$null
        if($file -match '\.(exe|dll)$'){
            try{$versionInfo=$wi.FileVersion($dest,$false)}catch{$versionInfo=$null}
        }
        if(!$versionInfo){
            $hash=$wi.FileHash($dest,0)
            $checksums.Add("$id~0~$($hash.IntegerData(1))~$($hash.IntegerData(2))~$($hash.IntegerData(3))~$($hash.IntegerData(4))")
        }
        $cmpId=Get-PackageId ("$upgrade/"+$file.ToLowerInvariant())
        $fileTable.Add("$id~$c~$id|$name~$($entry.Length)~$versionInfo~~512~$filesCount")
        $components.Add("$c~$cmpId~$parent~256~~$id")
        $features.Add("Forest~$c")
        $descriptions.Add("$($entry.Length)~$((Get-FileHash -LiteralPath $dest).Hash)~$file")
    }
}finally{$z.Dispose()}
if(!$names.Contains('PINE & PANIC.exe') -or !$names.Contains('PINE & PANIC_Data/Managed/Assembly-CSharp.dll') -or $size -lt 50000000){throw 'Incomplete release'}
$plans|Set-Content -LiteralPath "$folder/Forest.ddf" -Encoding ascii
$descriptions|Set-Content -LiteralPath "$folder/game.files" -Encoding utf8
Push-Location $folder
try{
    & "$env:SystemRoot/System32/makecab.exe" /F Forest.ddf /V1 | Set-Content makecab.log
    if($LASTEXITCODE -ne 0 -or !(Test-Path 'Content.cab')){Get-Content makecab.log -Tail 6;throw 'Cabinet creation failed'}
}finally{Pop-Location}
Import-InstallTable Property 'Property Value' 's72 l0' Property @(
    "ProductCode~$product","ProductLanguage~1049","ProductName~$gameName","ProductVersion~$Version","UpgradeCode~$upgrade",
    'Manufacturer~Pine District','ARPPRODUCTICON~Watch.ico','ARPNOMODIFY~1','ARPNOREPAIR~1',
    'SecureCustomProperties~OLDERGAME;NEWERGAME;PPDESKTOP;INSTALLFOLDER','REBOOT~ReallySuppress','INSTALLLEVEL~1','PPDESKTOP~1'
)
Import-InstallTable Directory 'Directory Directory_Parent DefaultDir' 's72 S72 l255' Directory $directories
Import-InstallTable File 'File Component_ FileName FileSize Version Language Attributes Sequence' 's72 s72 l255 i4 S72 S20 I2 i2' File $fileTable
Import-InstallTable MsiFileHash 'File_ Options HashPart1 HashPart2 HashPart3 HashPart4' 's72 i2 i4 i4 i4 i4' File_ $checksums
Import-InstallTable Media 'DiskId LastSequence DiskPrompt Cabinet VolumeLabel Source' 'i2 i2 L64 S255 S32 S72' DiskId @("1~$filesCount~~#Content.cab~~")
Import-InstallTable Icon 'Name Data' 's72 v0' Name @()
Set-InstallStream Icon Name 'Watch.ico' "$art/NightWatch.ico"
Set-InstallStream _Streams Name 'Content.cab' "$folder/Content.cab"
$regkey='Software\Pine District\Installer\PineAndPanic'
if($Sample){$regkey='Software\Pine District\Installer\Review'}
$components.Add("StartLink~$(Get-PackageId "$upgrade.Programs")~ProgramMenuFolder~260~~FolderKey")
$components.Add("DeskLink~$(Get-PackageId "$upgrade.Desktop")~DesktopFolder~324~PPDESKTOP=1~DesktopKey")
$features.Add("Forest~StartLink")
$features.Add("Forest~DeskLink")
$reg.Add("FolderKey~1~$regkey~Home~[INSTALLFOLDER]~StartLink")
$reg.Add("DesktopKey~1~$regkey~Shortcut~#1~DeskLink")
$reg.Add("ReleaseKey~1~$regkey~Release~[ProductVersion]~StartLink")
Import-InstallTable Registry 'Registry Root Key Name Value Component_' 's72 i2 l255 L255 L0 s72' Registry $reg
Import-InstallTable Shortcut 'Shortcut Directory_ Name Component_ Target Arguments Description Hotkey Icon_ IconIndex ShowCmd WkDir' 's72 s72 l128 s72 s72 S255 L255 I2 S72 I2 I2 S72' Shortcut @(
    'PineStart~ProgramMenuFolder~PINEGAME|PINE & PANIC~StartLink~[INSTALLFOLDER]PINE & PANIC.exe~~Начать рейс~~Watch.ico~0~1~INSTALLFOLDER',
    'PineDesktop~DesktopFolder~PINEGAME|PINE & PANIC~DeskLink~[INSTALLFOLDER]PINE & PANIC.exe~~Начать рейс~~Watch.ico~0~1~INSTALLFOLDER'
)
Import-InstallTable Component 'Component ComponentId Directory_ Attributes Condition KeyPath' 's72 S38 s72 i2 S255 S72' Component $components
Import-InstallTable Feature 'Feature Feature_Parent Title Description Display Level Directory_ Attributes' 's38 S38 L64 L255 I2 i2 S72 i2' Feature @('Forest~~PINE & PANIC~~1~1~INSTALLFOLDER~0')
Import-InstallTable FeatureComponents 'Feature_ Component_' 's38 s72' 'Feature_ Component_' $features
Import-InstallTable Upgrade 'UpgradeCode VersionMin VersionMax Language Attributes Remove ActionProperty' 's38 S20 S20 S255 i4 S255 s72' 'UpgradeCode VersionMin VersionMax Language Attributes' @(
    "$upgrade~~$Version~~1~~OLDERGAME","$upgrade~$Version~~~258~~NEWERGAME"
)
Import-InstallTable LaunchCondition 'Condition Description' 's255 l255' Condition @(
    'Installed OR NOT NEWERGAME~Уже установлена более новая версия PINE & PANIC.',
    'VersionNT64~Нужна 64-разрядная версия Windows.'
)
$common=@('CostInitialize~~800','FileCost~~900','CostFinalize~~1000','InstallValidate~~1400','InstallInitialize~~1500','InstallFiles~~4000','InstallFinalize~~6600')
Import-InstallTable InstallExecuteSequence 'Action Condition Sequence' 's72 S255 I2' Action ($common+@(
    'FindRelatedProducts~~25','LaunchConditions~~100','RemoveExistingProducts~OLDERGAME~1510','ProcessComponents~~1600',
    'UnpublishFeatures~~1800','RemoveRegistryValues~~2600','RemoveShortcuts~~3200','RemoveFiles~~3500','RemoveFolders~~3600',
    'CreateShortcuts~~4500','WriteRegistryValues~~5000','RegisterUser~~6000','RegisterProduct~~6100','PublishFeatures~~6300','PublishProduct~~6400'
))
Import-InstallTable AdminExecuteSequence 'Action Condition Sequence' 's72 S255 I2' Action ($common+@('InstallAdminPackage~~3900'))
$db.Commit()
[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($db)
$db=$null; [GC]::Collect();[GC]::WaitForPendingFinalizers()
$info=[ordered]@{sample=[bool]$Sample;package=$database;code=$product;version=$Version;files=$filesCount;bytes=$size;longest=$maxLength;hash=(Get-FileHash -LiteralPath $database).Hash}
$info|ConvertTo-Json|Set-Content -LiteralPath "$folder/Manifest.json" -Encoding utf8
$info|ConvertTo-Json

if(!$PackageOnly){& "$PSScriptRoot/FinishInstaller.ps1" -Folder $folder -Review:$Sample}
