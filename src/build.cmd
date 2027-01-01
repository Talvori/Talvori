@echo off
cd /d "%~dp0"
if not exist "..\dist" mkdir "..\dist"
set "outdir=..\dist"
for %%i in (Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.Wpf.dll WebView2Loader.dll) do copy /y "webview\%%i" "%outdir%\%%i" >nul || exit /b 1
copy /y webview\LICENSE.txt "%outdir%\WebView2-LICENSE.txt" >nul || exit /b 1
for %%i in (ICSharpCode.AvalonEdit.dll AvalonEdit-LICENSE.txt) do copy /y "%%i" "%outdir%\%%i" >nul || exit /b 1
copy /y Guide.html "%outdir%\Guide.html" >nul || exit /b 1
copy /y NOTICE.txt "%outdir%\NOTICE.txt" >nul || exit /b 1
set f=%windir%\Microsoft.NET\Framework64\v4.0.30319
set m=%windir%\System32\WinMetadata
"%f%\csc.exe" /nologo /optimize+ /platform:x64 /r:ICSharpCode.AvalonEdit.dll /r:webview\Microsoft.Web.WebView2.Core.dll,webview\Microsoft.Web.WebView2.Wpf.dll /lib:"%f%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll,System.Runtime.WindowsRuntime.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,System.Windows.Forms.dll,System.Drawing.dll /r:%m%\Windows.Media.winmd,%m%\Windows.Data.winmd,%m%\Windows.Foundation.winmd,%m%\Windows.Storage.winmd /target:winexe /resource:Main.xaml /resource:mark.png /win32icon:Talvori.ico /out:..\dist\Talvori.exe *.cs







