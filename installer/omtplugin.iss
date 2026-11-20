; Inno Setup 6 script for the OMT plugin for OBS.
; Build with build-installer.ps1, or by hand:
;   ISCC /DAppVersion=1.0.0.19 /DPayloadDir=..\publish omtplugin.iss

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PayloadDir
  #define PayloadDir "..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\releases\installer"
#endif

[Setup]
AppId={{6C4E1B2A-9D3F-4A87-B5E1-2F8C7D9A0E43}
AppName=OMT Plugin for OBS
AppVersion={#AppVersion}
AppPublisher=Bread Media Solutions
AppPublisherURL=https://github.com/bmsolutionsvn/omtplugin
AppSupportURL=https://github.com/bmsolutionsvn/omtplugin/issues
AppUpdatesURL=https://github.com/bmsolutionsvn/omtplugin/releases
DefaultDirName={commonappdata}\obs-studio\plugins\omtplugin
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#OutputDir}
OutputBaseFilename=omtplugin-{#AppVersion}-win-x64-Installer
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=OMT Plugin for OBS
CloseApplications=yes
RestartApplications=no

[Files]
Source: "{#PayloadDir}\omtplugin.dll";   DestDir: "{app}\bin\64bit"; Flags: ignoreversion
Source: "{#PayloadDir}\libomt.dll";      DestDir: "{app}\bin\64bit"; Flags: ignoreversion
Source: "{#PayloadDir}\libvmx.dll";      DestDir: "{app}\bin\64bit"; Flags: ignoreversion
Source: "{#PayloadDir}\omthx.dll";       DestDir: "{app}\bin\64bit"; Flags: ignoreversion
Source: "{#PayloadDir}\av*.dll";         DestDir: "{app}\bin\64bit"; Flags: ignoreversion
Source: "{#PayloadDir}\sw*.dll";         DestDir: "{app}\bin\64bit"; Flags: ignoreversion

[UninstallDelete]
Type: filesandordirs; Name: "{app}\bin"
