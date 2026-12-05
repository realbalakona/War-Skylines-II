# Fix62: stage Staging\Fix62_SmokeShellsAbrams_TEST from Fix61_UI_TEST with the Fix62 DLL (smoke, faster shells) and the new Abrams model.
$ErrorActionPreference='Stop'
$Root="$env:USERPROFILE\Downloads\War_Skylines_II_GROUND_UPDATE_1_5"
$B=$PSScriptRoot
$Old=Join-Path $Root 'Staging\Fix61_UI_TEST'
$New=Join-Path $Root 'Staging\Fix62_SmokeShellsAbrams_TEST'
function Sha([string]$p){(Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash}
if(Test-Path -LiteralPath $New){throw 'Staging\Fix62_SmokeShellsAbrams_TEST already exists'}
Copy-Item -LiteralPath $Old -Destination $New -Recurse
$content=Join-Path $New 'Build\Content'
Copy-Item -LiteralPath (Join-Path $B 'Candidate\WarSkylinesII.dll') -Destination (Join-Path $content 'WarSkylinesII.dll') -Force
Copy-Item -LiteralPath (Join-Path $B 'Candidate\WarSkylinesII.mjs') -Destination (Join-Path $content 'WarSkylinesII.mjs') -Force
$abrams=Join-Path $content 'GroundModels\M1A2Abrams'
Get-ChildItem -LiteralPath $abrams -File | Remove-Item -Force
Copy-Item -Path (Join-Path $B 'Models\M1A2Abrams\*') -Destination $abrams -Force
$rows=foreach($i in Get-ChildItem -LiteralPath $content -Recurse -File){[pscustomobject]@{File=$i.FullName.Substring($content.Length+1);SHA256=(Sha $i.FullName);Bytes=$i.Length}}
$rows|Sort-Object File|Export-Csv -LiteralPath (Join-Path $New 'Build\RUNTIME-SHA256.csv') -NoTypeInformation -Encoding UTF8
Copy-Item -LiteralPath (Join-Path $B 'FIX62_REPORT.md') -Destination (Join-Path $New 'FIX62_REPORT.md')
Copy-Item -LiteralPath (Join-Path $B 'FIX62_REPORT.md') -Destination (Join-Path $New 'RELEASE_NOTES.md') -Force
$info=Get-Content -LiteralPath (Join-Path $Old 'RELEASE_INFO.json') -Raw|ConvertFrom-Json
$info.name='War Skylines II Ground Update 1.5 Fix62: soft smoke (no black squares), faster tank and APC shells, new M1A2 Abrams model, on Fix61 (LOCAL TEST, not a release candidate)'
$info.revision='Fix62_SmokeShellsAbrams_TEST'; $info.version='Fix62'; $info.preparedDate=(Get-Date -Format 'yyyy-MM-dd')
$info.candidateSHA256=Sha (Join-Path $content 'WarSkylinesII.dll'); $info.uiSHA256=Sha (Join-Path $content 'WarSkylinesII.mjs')
$info.installerSHA256=Sha (Join-Path $New 'INSTALL-LOCAL.ps1'); $info.runtimeFiles=@($rows).Count; $info.installed=$false
$info.knownFailure=$info.knownFailure+'; Fix62: Fix59_TacticsTests 32/34, "Enemy tanks stop briefly to fire" and "Enemy carriers do not lead the tanks into contact" (3x faster tank shells kill the lone test target at long range, so the tanks never need to halt); old PC TacticsTests now 25/26'
$info.rollbackTarget='Fix61 (DLL 6C81052A..., mjs B63610E8...): the installer moves the installed mod folder to WSII_Backups and keeps only that newest backup'
$info|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $New 'RELEASE_INFO.json') -Encoding UTF8
'STAGED '+$New
'DLL '+$info.candidateSHA256
'MJS '+$info.uiSHA256
'FILES '+$info.runtimeFiles
