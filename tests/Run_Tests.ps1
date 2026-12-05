# Shared test bench (two-build policy): one copy of the C# suites and the prebuilt regression runners.
# Usage: Run_Tests.ps1 -Dll <path to WarSkylinesII.dll> -Label Fix62   -> logs\<Label>\SUMMARY.txt
param([Parameter(Mandatory)][string]$Dll,[Parameter(Mandatory)][string]$Label)
$ErrorActionPreference='Continue'
$B=$PSScriptRoot; Set-Location $B
$logs=Join-Path $B ('logs\'+$Label); New-Item -ItemType Directory -Force $logs | Out-Null
New-Item -ItemType Directory -Force (Join-Path $B 'Candidate') | Out-Null
Copy-Item -LiteralPath $Dll -Destination (Join-Path $B 'Candidate\WarSkylinesII.dll') -Force
$summary=@('DLL '+(Get-FileHash -LiteralPath $Dll).Hash)
foreach($suite in 'BattlePositionTests','BatteryFireTests','Fix59_TacticsTests','Fix59_DirectDriveTests','HullTests','GroundResearchTests','GroundCommandTests','NavigationOutcomeTests','PlayerArmorTests','PlayerOrderTests','Fix55Tests','TacticsTests','DirectDriveTests'){
  $out=Join-Path $logs ($suite+'.txt')
  dotnet build $suite -c Release --no-incremental -nologo -v q *> (Join-Path $logs ($suite+'.build.txt'))
  dotnet run --project $suite -c Release --no-build *> $out
  $code=$LASTEXITCODE; $text=Get-Content $out -Raw
  $p=([regex]::Matches("$text",'(?m)^PASS ')).Count; $f=([regex]::Matches("$text",'(?m)^FAIL ')).Count
  $summary+=('{0,-24} exit={1} PASS={2} FAIL={3}' -f $suite,$code,$p,$f)
}
# regress\ holds prebuilt regression runners that are not in the public repository; skipped when absent.
foreach($d in @(if(Test-Path (Join-Path $B 'regress')){Get-ChildItem (Join-Path $B 'regress') -Directory})){
  $cfg=@(Get-ChildItem $d.FullName -Filter *.runtimeconfig.json)
  if($cfg.Count -ne 1){$summary+=('REG {0,-22} (no runner)' -f $d.Name);continue}
  $runner=Join-Path $d.FullName ($cfg[0].Name -replace '\.runtimeconfig\.json$','.dll')
  Copy-Item -LiteralPath $Dll -Destination (Join-Path $d.FullName 'WarSkylinesII.dll') -Force
  Push-Location $d.FullName
  dotnet $runner > output.log 2> stderr.txt
  $code=$LASTEXITCODE
  Pop-Location
  $text=Get-Content (Join-Path $d.FullName 'output.log') -Raw
  Copy-Item (Join-Path $d.FullName 'output.log') (Join-Path $logs ('REG_'+$d.Name+'.txt')) -Force
  $p=([regex]::Matches("$text",'(?mi)^\s*\[?PASS')).Count; $f=([regex]::Matches("$text",'(?mi)^\s*\[?FAIL')).Count
  $summary+=('REG {0,-22} exit={1} PASS={2} FAIL={3}' -f $d.Name,$code,$p,$f)
  Remove-Item -LiteralPath (Join-Path $d.FullName 'WarSkylinesII.dll') -Force
}
$summary | Set-Content (Join-Path $logs 'SUMMARY.txt') -Encoding UTF8
# keep the bench lean: drop compiler output and the DLL copy
Get-ChildItem $B -Directory -Recurse | Where-Object { $_.Name -in 'bin','obj' } | Sort-Object { $_.FullName.Length } -Descending | ForEach-Object { if(Test-Path -LiteralPath $_.FullName){Remove-Item -LiteralPath $_.FullName -Recurse -Force} }
Remove-Item -LiteralPath (Join-Path $B 'Candidate\WarSkylinesII.dll') -Force
$summary
