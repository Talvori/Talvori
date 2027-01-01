Set-Location "$PSScriptRoot\..\src"
$root=Join-Path $env:TEMP ("TalvoriPage"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $root | Out-Null
Copy-Item mark.png "$root\art.png"
'body{background:#392878;color:white;font:20px Segoe UI;margin:30px} img{width:80px}'| Set-Content "$root\style.css"
'<title>OrbitTest</title><link rel="stylesheet" href="style.css"><img src="art.png"><h2>Hello Talvori</h2><script>document.title="script ran"</script>'| Set-Content "$root\test.html"
$s=(Get-Content App.cs -Raw).Replace('a.Layout();};','a.Layout();a.CheckPage();};').Replace('var a=new App();','var a=new App();a.config=args[0];').Replace('e.Handled=true;a.Error(e.Exception);','F.WriteAllText("../tests/transfers.txt",e.Exception.ToString());Environment.Exit(3);')
$s|Set-Content ../tests/PageApp.cs -Encoding utf8BOM
(Get-Content build.cmd -Raw).Replace('outdir=..\dist','outdir=..\tests').Replace('..\dist\Talvori.exe *.cs','..\tests\transfer.exe ..\tests\PageApp.cs ..\tests\TransferTest.cs Polish.cs Ops.cs Report.cs Browser.cs Scan.cs Pdf.cs Preview.cs Preferences.cs Documents.cs WebPreview.cs FileProgress.cs ShellTools.cs Home.cs Audio.cs').Replace('cd /d "%~dp0"','cd /d "%~dp0..\src"')|Set-Content ../tests/page.cmd -Encoding ascii
& ../tests/page.cmd
if($LASTEXITCODE -eq 0){
 $p=Start-Process ../tests/transfer.exe -ArgumentList ('"'+$root+'"') -PassThru -WindowStyle Hidden
 if($p.WaitForExit(23000)){Get-Content ../tests/transfers.txt}else{"timeout"}
}

