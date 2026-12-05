param([switch]$ValidateOnly,[switch]$Rollback,[string]$RestoreBackup,[switch]$ListBackups)
$ErrorActionPreference='Stop'
function Release-Hash([string]$Path){
 $stream=[IO.File]::OpenRead($Path);$sha=[Security.Cryptography.SHA256]::Create()
 try{return ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-','')}finally{$stream.Dispose();$sha.Dispose()}
}
function Child-Path([string]$Root,[string]$Relative){
 if([string]::IsNullOrWhiteSpace($Relative)-or[IO.Path]::IsPathRooted($Relative)-or$Relative.Contains(':')-or($Relative -split '[\\/]') -contains '..'){throw 'Unsafe relative path.'}
 $rootFull=[IO.Path]::GetFullPath($Root).TrimEnd('\','/');$path=[IO.Path]::GetFullPath((Join-Path $rootFull $Relative))
 if(!$path.StartsWith($rootFull+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Path escapes intended directory.'};return $path
}
function Assert-Plain-Ancestors([string]$Path){
 $node=[IO.Path]::GetFullPath($Path)
 while($node){if(Test-Path -LiteralPath $node){if((Get-Item -LiteralPath $node -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw ('Linked directory ancestor is unsupported for an atomic install: '+$node)}};$next=[IO.Path]::GetDirectoryName($node);if($next-eq$node){break};$node=$next}
}
function Assert-Closed{if(Get-Process -Name Cities2,Unity -ErrorAction SilentlyContinue){throw 'Close Cities: Skylines II and the Unity editor first.'}}
function Tree-Manifest([string]$Root){
 $rows=@();if(!(Test-Path -LiteralPath $Root -PathType Container)){return ,$rows}
 $rootFull=[IO.Path]::GetFullPath($Root).TrimEnd('\','/')
 if((Get-Item -LiteralPath $rootFull -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked runtime directories are not supported by this installer.'}
 foreach($item in Get-ChildItem -LiteralPath $rootFull -Force -Recurse){if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked runtime entries are not supported.'};if(!$item.PSIsContainer){$rows+= [pscustomobject]@{File=$item.FullName.Substring($rootFull.Length+1);SHA256=(Release-Hash $item.FullName)}}};return ,$rows
}
function Verify-Tree([string]$Root,$Manifest){
 $seen=New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
 foreach($entry in $Manifest){$path=Child-Path $Root $entry.File;if(!$seen.Add($path)){throw 'Duplicate manifest destination.'};if($entry.SHA256 -notmatch '^[0-9a-fA-F]{64}$'){throw 'Invalid manifest checksum.'};if(!(Test-Path -LiteralPath $path -PathType Leaf)-or(Release-Hash $path)-ne$entry.SHA256){throw ('Checksum failed: '+$entry.File)}}
 $items=@(Get-ChildItem -LiteralPath $Root -Force -Recurse)
 foreach($item in $items){if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked payload entry.'}}
 $actual=@($items|Where-Object {!$_.PSIsContainer});if($actual.Count-ne$Manifest.Count){throw 'Runtime file count differs from manifest.'}
}
function Verify-Caches([string]$Root,$Manifest){
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 foreach($entry in $Manifest|Where-Object {$_.File.EndsWith('.cok',[StringComparison]::OrdinalIgnoreCase)}){
  $model=Child-Path $Root $entry.File;if(!(Test-Path -LiteralPath ($model+'.cid') -PathType Leaf)){throw ('Missing CID: '+$entry.File)}
  $zip=[IO.Compression.ZipFile]::OpenRead($model)
  try{$has=$false;$needs=$false;foreach($part in $zip.Entries){
   if($part.FullName.EndsWith('.MidMips',[StringComparison]::OrdinalIgnoreCase)){$has=$true;$reader=New-Object IO.BinaryReader($part.Open());try{$header=@();for($i=0;$i-lt6;$i++){$header+=$reader.ReadInt32()};if($header[4]-le0-or$header[5]-le0){throw 'Empty mid-mip cache.'}}finally{$reader.Dispose()}}
   elseif($part.FullName.EndsWith('.VTTexture',[StringComparison]::OrdinalIgnoreCase)){$reader=New-Object IO.BinaryReader($part.Open());try{$header=$reader.ReadBytes(29);if($header.Length-ne29){throw 'Truncated VT header.'};if([BitConverter]::ToUInt16($header,27)-gt0){$needs=$true}}finally{$reader.Dispose()}}
  };if($needs-and!$has){throw ('Missing required mid-mip cache: '+$entry.File)}}finally{$zip.Dispose()}
 }
}
$city=[IO.Path]::GetFullPath((Join-Path $env:USERPROFILE 'AppData/LocalLow/Colossal Order/Cities Skylines II'))
$mods=Child-Path $city 'Mods';$target=Child-Path $mods 'WarSkylinesII';$backups=Child-Path ([IO.Path]::GetFullPath((Join-Path $env:USERPROFILE 'Downloads'))) 'War_Skylines_II_GROUND_UPDATE_1_5/WSII_Backups'
Assert-Plain-Ancestors $mods;Assert-Plain-Ancestors $backups
if($ListBackups){if(Test-Path -LiteralPath $backups){Get-ChildItem -LiteralPath $backups -Directory|Where-Object {(Test-Path -LiteralPath (Join-Path $_.FullName 'BACKUP-SHA256.csv'))-and(Test-Path -LiteralPath (Join-Path $_.FullName 'Content'))}|Select-Object Name,FullName};return}
if($Rollback-and$RestoreBackup){throw 'Choose rollback latest or a named backup, not both.'}
if($Rollback){
 $available=@();if(Test-Path -LiteralPath $backups){$available=@(Get-ChildItem -LiteralPath $backups -Directory|Where-Object {(Test-Path -LiteralPath (Join-Path $_.FullName 'BACKUP-SHA256.csv'))-and(Test-Path -LiteralPath (Join-Path $_.FullName 'Content'))}|Sort-Object Name -Descending)}
 if(!$available.Count){throw 'No complete local backup is available.'};$RestoreBackup=$available[0].Name
}
if($RestoreBackup){
 if([IO.Path]::GetFileName($RestoreBackup)-ne$RestoreBackup){throw 'Pass a backup name from -ListBackups.'}
 $restore=Child-Path $backups $RestoreBackup;$source=Child-Path $restore 'Content';$manifest=@(Import-Csv -LiteralPath (Child-Path $restore 'BACKUP-SHA256.csv'))
}else{
 $source=Join-Path $PSScriptRoot 'Build/Content';$manifest=@(Import-Csv -LiteralPath (Join-Path $PSScriptRoot 'Build/RUNTIME-SHA256.csv'))
 $info=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'RELEASE_INFO.json') -Raw|ConvertFrom-Json
 foreach($name in @('WarSkylinesII.dll','WarSkylinesII.mjs','WarSkylinesII_win_x86_64.dll')){if(!(Test-Path -LiteralPath (Join-Path $source $name) -PathType Leaf)){throw ('Missing runtime file: '+$name)}}
 if((Release-Hash (Join-Path $source 'WarSkylinesII.dll'))-ne$info.candidateSHA256-or(Release-Hash (Join-Path $source 'WarSkylinesII.mjs'))-ne$info.uiSHA256){throw 'DLL/UI do not match this release candidate.'}
}
if(!$ValidateOnly){Assert-Closed}
Assert-Plain-Ancestors $source
Verify-Tree $source $manifest;Verify-Caches $source $manifest
if($ValidateOnly){Write-Host ('Validated '+$manifest.Count+' files and COK texture-cache headers. No installation performed.');return}
$stamp=(Get-Date -Format 'yyyyMMdd_HHmmss_fff')+'_'+[Guid]::NewGuid().ToString('N').Substring(0,8)
$staging=Child-Path $city ('WarSkylinesII_Local_Staging_'+$stamp);$backup=Child-Path $backups ('WarSkylinesII_'+$stamp);$backupContent=Child-Path $backup 'Content'
$stagingCreated=$false;$oldMoved=$false;$newMoved=$false;$oldManifest=@();$quarantine=$null
try{
 New-Item -ItemType Directory -Path $staging -Force|Out-Null;$stagingCreated=$true
 foreach($entry in $manifest){$from=Child-Path $source $entry.File;$dest=Child-Path $staging $entry.File;New-Item -ItemType Directory -Path (Split-Path $dest -Parent) -Force|Out-Null;Copy-Item -LiteralPath $from -Destination $dest}
 Verify-Tree $staging $manifest;Assert-Closed;Assert-Plain-Ancestors $mods;Assert-Plain-Ancestors $backups;Assert-Plain-Ancestors $staging
 New-Item -ItemType Directory -Path $mods -Force|Out-Null
 if(Test-Path -LiteralPath $target){
  $oldManifest=Tree-Manifest $target;New-Item -ItemType Directory -Path $backup -Force|Out-Null
  $oldManifest|Export-Csv -LiteralPath (Join-Path $backup 'BACKUP-SHA256.csv') -NoTypeInformation -Encoding UTF8
  [pscustomobject]@{CreatedUtc=[DateTime]::UtcNow.ToString('o');Target=$target;Files=$oldManifest.Count}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $backup 'BACKUP_INFO.json') -Encoding UTF8
  Assert-Closed;Move-Item -LiteralPath $target -Destination $backupContent;$oldMoved=$true
 }
 Assert-Closed;Move-Item -LiteralPath $staging -Destination $target;$newMoved=$true
 # Post-swap failures are part of the transaction, so they restore the previous installation too.
 Verify-Tree $target $manifest
}catch{
 $failure=$_;try{
  if($newMoved-and(Test-Path -LiteralPath $target)){$quarantine=Child-Path $backups ('Failed_'+$stamp);New-Item -ItemType Directory -Path $backups -Force|Out-Null;Move-Item -LiteralPath $target -Destination $quarantine}
  if($oldMoved){if(Test-Path -LiteralPath $target){throw 'Target unexpectedly occupied during rollback.'};Move-Item -LiteralPath $backupContent -Destination $target;Verify-Tree $target $oldManifest}
 }catch{throw ('INSTALL FAILED AND ROLLBACK NEEDS ATTENTION: '+$failure.Exception.Message+'; '+$_.Exception.Message+'; backup: '+$backupContent+'; target: '+$target+'; failed copy: '+$quarantine)}
 throw ('Installation failed; previous state restored. '+$failure.Exception.Message+' Failed new files (if any): '+$quarantine)
}finally{
 if($stagingCreated-and(Test-Path -LiteralPath $staging)){
  $checked=Child-Path $city ('WarSkylinesII_Local_Staging_'+$stamp)
  if($checked-ne$staging){throw 'Unexpected staging cleanup path.'};Assert-Plain-Ancestors $checked;Remove-Item -LiteralPath $checked -Recurse -Force
 }
}
Write-Host ('Installed '+$manifest.Count+' verified files to '+$target)
# Two-build policy: after a verified install keep only the newest complete backup (the build just replaced).
if($oldMoved){
 $keepName=[IO.Path]::GetFileName($backup)
 foreach($old in @(Get-ChildItem -LiteralPath $backups -Directory|Where-Object {$_.Name -match '^WarSkylinesII_\d{8}_\d{6}_' -and $_.Name -ne $keepName})){
  if($old.Attributes -band [IO.FileAttributes]::ReparsePoint){continue}
  $checkedOld=Child-Path $backups $old.Name;Remove-Item -LiteralPath $checkedOld -Recurse -Force;Write-Host ('Removed older backup '+$old.Name+' (only the newest backup is kept)')
 }
}
if($oldMoved){Write-Host ('Previous installation preserved in '+$backupContent)}
if($RestoreBackup){Write-Host 'Backup restored; the replaced installation was also backed up.'}
Write-Host 'Experimental offline candidate. Test using a copied save; disable duplicate WSII subscriptions. Nothing was published.'
