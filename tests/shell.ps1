Set-Location "$PSScriptRoot\..\src"
$root=Join-Path $env:TEMP ("TalvoriShell"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $root | Out-Null
"incoming text" | Set-Content "$root/example.txt"
$s=(Get-Content App.cs -Raw).Replace('a.Layout();};','a.Layout();a.ShellCheck();};').Replace('var a=new App();','var a=new App();a.config=args[0];').Replace('e.Handled=true;a.Error(e.Exception);','F.WriteAllText("../tests/shell-result.txt",e.Exception.ToString());Environment.Exit(3);').Replace('MessageBox.Show(ex.GetBaseException().Message,"Talvori");','F.WriteAllText("../tests/shell-result.txt",ex.ToString());')
$s|Set-Content ../tests/ShellApp.cs -Encoding utf8BOM
(Get-Content build.cmd -Raw).Replace('outdir=..\dist','outdir=..\tests').Replace('..\dist\Talvori.exe *.cs','..\tests\shelltest.exe ..\tests\ShellApp.cs ..\tests\ShellTest.cs Polish.cs Ops.cs Report.cs Browser.cs Scan.cs Pdf.cs Preview.cs Preferences.cs Documents.cs WebPreview.cs FileProgress.cs ShellTools.cs Home.cs Audio.cs').Replace('cd /d "%~dp0"','cd /d "%~dp0..\src"')|Set-Content ../tests/shell.cmd -Encoding ascii
"START" | Set-Content ../tests/shell-result.txt
& ../tests/shell.cmd
if($LASTEXITCODE -eq 0){
 $p=Start-Process ../tests/shelltest.exe -ArgumentList ('"'+$root+'"') -PassThru -WindowStyle Hidden
 if($p.WaitForExit(48000)){Get-Content ../tests/shell-result.txt}else{"timeout"}
}
