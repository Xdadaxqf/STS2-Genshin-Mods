$ff=(Get-ChildItem "$PSScriptRoot/../../Tools/imageio_ffmpeg/binaries/*.exe" |Select-Object -First 1).FullName
if(!$ff){$ff=(Get-Command ffmpeg).Source}
$src=(Get-ChildItem "$PSScriptRoot/../../素材/语音" -Filter '*全语音*.mp3'|Select-Object -First 1).FullName
if(!$src){throw 'Missing local voice source'}
$cue=Get-Content "$PSScriptRoot/voices.json" -Raw -Encoding utf8|ConvertFrom-Json
foreach($entry in $cue.psobject.Properties){
 $dst="$PSScriptRoot/obj/$($entry.Name).mp3"
 $start=$entry.Value[0];$length=$entry.Value[1]-$start
 $fade=[Math]::Round($length-0.08,3)
 & $ff -hide_banner -loglevel error -y -ss $start -t $length -i $src -af "afade=t=in:d=0.025,afade=t=out:st=$($fade):d=0.075" -ac 1 -ar 44100 -codec:a libmp3lame -b:a 112k -map_metadata -1 $dst
 if($LASTEXITCODE){throw "Failed to encode $dst"}
}
