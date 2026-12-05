# Builds WarSkylinesII.dll from src\ (Windows, .NET 10 SDK, Cities: Skylines II installed).
#   .\build.ps1 -RegistryDll <path to a released WarSkylinesII.dll> [-GameManagedPath <...\Cities2_Data\Managed>]
# Unity writes the mod's ECS type registry with its IL post-processor; that IL has no C# form, so
# tools\RegistryInjector copies it from a released WarSkylinesII.dll (for example the one in the Fix62 release zip)
# into the DLL compiled from source. Output: out\WarSkylinesII.dll. The UI bundle (WarSkylinesII.mjs) is not built
# here: the ui\ scripts patch the released bundle (see README.md).
param(
 [Parameter(Mandatory)][string]$RegistryDll,
 [string]$GameManagedPath='C:\Program Files (x86)\Steam\steamapps\common\Cities Skylines II\Cities2_Data\Managed'
)
$ErrorActionPreference='Stop'
$B=$PSScriptRoot
function Run-Step([scriptblock]$s){& $s; if($LASTEXITCODE -ne 0){throw ('Build failed: '+$LASTEXITCODE)}}
if(!(Test-Path -LiteralPath (Join-Path $GameManagedPath 'Game.dll'))){throw 'Cities: Skylines II Managed folder not found; pass -GameManagedPath "<game folder>\Cities2_Data\Managed"'}
$RegistryDll=(Resolve-Path -LiteralPath $RegistryDll).Path
$out=Join-Path $B 'out\WarSkylinesII.dll'; New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
Push-Location $B
try{
 Run-Step {dotnet build src\WarSkylinesII\WarSkylinesII.csproj -c Release -nologo -p:GameManagedPath=$GameManagedPath}
 Run-Step {dotnet build tools\RegistryInjector -c Release -nologo}
 Run-Step {dotnet tools\RegistryInjector\bin\Release\net10.0\RegistryInjector.dll $RegistryDll src\WarSkylinesII\bin\Release\net48\WarSkylinesII.dll $out $GameManagedPath}
 'BUILT '+$out+' SHA256 '+(Get-FileHash -LiteralPath $out).Hash
}finally{Pop-Location}
