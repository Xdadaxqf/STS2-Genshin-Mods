$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& F:/GPT/STS2-Modding/Tools/dotnet/dotnet.exe build --no-incremental -c Release '-p:DefineConstants=HU_TEST' -v:q
if($LASTEXITCODE){exit 1}
Copy-Item bin/Release/net9.0/HutaoMod.dll,HutaoMod.json,HutaoMod.pck ../test/mods/HutaoMod
Copy-Item obj/index.json ../test/ht-index.json
Set-Location ../test
$env:HU_FRAMES="1";$env:APPDATA="$pwd/profile"
$p=Start-Process -FilePath "$pwd/SlayTheSpire2.exe" -WindowStyle Hidden -WorkingDirectory $pwd -ArgumentList '--windowed','--resolution','480x320','--position','-3000,-3000','--force-steam=off','--log-file',"$pwd/render.log" -PassThru
if(!$p.WaitForExit(210000)){$p.Kill()}
Get-Content render.log | Select-String '\[HT\]|Hutao|Exception|ERROR' | Select-Object -Last 24



