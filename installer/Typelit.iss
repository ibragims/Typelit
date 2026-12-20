; Typelit installer (Inno Setup 6 or 7)
; Build:  .\build.ps1  (or open this file in Inno Setup and press Ctrl+F9)
; Needs the published app in ..\publish (see build.ps1).

#define AppName "Typelit"
; The version comes from ..\version.txt (build.ps1 raises it with every release),
; so compiling this file by hand in Inno Setup gives the same number.
#ifndef AppVersion
  #define VerFile FileOpen(AddBackslash(SourcePath) + "..\version.txt")
  #define AppVersion Trim(FileRead(VerFile))
  #expr FileClose(VerFile)
  #undef VerFile
#endif
#define AppExe "Typelit.exe"

[Setup]
AppId={{E20A1A96-764B-470F-8869-893ADBC9D1EC}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=IbraGims
AppCopyright=© 2026 IbraGims
AppComments=Free software. Not for sale.
VersionInfoCompany=IbraGims
VersionInfoCopyright=© 2026 IbraGims
VersionInfoDescription=Typelit — on-the-fly transliteration
VersionInfoVersion={#AppVersion}
LicenseFile=..\LICENSE.txt
DefaultDirName={autopf}\Typelit
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=TypelitSetup-{#AppVersion}
SetupIconFile=..\Icons\ico\Typelit-normal-typing.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName} {#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
CloseApplications=yes
RestartApplications=no
MinVersion=10.0
#ifdef SIGN
SignTool=typelit
SignedUninstaller=yes
#endif

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "pl"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "ca"; MessagesFile: "compiler:Languages\Catalan.isl"
Name: "sv"; MessagesFile: "compiler:Languages\Swedish.isl"
Name: "da"; MessagesFile: "compiler:Languages\Danish.isl"
Name: "nb"; MessagesFile: "compiler:Languages\Norwegian.isl"
Name: "fi"; MessagesFile: "compiler:Languages\Finnish.isl"
Name: "cs"; MessagesFile: "compiler:Languages\Czech.isl"
Name: "sk"; MessagesFile: "compiler:Languages\Slovak.isl"
Name: "sl"; MessagesFile: "compiler:Languages\Slovenian.isl"
Name: "hu"; MessagesFile: "compiler:Languages\Hungarian.isl"
Name: "bg"; MessagesFile: "compiler:Languages\Bulgarian.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "hy"; MessagesFile: "compiler:Languages\Armenian.isl"

[CustomMessages]
DotNetTitle=Downloading .NET 10 Desktop Runtime
DotNetDesc=Typelit needs the free .NET 10 Desktop Runtime from Microsoft. Setup is downloading it (about 57 MB).
DotNetInstalling=Installing .NET 10 Desktop Runtime…
DotNetFailed=.NET 10 Desktop Runtime could not be installed (%1).%n%nDownload "Windows Desktop Runtime x64" from:%nhttps://dotnet.microsoft.com/download/dotnet/10.0%n%nInstall it, then run this setup again.
ru.DotNetTitle=Загрузка .NET 10 Desktop Runtime
ru.DotNetDesc=Для Typelit нужна бесплатная среда .NET 10 Desktop Runtime от Microsoft. Установщик скачивает её (около 57 МБ).
ru.DotNetInstalling=Установка .NET 10 Desktop Runtime…
ru.DotNetFailed=Не удалось установить .NET 10 Desktop Runtime (%1).%n%nСкачайте «Windows Desktop Runtime x64» отсюда:%nhttps://dotnet.microsoft.com/download/dotnet/10.0%n%nУстановите его и запустите этот установщик снова.
ru.TaskAutostart=Запускать Typelit вместе с Windows
en.TaskAutostart=Start Typelit with Windows
ru.TaskPerApp=Помнить язык отдельно для каждой программы (настройка Windows)
en.TaskPerApp=Remember the input language separately for each app (Windows setting)
ru.GroupWindows=Настройка Windows:
en.GroupWindows=Windows settings:
ru.Launch=Запустить Typelit
en.Launch=Launch Typelit
ru.LicenseName=Лицензия Typelit
en.LicenseName=Typelit license
uk.TaskAutostart=Запускати Typelit разом з Windows
uk.TaskPerApp=Пам'ятати мову окремо для кожної програми (налаштування Windows)
uk.GroupWindows=Налаштування Windows:
uk.Launch=Запустити Typelit
uk.LicenseName=Ліцензія Typelit
nl.TaskAutostart=Typelit starten met Windows
nl.TaskPerApp=Invoertaal per app onthouden (Windows-instelling)
nl.GroupWindows=Windows-instellingen:
nl.Launch=Typelit starten
nl.LicenseName=Typelit-licentie
fr.TaskAutostart=Démarrer Typelit avec Windows
fr.TaskPerApp=Mémoriser la langue de saisie pour chaque application (réglage Windows)
fr.GroupWindows=Réglages de Windows :
fr.Launch=Lancer Typelit
fr.LicenseName=Licence de Typelit
de.TaskAutostart=Typelit mit Windows starten
de.TaskPerApp=Eingabesprache für jede App merken (Windows-Einstellung)
de.GroupWindows=Windows-Einstellungen:
de.Launch=Typelit starten
de.LicenseName=Typelit-Lizenz
pl.TaskAutostart=Uruchamiaj Typelit razem z Windows
pl.TaskPerApp=Zapamiętuj język wprowadzania osobno dla każdej aplikacji (ustawienie Windows)
pl.GroupWindows=Ustawienia Windows:
pl.Launch=Uruchom Typelit
pl.LicenseName=Licencja Typelit
es.TaskAutostart=Iniciar Typelit con Windows
es.TaskPerApp=Recordar el idioma de entrada para cada aplicación (ajuste de Windows)
es.GroupWindows=Ajustes de Windows:
es.Launch=Iniciar Typelit
es.LicenseName=Licencia de Typelit
en.TaskAdmin=Also work in apps run as administrator (Typelit starts with administrator rights at sign-in)
ru.TaskAdmin=Работать и в программах от администратора (Typelit запускается с правами администратора при входе)
uk.TaskAdmin=Працювати й у програмах від адміністратора (Typelit запускається з правами адміністратора під час входу)
nl.TaskAdmin=Ook werken in apps als administrator (Typelit start met beheerdersrechten bij aanmelden)
fr.TaskAdmin=Fonctionner aussi dans les applications administrateur (Typelit démarre avec les droits d'administrateur à l'ouverture de session)
de.TaskAdmin=Auch in Administrator-Apps arbeiten (Typelit startet bei der Anmeldung mit Administratorrechten)
pl.TaskAdmin=Działaj także w aplikacjach uruchomionych jako administrator (Typelit startuje z uprawnieniami administratora przy logowaniu)
es.TaskAdmin=Funcionar también en aplicaciones de administrador (Typelit se inicia con derechos de administrador al iniciar sesión)
it.TaskAutostart=Avvia Typelit con Windows
it.TaskPerApp=Ricorda la lingua di input separatamente per ogni app (impostazione di Windows)
it.GroupWindows=Impostazioni di Windows:
it.Launch=Avvia Typelit
it.LicenseName=Licenza di Typelit
it.TaskAdmin=Funziona anche nelle app eseguite come amministratore (Typelit si avvia con i diritti di amministratore all'accesso)
pt.TaskAutostart=Iniciar o Typelit com o Windows
pt.TaskPerApp=Lembrar o idioma de entrada separadamente para cada aplicativo (configuração do Windows)
pt.GroupWindows=Configurações do Windows:
pt.Launch=Iniciar o Typelit
pt.LicenseName=Licença do Typelit
pt.TaskAdmin=Funcionar também em aplicativos executados como administrador (o Typelit inicia com direitos de administrador ao entrar)
ca.TaskAutostart=Inicia el Typelit amb Windows
ca.TaskPerApp=Recorda l'idioma d'entrada per separat per a cada aplicació (opció de Windows)
ca.GroupWindows=Opcions de Windows:
ca.Launch=Inicia el Typelit
ca.LicenseName=Llicència del Typelit
ca.TaskAdmin=Funciona també en aplicacions executades com a administrador (el Typelit s'inicia amb drets d'administrador en iniciar la sessió)
sv.TaskAutostart=Starta Typelit med Windows
sv.TaskPerApp=Kom ihåg inmatningsspråket separat för varje app (Windows-inställning)
sv.GroupWindows=Windows-inställningar:
sv.Launch=Starta Typelit
sv.LicenseName=Typelit-licens
sv.TaskAdmin=Fungera även i appar som körs som administratör (Typelit startar med administratörsbehörighet vid inloggning)
da.TaskAutostart=Start Typelit med Windows
da.TaskPerApp=Husk inputsproget separat for hver app (Windows-indstilling)
da.GroupWindows=Windows-indstillinger:
da.Launch=Start Typelit
da.LicenseName=Typelit-licens
da.TaskAdmin=Virk også i apps, der køres som administrator (Typelit starter med administratorrettigheder ved logon)
nb.TaskAutostart=Start Typelit med Windows
nb.TaskPerApp=Husk inndataspråket separat for hver app (Windows-innstilling)
nb.GroupWindows=Windows-innstillinger:
nb.Launch=Start Typelit
nb.LicenseName=Typelit-lisens
nb.TaskAdmin=Fungere også i apper som kjøres som administrator (Typelit starter med administratorrettigheter ved pålogging)
fi.TaskAutostart=Käynnistä Typelit Windowsin mukana
fi.TaskPerApp=Muista syöttökieli erikseen kullekin sovellukselle (Windowsin asetus)
fi.GroupWindows=Windowsin asetukset:
fi.Launch=Käynnistä Typelit
fi.LicenseName=Typelitn käyttöoikeus
fi.TaskAdmin=Toimi myös järjestelmänvalvojana suoritettavissa sovelluksissa (Typelit käynnistyy järjestelmänvalvojan oikeuksin kirjautumisen yhteydessä)
cs.TaskAutostart=Spouštět Typelit se systémem Windows
cs.TaskPerApp=Pamatovat si jazyk zadávání zvlášť pro každou aplikaci (nastavení Windows)
cs.GroupWindows=Nastavení Windows:
cs.Launch=Spustit Typelit
cs.LicenseName=Licence Typelit
cs.TaskAdmin=Fungovat i v aplikacích spuštěných jako správce (Typelit se po přihlášení spouští s právy správce)
sk.TaskAutostart=Spúšťať Typelit so systémom Windows
sk.TaskPerApp=Pamätať si jazyk zadávania osobitne pre každú aplikáciu (nastavenie Windows)
sk.GroupWindows=Nastavenia Windows:
sk.Launch=Spustiť Typelit
sk.LicenseName=Licencia Typelit
sk.TaskAdmin=Fungovať aj v aplikáciách spustených ako správca (Typelit sa po prihlásení spúšťa s právami správcu)
sl.TaskAutostart=Zaženi Typelit ob zagonu sistema Windows
sl.TaskPerApp=Zapomni si jezik vnosa ločeno za vsako aplikacijo (nastavitev sistema Windows)
sl.GroupWindows=Nastavitve sistema Windows:
sl.Launch=Zaženi Typelit
sl.LicenseName=Licenca Typelit
sl.TaskAdmin=Deluj tudi v aplikacijah, zagnanih kot skrbnik (Typelit se ob prijavi zažene s skrbniškimi pravicami)
hu.TaskAutostart=A Typelit indítása a Windows rendszerrel
hu.TaskPerApp=A beviteli nyelv megjegyzése külön minden alkalmazáshoz (Windows-beállítás)
hu.GroupWindows=Windows-beállítások:
hu.Launch=A Typelit indítása
hu.LicenseName=A Typelit licence
hu.TaskAdmin=Működés rendszergazdaként futtatott alkalmazásokban is (a Typelit bejelentkezéskor rendszergazdai jogokkal indul)
bg.TaskAutostart=Стартиране на Typelit заедно с Windows
bg.TaskPerApp=Запомняне на езика за въвеждане поотделно за всяко приложение (настройка на Windows)
bg.GroupWindows=Настройки на Windows:
bg.Launch=Стартиране на Typelit
bg.LicenseName=Лиценз на Typelit
bg.TaskAdmin=Работа и в приложения, стартирани като администратор (Typelit се стартира с права на администратор при влизане)
tr.TaskAutostart=Typelit'yı Windows ile birlikte başlat
tr.TaskPerApp=Giriş dilini her uygulama için ayrı hatırla (Windows ayarı)
tr.GroupWindows=Windows ayarları:
tr.Launch=Typelit'yı başlat
tr.LicenseName=Typelit lisansı
tr.TaskAdmin=Yönetici olarak çalıştırılan uygulamalarda da çalış (Typelit oturum açılırken yönetici haklarıyla başlar)
hy.TaskAutostart=Գործարկել Typelit-ն Windows-ի հետ
hy.TaskPerApp=Հիշել մուտքագրման լեզուն առանձին յուրաքանչյուր ծրագրի համար (Windows-ի կարգավորում)
hy.GroupWindows=Windows-ի կարգավորումներ:
hy.Launch=Գործարկել Typelit-ն
hy.LicenseName=Typelit-ի լիցենզիա
hy.TaskAdmin=Աշխատել նաև ադմինիստրատորի անունից գործարկված ծրագրերում (Typelit-ն մուտք գործելիս գործարկվում է ադմինիստրատորի իրավունքներով)

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"
Name: "adminstart"; Description: "{cm:TaskAdmin}"; Flags: unchecked
Name: "perapp"; Description: "{cm:TaskPerApp}"; GroupDescription: "{cm:GroupWindows}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Layouts\*.lzu"; DestDir: "{app}\Layouts"; Flags: ignoreversion
Source: "..\Lang\*.json"; DestDir: "{app}\Lang"; Flags: ignoreversion
Source: "..\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{group}\{cm:LicenseName}"; Filename: "{app}\LICENSE.txt"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; Windows language settings and autostart are per user, so they run as the user who started the installer.
Filename: "{app}\{#AppExe}"; Parameters: "--setup lang={language}"; Flags: runasoriginaluser waituntilterminated runhidden
Filename: "{app}\{#AppExe}"; Parameters: "--setup perapp"; Flags: runasoriginaluser waituntilterminated runhidden; Tasks: perapp
Filename: "{app}\{#AppExe}"; Parameters: "--admin-task on ""{username}"""; Flags: waituntilterminated runhidden; Tasks: adminstart
Filename: "{app}\{#AppExe}"; Parameters: "--admin-task off"; Flags: waituntilterminated runhidden; Tasks: not adminstart
Filename: "{app}\{#AppExe}"; Parameters: "--autostart on"; Flags: runasoriginaluser waituntilterminated runhidden; Tasks: autostart and not adminstart
Filename: "{app}\{#AppExe}"; Parameters: "--autostart off"; Flags: runasoriginaluser waituntilterminated runhidden; Tasks: not autostart or adminstart
Filename: "{app}\{#AppExe}"; Description: "{cm:Launch}"; Flags: runasoriginaluser nowait postinstall skipifsilent; Tasks: not adminstart
Filename: "{sys}\schtasks.exe"; Parameters: "/Run /TN Typelit"; Description: "{cm:Launch}"; Flags: nowait postinstall skipifsilent runhidden; Tasks: adminstart

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/im {#AppExe} /f"; Flags: runhidden; RunOnceId: "KillApp"
Filename: "{app}\{#AppExe}"; Parameters: "--autostart off"; Flags: runhidden; RunOnceId: "AutostartOff"
Filename: "{app}\{#AppExe}"; Parameters: "--admin-task off"; Flags: runhidden waituntilterminated; RunOnceId: "AdminTaskOff"

[Code]
// Typelit is built without its own copy of .NET: setup downloads the .NET 10 Desktop Runtime when Windows has none.
const
  DotNetUrl = 'https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe';
  DotNetFile = 'windowsdesktop-runtime-10-win-x64.exe';

var
  DownloadPage: TDownloadWizardPage;

function DotNetInstalled: Boolean;
var
  FindRec: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*'), FindRec);
  if Result then FindClose(FindRec);
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(CustomMessage('DotNetTitle'), CustomMessage('DotNetDesc'), nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID <> wpReady) or DotNetInstalled then exit;
  DownloadPage.Clear;
  DownloadPage.Add(DotNetUrl, DotNetFile, '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      if not DownloadPage.AbortedByUser then
        SuppressibleMsgBox(FmtMessage(CustomMessage('DotNetFailed'), [GetExceptionMessage]), mbCriticalError, MB_OK, IDOK);
      Result := False;
    end;
  finally
    DownloadPage.Hide;
  end;
end;

function InstallDotNet: String;
var
  Code: Integer;
  Installer: String;
begin
  Result := '';
  Installer := ExpandConstant('{tmp}\' + DotNetFile);
  if DotNetInstalled or not FileExists(Installer) then exit;
  WizardForm.PreparingLabel.Caption := CustomMessage('DotNetInstalling');
  WizardForm.PreparingLabel.Visible := True;
  if not Exec(Installer, '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, Code) then
    Result := FmtMessage(CustomMessage('DotNetFailed'), [SysErrorMessage(Code)])
  else if (Code <> 0) and (Code <> 3010) and (Code <> 1641) then
    Result := FmtMessage(CustomMessage('DotNetFailed'), ['code ' + IntToStr(Code)])
  else if not DotNetInstalled then
    Result := FmtMessage(CustomMessage('DotNetFailed'), ['not found after install']);
end;

// Before 3.0.0 the program had its old name: remove that version quietly (its settings stay and Typelit copies them).
const
  OldUninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{7B1E3C52-4A2D-4F7E-9C3B-2F6A0D5E8B41}_is1';

procedure RemoveOldVersion;
var
  Uninstaller: String;
  Code: Integer;
begin
  if not RegQueryStringValue(HKLM, OldUninstallKey, 'UninstallString', Uninstaller) then exit;
  Uninstaller := RemoveQuotes(Uninstaller);
  if FileExists(Uninstaller) then
    Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

// Close a running Typelit (or the old version) before files are replaced.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/im {#AppExe} /f', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/im Kirilka.exe /f', '', SW_HIDE, ewWaitUntilTerminated, Code);
  RemoveOldVersion;
  Result := InstallDotNet;
end;
