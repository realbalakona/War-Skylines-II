# Fix62 build: WarSkylinesII/ -> RegistryInjector (shared copy in Fix59_Battle\Tools, pinned v0.1.1.50 baseline) -> Candidate\WarSkylinesII.dll.
# The UI is unchanged from Fix61, so Candidate\WarSkylinesII.mjs is the Fix61 bundle. bin/obj are deleted afterwards (two-build policy).
param([string]$GameManagedPath='E:\SteamLibrary\steamapps\common\Cities Skylines II\Cities2_Data\Managed')
$ErrorActionPreference='Stop'
$B=$PSScriptRoot; $F59=Join-Path $B '..\Fix59_Battle'; $F61=Join-Path $B '..\Fix61_UI'
function Sha([string]$p){(Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash}
function Run-Step([scriptblock]$s){& $s; if($LASTEXITCODE -ne 0){throw ('Build failed: '+$LASTEXITCODE)}}
if(!(Test-Path -LiteralPath (Join-Path $GameManagedPath 'Game.dll'))){throw 'Game Managed folder not found; pass -GameManagedPath'}
if((Sha (Join-Path $F59 'Baseline\WarSkylinesII.dll')) -ne '8978D16E7BD433C76DCBDA5AE44F963BF39A394219D470F4605BFD2F7DAC44AD'){throw 'Wrong baseline DLL'}
$out=Join-Path $B 'Candidate\WarSkylinesII.dll'; New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
Push-Location $B
try{
 Run-Step {dotnet build WarSkylinesII\WarSkylinesII.csproj -c Release -nologo -p:GameManagedPath=$GameManagedPath}
 Run-Step {dotnet build (Join-Path $F59 'Tools\RegistryInjector') -c Release -nologo}
 Run-Step {dotnet (Join-Path $F59 'Tools\RegistryInjector\bin\Release\net10.0\RegistryInjector.dll') (Join-Path $F59 'Baseline\WarSkylinesII.dll') 'WarSkylinesII\bin\Release\net48\WarSkylinesII.dll' $out $GameManagedPath}
 Copy-Item -LiteralPath (Join-Path $F61 'Candidate\WarSkylinesII.mjs') -Destination (Join-Path $B 'Candidate\WarSkylinesII.mjs') -Force
 'BUILT DLL '+(Sha $out)
 'UI  MJS '+(Sha (Join-Path $B 'Candidate\WarSkylinesII.mjs'))
}finally{
 Pop-Location
 foreach($d in (Join-Path $B 'WarSkylinesII\bin'),(Join-Path $B 'WarSkylinesII\obj')){if(Test-Path -LiteralPath $d){Remove-Item -LiteralPath $d -Recurse -Force}}
}
