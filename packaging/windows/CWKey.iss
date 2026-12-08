; Installer di CWKey per Windows (Inno Setup 6): sceglie la lingua (italiano o inglese) e la scrive per il programma.
; iscc /DMyVersion=0.5.0 /DSrcDir=..\..\publish packaging\windows\CWKey.iss

#ifndef MyVersion
  #define MyVersion "0.0.0"
#endif
#ifndef SrcDir
  #define SrcDir "..\..\publish"
#endif

[Setup]
AppId={{6C1B8E2A-4D5F-4B7A-9E3C-5A2F7D1E8B40}
AppName=CWKey
AppVersion={#MyVersion}
AppVerName=CWKey {#MyVersion}
AppPublisher=IZ0JNY
AppPublisherURL=https://github.com/IZ0JNY/HF-Sun-SDR
AppSupportURL=https://github.com/IZ0JNY/HF-Sun-SDR/issues
AppUpdatesURL=https://github.com/IZ0JNY/HF-Sun-SDR/releases
DefaultDirName={autopf}\CWKey
; CWKey è il nuovo nome di SunKey: stesso AppId, così l'installazione di SunKey viene aggiornata e tolta dall'elenco
UsePreviousAppDir=no
DefaultGroupName=CWKey
DisableProgramGroupPage=yes
LicenseFile=..\..\LICENSE
OutputDir=..\..\dist-installer
OutputBaseFilename=CWKey-Setup
SetupIconFile=..\icon.ico
UninstallDisplayIcon={app}\CWKey.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ShowLanguageDialog=yes
UsePreviousLanguage=no

[Languages]
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[CustomMessages]
it.LaunchApp=Avvia CWKey
en.LaunchApp=Start CWKey
de.LaunchApp=CWKey starten
it.DesktopIcon=Icona sul desktop
en.DesktopIcon=Desktop icon
de.DesktopIcon=Desktop-Symbol
it.Manual=Manuale di CWKey
en.Manual=CWKey manual
de.Manual=CWKey-Handbuch (englisch)

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; Flags: unchecked

[Files]
Source: "{#SrcDir}\CWKey.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SrcDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SrcDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\docs\CWKey-Manuale.pdf"; DestDir: "{app}"; Languages: it; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\..\docs\CWKey-Manual.pdf"; DestDir: "{app}"; Languages: en de; Flags: ignoreversion skipifsourcedoesntexist

[INI]
; lingua scelta nell'installer: CWKey la usa finché non se ne sceglie un'altra in ⚙
Filename: "{app}\language.ini"; Section: "CWKey"; Key: "language"; String: "{language}"; Flags: uninsdeletesection

[Icons]
Name: "{autoprograms}\CWKey"; Filename: "{app}\CWKey.exe"
Name: "{autoprograms}\{cm:Manual}"; Filename: "{app}\CWKey-Manuale.pdf"; Languages: it
Name: "{autoprograms}\{cm:Manual}"; Filename: "{app}\CWKey-Manual.pdf"; Languages: en de
Name: "{autodesktop}\CWKey"; Filename: "{app}\CWKey.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\CWKey.exe"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent

[InstallDelete]
; SunKey (vecchio nome): eseguibile e collegamenti non servono più
Type: files; Name: "{autopf}\SunKey\SunKey.exe"
Type: files; Name: "{autopf}\SunKey\language.ini"
Type: files; Name: "{autoprograms}\SunKey.lnk"
Type: files; Name: "{autoprograms}\Manuale di SunKey.lnk"
Type: files; Name: "{autoprograms}\SunKey manual.lnk"
Type: files; Name: "{autodesktop}\SunKey.lnk"

[UninstallDelete]
Type: files; Name: "{app}\language.ini"
