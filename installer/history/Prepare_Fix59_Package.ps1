# Fix59: stage Staging\Fix59_Battle_TEST from the Fix58 package layout, with the Fix59 DLL and the cut ground models.
$ErrorActionPreference='Stop'
$Root="$env:USERPROFILE\Downloads\War_Skylines_II_GROUND_UPDATE_1_5"
$B=$PSScriptRoot
$Old=Join-Path $Root 'Staging\Fix58_Effects_TEST'
$New=Join-Path $Root 'Staging\Fix59_Battle_TEST'
$Models=Join-Path $B '..\Fix59_Models'
$ModelNames='2S19MstaS','2S43Malva','BMP3','BTR82A','M1134ATGM','M1167TOW','M2A3Bradley','PzH2000','StationaryTOW','T90A'
function Sha([string]$p){(Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash}
if(Test-Path -LiteralPath $New){throw 'Staging\Fix59_Battle_TEST already exists'}
Copy-Item -LiteralPath $Old -Destination $New -Recurse
$content=Join-Path $New 'Build\Content'
Copy-Item -LiteralPath (Join-Path $B 'Candidate\WarSkylinesII.dll') -Destination (Join-Path $content 'WarSkylinesII.dll') -Force
# Cut models: meshes.bin and model.json replace the 10k-triangle ones; textures stay. Never the M1A2 Abrams.
$modelRows=@()
foreach($m in $ModelNames){
  foreach($f in 'meshes.bin','model.json'){
    $src=Join-Path $Models "$m\$f"; $dst=Join-Path $content "GroundModels\$m\$f"
    if(!(Test-Path -LiteralPath $src)){throw "Missing $src"}; if(!(Test-Path -LiteralPath $dst)){throw "No matching $dst"}
    $before=Sha $dst
    Copy-Item -LiteralPath $src -Destination $dst -Force
    $modelRows+=[pscustomobject]@{File="GroundModels\$m\$f";SHA256=(Sha $dst);Bytes=(Get-Item -LiteralPath $dst).Length;ReplacedSHA256=$before}
  }
}
if(Test-Path -LiteralPath (Join-Path $content 'GroundModels\M1A2Abrams\meshes.bin')){if((Sha (Join-Path $content 'GroundModels\M1A2Abrams\meshes.bin')) -ne (Sha (Join-Path $Old 'Build\Content\GroundModels\M1A2Abrams\meshes.bin'))){throw 'M1A2Abrams changed'}}
$modelRows|Export-Csv -LiteralPath (Join-Path $New 'MODELS-SHA256.csv') -NoTypeInformation -Encoding UTF8
# Triangle table from the cut logs.
New-Item -ItemType Directory -Force (Join-Path $New 'ModelCut')|Out-Null
Copy-Item -LiteralPath (Join-Path $Models 'CUT_LOG.txt') -Destination (Join-Path $New 'ModelCut\CUT_LOG.txt')
$table=@('Model,LOD0 before,LOD0 after,LOD1 before,LOD1 after,LOD2 before,LOD2 after')
foreach($m in $ModelNames){
  Copy-Item -LiteralPath (Join-Path $Models "$m\CUT_LOG.txt") -Destination (Join-Path $New "ModelCut\$m.CUT_LOG.txt")
  $line=(Select-String -LiteralPath (Join-Path $Models "$m\CUT_LOG.txt") -Pattern 'RESULT' | Select-Object -Last 1).Line
  $n=[regex]::Matches($line,'LOD\d (\d+)->(\d+)')|ForEach-Object{$_.Groups[1].Value+','+$_.Groups[2].Value}
  $table+=($m+','+($n -join ','))
}
$table|Set-Content -LiteralPath (Join-Path $New 'ModelCut\TRIANGLES.csv') -Encoding UTF8
# Runtime manifest for the whole Content tree.
$rows=foreach($i in Get-ChildItem -LiteralPath $content -Recurse -File){[pscustomobject]@{File=$i.FullName.Substring($content.Length+1);SHA256=(Sha $i.FullName);Bytes=$i.Length}}
$rows|Sort-Object File|Export-Csv -LiteralPath (Join-Path $New 'Build\RUNTIME-SHA256.csv') -NoTypeInformation -Encoding UTF8
# Reports.
Copy-Item -LiteralPath (Join-Path $B 'FIX59_REPORT.md') -Destination (Join-Path $New 'FIX59_REPORT.md')
Copy-Item -LiteralPath (Join-Path $B 'FIX59_REPORT.md') -Destination (Join-Path $New 'RELEASE_NOTES.md') -Force
$info=Get-Content -LiteralPath (Join-Path $Old 'RELEASE_INFO.json') -Raw|ConvertFrom-Json
$info.name='War Skylines II Ground Update 1.5 Fix59 battle: howitzers fire back, less smoke, staggered battle line with carriers behind the tanks, softer smoke, cut models (2.4k-2.6k triangles) on Fix58 (LOCAL TEST, not a release candidate)'
$info.revision='Fix59_Battle_TEST'; $info.version='Fix59'; $info.preparedDate=(Get-Date -Format 'yyyy-MM-dd')
$info.candidateSHA256=Sha (Join-Path $content 'WarSkylinesII.dll'); $info.uiSHA256=Sha (Join-Path $content 'WarSkylinesII.mjs')
$info.installerSHA256=Sha (Join-Path $New 'INSTALL-LOCAL.ps1'); $info.runtimeFiles=@($rows).Count; $info.installed=$false
$info.knownFailure=(Get-Content -LiteralPath (Join-Path $B 'Fix59_testlogs\KNOWN.txt') -Raw).Trim()
$info.rollbackTarget='Fix57c (DLL 97FE3A9E..., mjs 15020F67..., and its uncut ground models: the build installed when this package was staged; the installer moves the whole previous mod folder, models included, to WSII_Backups)'
$info|Add-Member -NotePropertyName modelFiles -NotePropertyValue @($modelRows|ForEach-Object{[pscustomobject]@{File=$_.File;SHA256=$_.SHA256}}) -Force
$info|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $New 'RELEASE_INFO.json') -Encoding UTF8
'STAGED '+$New
'DLL '+$info.candidateSHA256
'MJS '+$info.uiSHA256
'FILES '+$info.runtimeFiles
