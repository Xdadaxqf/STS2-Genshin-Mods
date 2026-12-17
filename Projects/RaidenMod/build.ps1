$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
 ./import.ps1
 if($LASTEXITCODE){throw "PCK build failed"}
 $sdk="$PSScriptRoot/../../Tools/dotnet/dotnet.exe"
 if(!(Test-Path $sdk)){$sdk="dotnet"}
 & $sdk build -c Release -v:q
 if($LASTEXITCODE){throw "DLL build failed"}
 New-Item -ItemType Directory -Force dist/RaidenMod|Out-Null
 Copy-Item RaidenMod.json,RaidenMod.pck,bin/Release/net9.0/RaidenMod.dll dist/RaidenMod -Force
}finally{Pop-Location}

