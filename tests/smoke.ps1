Set-Location "$PSScriptRoot\..\src"
$root=Join-Path $env:TEMP ("TalvoriSmoke"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path "$root\Custom","$root\Plain" | Out-Null
if($env:TALVORI_FFMPEG){
 foreach($ext in 'mp3','m4a','wav'){
  & $env:TALVORI_FFMPEG -loglevel error -f lavfi -i anullsrc -t 3 "$root/test +# آهنگ.$ext"
  if($LASTEXITCODE){throw "Cannot generate silent audio fixture"}
 }
}
Copy-Item mark.png "$root/sample.png"
"print(42)" | Set-Content "$root/sample.py"
"# Field notes","","## Project checklist","- Review **folder sizes**","- Test playback",""," > Saved locally" | Set-Content "$root/sample.md"
Copy-Item Talvori.ico "$root\Custom"
"[.ShellClassInfo]","IconResource=Talvori.ico,0" | Set-Content "$root\Custom\desktop.ini" -Encoding ascii
attrib +s +h "$root\Custom\desktop.ini"
attrib +r "$root\Custom"
Copy-Item ../dist/Guide.html "$root\Guide.html"
$s=(Get-Content App.cs -Raw).Replace('a.Layout();};','a.Layout();a.Smoke();};').Replace('var a=new App();','var a=new App();a.config=args[0];').Replace('e.Handled=true;a.Error(e.Exception);','F.WriteAllText("../tests/smoke.txt",e.Exception.ToString());Environment.Exit(3);').Replace('MessageBox.Show(ex.GetBaseException().Message,"Talvori");','F.WriteAllText("../tests/smoke.txt",ex.ToString());')
$s|Set-Content ../tests/SmokeApp.cs -Encoding utf8BOM
(Get-Content build.cmd -Raw).Replace('outdir=..\dist','outdir=..\tests').Replace('..\dist\Talvori.exe *.cs','..\tests\smoke.exe ..\tests\SmokeApp.cs ..\tests\Smoke.cs Polish.cs Ops.cs Report.cs Browser.cs Scan.cs Pdf.cs Preview.cs Preferences.cs Documents.cs WebPreview.cs FileProgress.cs ShellTools.cs Home.cs Audio.cs').Replace('cd /d "%~dp0"','cd /d "%~dp0..\src"')|Set-Content ../tests/smoke.cmd -Encoding ascii
"START" | Set-Content ../tests/smoke.txt
& ../tests/smoke.cmd
if($LASTEXITCODE -eq 0){
 $p=Start-Process ../tests/smoke.exe -ArgumentList ('"'+$root+'"') -PassThru -WindowStyle Hidden
 if($p.WaitForExit(65000)){Get-Content ../tests/smoke.txt}else{"timeout"}
}
