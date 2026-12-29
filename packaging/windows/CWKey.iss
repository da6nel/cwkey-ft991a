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
AppName=CWKey FT-991A Edition
AppVersion={#MyVersion}
AppVerName=CWKey FT-991A Edition {#MyVersion}
AppPublisher=DA6NEL
AppPublisherURL=https://github.com/da6nel/cwkey-ft991a
AppSupportURL=https://github.com/da6nel/cwkey-ft991a/issues
AppUpdatesURL=https://github.com/da6nel/cwkey-ft991a/releases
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
; am Ende die Symbole neu einlesen lassen: sonst zeigt der Desktop das alte Logo aus dem Zwischenspeicher
ChangesAssociations=yes

[Languages]
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[CustomMessages]
it.LaunchApp=Avvia CWKey
en.LaunchApp=Start CWKey
de.LaunchApp=CWKey starten
fr.LaunchApp=Démarrer CWKey
it.DesktopIcon=Icona sul desktop
en.DesktopIcon=Desktop icon
de.DesktopIcon=Desktop-Symbol
fr.DesktopIcon=Icône sur le bureau
it.Manual=Manuale di CWKey (tedesco)
en.Manual=CWKey manual (German)
de.Manual=CWKey-Handbuch
fr.Manual=Manuel de CWKey
it.Setup=Guida alla configurazione di CWKey (tedesco)
en.Setup=CWKey setup guide (German)
de.Setup=CWKey-Einrichtungsanleitung
fr.Setup=Guide d’installation de CWKey

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; Flags: unchecked

[Files]
Source: "{#SrcDir}\CWKey.exe"; DestDir: "{app}"; Flags: ignoreversion
; Logo als eigene Datei mit neuem Namen: dafür hat Windows noch kein altes Bild gemerkt (bei neuem Logo Namen ändern)
Source: "..\icon.ico"; DestDir: "{app}"; DestName: "CWKey-Logo-2.ico"; Flags: ignoreversion
Source: "{#SrcDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SrcDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\docs\CWKey-FT991A-Handbuch.pdf"; DestDir: "{app}"; Flags: ignoreversion; Languages: not fr
Source: "..\..\docs\CWKey-FT991A-Einrichtung.pdf"; DestDir: "{app}"; Flags: ignoreversion; Languages: not fr
Source: "..\..\docs\CWKey-FT991A-Manuel-FR.pdf"; DestDir: "{app}"; Flags: ignoreversion; Languages: fr
Source: "..\..\docs\CWKey-FT991A-Guide-Installation-FR.pdf"; DestDir: "{app}"; Flags: ignoreversion; Languages: fr

[INI]
; lingua scelta nell'installer: CWKey la usa finché non se ne sceglie un'altra in ⚙
Filename: "{app}\language.ini"; Section: "CWKey"; Key: "language"; String: "{language}"; Flags: uninsdeletesection

[Icons]
Name: "{autoprograms}\CWKey"; Filename: "{app}\CWKey.exe"; IconFilename: "{app}\CWKey-Logo-2.ico"
Name: "{autoprograms}\{cm:Manual}"; Filename: "{app}\CWKey-FT991A-Handbuch.pdf"; Languages: not fr
Name: "{autoprograms}\{cm:Manual}"; Filename: "{app}\CWKey-FT991A-Manuel-FR.pdf"; Languages: fr
Name: "{autoprograms}\{cm:Setup}"; Filename: "{app}\CWKey-FT991A-Einrichtung.pdf"; Languages: not fr
Name: "{autoprograms}\{cm:Setup}"; Filename: "{app}\CWKey-FT991A-Guide-Installation-FR.pdf"; Languages: fr
Name: "{autodesktop}\CWKey"; Filename: "{app}\CWKey.exe"; IconFilename: "{app}\CWKey-Logo-2.ico"; Tasks: desktopicon
; vorhandene Verknüpfung auch ohne Häkchen erneuern, damit sie das neue Logo bekommt
Name: "{autodesktop}\CWKey"; Filename: "{app}\CWKey.exe"; IconFilename: "{app}\CWKey-Logo-2.ico"; Tasks: not desktopicon; Check: HasDesktopIcon

[Run]
Filename: "{app}\CWKey.exe"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent

[InstallDelete]
; altes Original-Handbuch und seine Verknüpfungen früherer Versionen
Type: files; Name: "{app}\CWKey-Manuale.pdf"
Type: files; Name: "{app}\CWKey-Manual.pdf"
Type: files; Name: "{autoprograms}\CWKey-Handbuch (englisch).lnk"
Type: files; Name: "{autoprograms}\Manuale di CWKey.lnk"
Type: files; Name: "{autoprograms}\CWKey manual.lnk"
; SunKey (vecchio nome): eseguibile e collegamenti non servono più
Type: files; Name: "{autopf}\SunKey\SunKey.exe"
Type: files; Name: "{autopf}\SunKey\language.ini"
Type: files; Name: "{autoprograms}\SunKey.lnk"
Type: files; Name: "{autoprograms}\Manuale di SunKey.lnk"
Type: files; Name: "{autoprograms}\SunKey manual.lnk"
Type: files; Name: "{autodesktop}\SunKey.lnk"

[UninstallDelete]
Type: files; Name: "{app}\language.ini"

[Code]
function HasDesktopIcon: Boolean;
begin
  Result := FileExists(ExpandConstant('{autodesktop}\CWKey.lnk'));
end;
