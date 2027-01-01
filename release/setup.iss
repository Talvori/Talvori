[Setup]
AppId={{44E5D568-748E-4F37-B417-4B1CE55AFBEC}
AppName=Talvori
AppPublisher=Talvori
AppVersion=1.5.0
VersionInfoVersion=1.5.0.0
AppCopyright=Copyright © 2026 Talvori
AppPublisherURL=https://talvori.github.io/
AppSupportURL=https://github.com/Talvori/Talvori/issues
AppUpdatesURL=https://github.com/Talvori/Talvori/releases
DefaultDirName={localappdata}\Programs\Talvori
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
WizardStyle=modern
SetupIconFile=..\src\Talvori.ico
UninstallDisplayIcon={app}\Talvori.exe
Compression=lzma2
SolidCompression=yes
OutputDir=.
OutputBaseFilename=Talvori-1.5.0-Setup-x64
[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "fa"; MessagesFile: "Farsi.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "..\dist\ICSharpCode.AvalonEdit.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\AvalonEdit-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion

Source: "..\dist\Talvori.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\Microsoft.Web.WebView2.*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\WebView2-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\Guide.html"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\NOTICE.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\Talvori"; Filename: "{app}\Talvori.exe"
Name: "{autodesktop}\Talvori"; Filename: "{app}\Talvori.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\Talvori.exe"; Description: "{cm:LaunchProgram,Talvori}"; Flags: nowait postinstall skipifsilent
