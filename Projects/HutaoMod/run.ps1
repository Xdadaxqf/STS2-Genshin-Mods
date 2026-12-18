$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& F:/GPT/STS2-Modding/Tools/dotnet/dotnet.exe build --no-incremental -c Release '-p:DefineConstants=HU_TEST' -v:q
if($LASTEXITCODE){exit 1}
Copy-Item bin/Release/net9.0/HutaoMod.dll,HutaoMod.json,HutaoMod.pck ../test/mods/HutaoMod
Copy-Item obj/index.json ../test/ht-index.json
Set-Location ../test
$env:APPDATA="$pwd/profile"
$p=Start-Process -FilePath "$pwd/SlayTheSpire2.exe" -WindowStyle Hidden -WorkingDirectory $pwd -ArgumentList '--headless','--time-scale','6','--force-steam=off','--log-file',"$pwd/check.log" -PassThru
if(!$p.WaitForExit(180000)){$p.Kill()}
Get-Content check.log | Select-String '\[HT\]|Hutao|Exception|ERROR' | Select-Object -Last 24




