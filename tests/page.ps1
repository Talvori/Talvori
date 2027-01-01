Set-Location "$PSScriptRoot\..\src"
$root=Join-Path $env:TEMP ("TalvoriPage"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $root | Out-Null
Copy-Item mark.png "$root\art.png"
'body{background:#392878;color:white;font:17px Segoe UI;margin:0;padding:36px;background-image:radial-gradient(circle at top right,#7661f6,transparent 68%)} img{width:68px} h2{font-size:36px;letter-spacing:-1px;margin:22px 0 4px} p{color:#ddd9ff;margin:0 0 40px}div{background:#ffffff20;border-radius:15px;padding:18px;margin:12px 0;border:1px solid #ffffff30}'| Set-Content "$root\style.css"
'<title>OrbitTest</title><link rel="stylesheet" href="style.css"><img src="art.png"><h2>Talvori</h2><p>File explorer for Windows</p><div>01　 Browse your folders</div><div>02　 Preview HTML pages</div><div>03　 Track file transfers</div><script>document.title="script ran"</script>'| Set-Content "$root\test.html"
$s=(Get-Content App.cs -Raw).Replace('a.Layout();};','a.Layout();a.CheckPage();};').Replace('var a=new App();','var a=new App();a.config=args[0];').Replace('e.Handled=true;a.Error(e.Exception);','F.WriteAllText("../tests/webresult.txt",e.Exception.ToString());Environment.Exit(3);')
$s|Set-Content ../tests/PageApp.cs -Encoding utf8BOM
(Get-Content build.cmd -Raw).Replace('outdir=..\dist','outdir=..\tests').Replace('..\dist\Talvori.exe *.cs','..\tests\page.exe ..\tests\PageApp.cs ..\tests\PageTest.cs Polish.cs Ops.cs Report.cs Browser.cs Scan.cs Pdf.cs Preview.cs Preferences.cs Documents.cs WebPreview.cs FileProgress.cs ShellTools.cs Home.cs Audio.cs').Replace('cd /d "%~dp0"','cd /d "%~dp0..\src"')|Set-Content ../tests/page.cmd -Encoding ascii
& ../tests/page.cmd
if($LASTEXITCODE -eq 0){
 $p=Start-Process ../tests/page.exe -ArgumentList ('"'+$root+'"') -PassThru -WindowStyle Hidden
 if($p.WaitForExit(23000)){Get-Content ../tests/webresult.txt}else{"timeout"}
}
