param(
 [switch]$Deploy,
 [switch]$TestBuild,
 [switch]$SkipAudio,
 [string]$GameDir='F:\SteamLibrary\steamapps\common\Slay the Spire 2',
 [string]$RitsuDir=''
)
$ErrorActionPreference='Stop'
if(Test-Path "$PSScriptRoot/Tools/dotnet/dotnet.exe"){
 $env:DOTNET_ROOT="$PSScriptRoot\Tools\dotnet"
 $env:Path="$env:DOTNET_ROOT;$env:Path"
}
Push-Location "$PSScriptRoot\Projects\GeoMod"
try{
 ./atlas.ps1
 if(-not $SkipAudio){
  ./extract.ps1
 }else{
  Write-Host '[GeoMod] Skipping voice extraction (-SkipAudio)'
 }
 node generate.cjs
 if($LASTEXITCODE){throw 'content generation failed'}
 node ../../Tests/check.cjs
 if($LASTEXITCODE){throw 'catalog validation failed'}
 $buildArgs=@('build','-c','Release',"-p:GeoTest=$TestBuild","-p:GameDir=$GameDir",'-v:q')
 if($RitsuDir){$buildArgs+="-p:RitsuDir=$RitsuDir"}
 & dotnet @buildArgs
 if($LASTEXITCODE){throw 'build failed'}
 $out="$PSScriptRoot\Output\GeoMod"
 New-Item -ItemType Directory -Force $out | Out-Null
 Copy-Item bin/Release/net9.0/GeoMod.dll,GeoMod.json,GeoMod.pck,effects.json $out -Force
 if($Deploy){
  $dest=Join-Path $GameDir 'mods\GeoMod'
  if(Get-Process SlayTheSpire2 -ErrorAction Ignore){throw 'Close game before deployment'}
  if(Test-Path $dest){
   if(!(Test-Path "$dest\.geo-managed")){throw 'Existing unmanaged GeoMod folder'}
   Copy-Item -LiteralPath $dest -Destination "$PSScriptRoot\Output\backup-$(Get-Date -Format yyyyMMddHHmmssfff)" -Recurse
  }
  New-Item -ItemType Directory -Force $dest|Out-Null
  Set-Content "$dest\.geo-managed" 'GeoMod'
  if(!(Test-Path "$dest\effects.json")){Copy-Item "$out\effects.json" $dest}
  Copy-Item "$out\GeoMod.*" $dest -Force
 }
}finally{Pop-Location}
