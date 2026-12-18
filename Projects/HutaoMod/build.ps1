$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try {
 ./assets.ps1
 if($LASTEXITCODE){throw "PCK build failed"}
 node audit.cjs
 if($LASTEXITCODE){throw "PCK audit failed"}
 $sdk="F:/GPT/STS2-Modding/Tools/dotnet/dotnet.exe"
 if(!(Test-Path $sdk)){$sdk="dotnet"}
 & $sdk build -c Release -v:q
 if($LASTEXITCODE){throw "DLL build failed"}
 New-Item -ItemType Directory -Force dist/HutaoMod|Out-Null
 Copy-Item HutaoMod.json,HutaoMod.pck,bin/Release/net9.0/HutaoMod.dll dist/HutaoMod -Force
}finally{Pop-Location}
