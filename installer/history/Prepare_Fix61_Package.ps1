# Fix61: stage Staging\Fix61_UI_TEST from Fix60_EscWarRoom_TEST with the Fix61 DLL and UI (UI overhaul).
$ErrorActionPreference='Stop'
$Root="$env:USERPROFILE\Downloads\War_Skylines_II_GROUND_UPDATE_1_5"
$B=$PSScriptRoot
$Old=Join-Path $Root 'Staging\Fix60_EscWarRoom_TEST'
$New=Join-Path $Root 'Staging\Fix61_UI_TEST'
function Sha([string]$p){(Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash}
if(Test-Path -LiteralPath $New){throw 'Staging\Fix61_UI_TEST already exists'}
Copy-Item -LiteralPath $Old -Destination $New -Recurse
$content=Join-Path $New 'Build\Content'
Copy-Item -LiteralPath (Join-Path $B 'Candidate\WarSkylinesII.dll') -Destination (Join-Path $content 'WarSkylinesII.dll') -Force
Copy-Item -LiteralPath (Join-Path $B 'Candidate\WarSkylinesII.mjs') -Destination (Join-Path $content 'WarSkylinesII.mjs') -Force
$rows=foreach($i in Get-ChildItem -LiteralPath $content -Recurse -File){[pscustomobject]@{File=$i.FullName.Substring($content.Length+1);SHA256=(Sha $i.FullName);Bytes=$i.Length}}
$rows|Sort-Object File|Export-Csv -LiteralPath (Join-Path $New 'Build\RUNTIME-SHA256.csv') -NoTypeInformation -Encoding UTF8
Copy-Item -LiteralPath (Join-Path $B 'FIX61_REPORT.md') -Destination (Join-Path $New 'FIX61_REPORT.md')
Copy-Item -LiteralPath (Join-Path $B 'FIX61_REPORT.md') -Destination (Join-Path $New 'RELEASE_NOTES.md') -Force
$info=Get-Content -LiteralPath (Join-Path $Old 'RELEASE_INFO.json') -Raw|ConvertFrom-Json
$info.name='War Skylines II Ground Update 1.5 Fix61: UI overhaul (Ground Forces tab, jump buttons, War Room hotkey, ground status, in-world mode bar) on Fix60 (LOCAL TEST, not a release candidate)'
$info.revision='Fix61_UI_TEST'; $info.version='Fix61'; $info.preparedDate=(Get-Date -Format 'yyyy-MM-dd')
$info.candidateSHA256=Sha (Join-Path $content 'WarSkylinesII.dll'); $info.uiSHA256=Sha (Join-Path $content 'WarSkylinesII.mjs')
$info.installerSHA256=Sha (Join-Path $New 'INSTALL-LOCAL.ps1'); $info.runtimeFiles=@($rows).Count; $info.installed=$false
$info.rollbackTarget='Fix59 (DLL 25144AA1..., mjs 15020F67...) if Fix60 was never installed: the installer moves whatever mod folder is installed to WSII_Backups'
$info|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $New 'RELEASE_INFO.json') -Encoding UTF8
'STAGED '+$New
'DLL '+$info.candidateSHA256
'MJS '+$info.uiSHA256
'FILES '+$info.runtimeFiles
