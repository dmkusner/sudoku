#ifndef AppVersion
  #define AppVersion "0.7.1"
#endif

#define RepositoryRoot AddBackslash(SourcePath) + ".."
#define PublishDir RepositoryRoot + "\artifacts\publish\win-x64"
#define InstallerDir RepositoryRoot + "\artifacts\installer"

[Setup]
AppId={{B0C41ED7-843E-48E8-9FF1-BB9D89D6A9A5}
AppName=Sudoku
AppVersion={#AppVersion}
AppVerName=Sudoku {#AppVersion}
DefaultDirName={localappdata}\Programs\Sudoku
DefaultGroupName=Sudoku
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir={#InstallerDir}
OutputBaseFilename=Sudoku-Setup-{#AppVersion}-x64
UninstallDisplayIcon={app}\Sudoku.App.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Sudoku"; Filename: "{app}\Sudoku.App.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Sudoku"; Filename: "{app}\Sudoku.App.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Sudoku.App.exe"; Description: "Launch Sudoku"; Flags: postinstall nowait skipifsilent
