Unicode true
RequestExecutionLevel user
ManifestSupportedOS all
ManifestDPIAware true

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "Sections.nsh"
!include "WinVer.nsh"
!include "x64.nsh"
!include "WordFunc.nsh"

!ifndef APP_VERSION
  !error "Supply APP_VERSION from the Aetheria project."
!endif
!ifndef APP_FILE_VERSION
  !error "Supply APP_FILE_VERSION from the Aetheria project."
!endif
!ifndef APP_DIR
  !error "Supply APP_DIR containing the self-contained Windows x64 publish output."
!endif
!ifndef OUTPUT_FILE
  !error "Supply OUTPUT_FILE for the generated setup executable."
!endif

!define PRODUCT_NAME "Aetheria: The Eightfold Path"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Aetheria"
!define GAME_MUTEX "Local\Aetheria.EightfoldPath"
Var SetupMutex

Name "${PRODUCT_NAME}"
Caption "Aetheria Setup"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\Aetheria"
BrandingText "Aetheria - The Eightfold Path"
SetCompressor /SOLID lzma
SetCompressorDictSize 32
CRCCheck on
AllowSkipFiles off
ShowInstDetails show
ShowUninstDetails show

VIProductVersion "${APP_FILE_VERSION}"
VIAddVersionKey /LANG=1033 "ProductName" "${PRODUCT_NAME}"
VIAddVersionKey /LANG=1033 "ProductVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=1033 "FileVersion" "${APP_FILE_VERSION}"
VIAddVersionKey /LANG=1033 "CompanyName" "Aetheria"
VIAddVersionKey /LANG=1033 "FileDescription" "Aetheria Windows Setup"
VIAddVersionKey /LANG=1033 "LegalCopyright" ""

!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Welcome to Aetheria"
!define MUI_WELCOMEPAGE_TEXT "Explore the Verdant Reach and walk the Eightfold Path.$\r$\n$\r$\nSetup installs Aetheria for your Windows account. No administrator access, browser, or separate .NET installation is needed.$\r$\n$\r$\nClose Aetheria before continuing. Existing saved journeys will be kept."
!define MUI_COMPONENTSPAGE_TEXT_TOP "The game and Start menu shortcuts are required. A desktop shortcut is optional."
!define MUI_FINISHPAGE_TITLE "Aetheria is ready"
!define MUI_FINISHPAGE_TEXT "Aetheria has been installed for your Windows account.$\r$\n$\r$\nYour journey is saved separately from the program and will be preserved during updates and uninstalling."
!define MUI_FINISHPAGE_RUN "$INSTDIR\Aetheria.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Begin your journey"
!define MUI_UNCONFIRMPAGE_TEXT_TOP "Aetheria will be removed from this Windows account. Your saved journeys and exported backups will NOT be deleted."
!define MUI_UNFINISHPAGE_TEXT "Aetheria has been removed.$\r$\n$\r$\nYour saved journeys remain in:$\r$\n$LOCALAPPDATA\Aetheria\saves"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "English"

!macro RequireClosedGame
  CheckGame:
    System::Call 'kernel32::OpenMutexW(i 0x00100000, i 0, w "${GAME_MUTEX}") p .r0'
    ${If} $0 != 0
      System::Call 'kernel32::CloseHandle(p r0)'
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Aetheria is running. Close the game so its files can be updated or removed safely, then choose Retry." /SD IDCANCEL IDRETRY CheckGame
      SetErrorLevel 1
      Abort
    ${EndIf}
!macroend

!macro LockSetup
  System::Call 'kernel32::CreateMutexW(p 0, i 0, w "Local\Aetheria.Setup") p .r0 ?e'
  Pop $1
  ${If} $0 == 0
  ${OrIf} $1 == 183
    ${If} $0 != 0
      System::Call 'kernel32::CloseHandle(p r0)'
    ${EndIf}
    MessageBox MB_OK|MB_ICONSTOP "Another Aetheria setup or uninstaller is already running, or Setup could not acquire its installation lock. Close it before trying again." /SD IDOK
    SetErrorLevel 1618
    Abort
  ${EndIf}
  StrCpy $SetupMutex $0
!macroend

Section "Aetheria game and Start menu shortcuts" SEC_GAME
  SectionIn RO
  !insertmacro RequireClosedGame
  SetShellVarContext current
  SetRegView 64
  SetOutPath "$INSTDIR"
  SetOverwrite on
  ClearErrors
  File "${APP_DIR}/Aetheria.exe"
  File /oname=README.md "../README.md"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\Aetheria"
  CreateShortcut "$SMPROGRAMS\Aetheria\Aetheria.lnk" "$INSTDIR\Aetheria.exe"
  CreateShortcut "$SMPROGRAMS\Aetheria\Uninstall Aetheria.lnk" "$INSTDIR\Uninstall.exe"
  IfErrors InstallFailed

  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${PRODUCT_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "Aetheria"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\Aetheria.exe,0"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
  FileOpen $0 "$INSTDIR\Aetheria.exe" r
  IfErrors InstallFailed
  FileSeek $0 0 END $1
  FileClose $0
  IntOp $1 $1 / 1024
  IntOp $1 $1 + 256
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" $1
  IfErrors InstallFailed
  Goto InstallFinished

  InstallFailed:
    MessageBox MB_OK|MB_ICONSTOP "Setup could not install all program files, shortcuts, or Windows app registration. Check the folder permissions and run Setup again." /SD IDOK
    SetErrorLevel 1
    Abort
  InstallFinished:
SectionEnd

Section /o "Desktop shortcut" SEC_DESKTOP
  ClearErrors
  CreateShortcut "$DESKTOP\Aetheria.lnk" "$INSTDIR\Aetheria.exe"
  ${If} ${Errors}
    MessageBox MB_OK|MB_ICONSTOP "The desktop shortcut could not be created. The game is installed and can be launched from the Start menu." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
SectionEnd

Section "-Finish shortcuts"
  ${IfNot} ${SectionIsSelected} ${SEC_DESKTOP}
    Delete "$DESKTOP\Aetheria.lnk"
  ${EndIf}
SectionEnd

Function .onInit
  SetShellVarContext current
  SetRegView 64
  !insertmacro LockSetup
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "Aetheria requires a 64-bit version of Windows." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  ${IfNot} ${AtLeastWin10}
  ${OrIfNot} ${AtLeastBuild} 19045
    MessageBox MB_OK|MB_ICONSTOP "Aetheria requires Windows 10 version 22H2 or a newer Windows version." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  ReadRegStr $0 HKCU "${UNINSTALL_KEY}" "DisplayVersion"
  ${If} $0 != ""
    ${VersionCompare} $0 "${APP_VERSION}" $1
    ${If} $1 == 1
      MessageBox MB_OK|MB_ICONSTOP "A newer version of Aetheria is already installed. This older setup will not replace it." /SD IDOK
      SetErrorLevel 1
      Abort
    ${EndIf}
  ${EndIf}
  ${If} ${FileExists} "$DESKTOP\Aetheria.lnk"
    !insertmacro SelectSection ${SEC_DESKTOP}
  ${EndIf}
  !insertmacro RequireClosedGame
FunctionEnd

Function un.onInit
  SetShellVarContext current
  SetRegView 64
  !insertmacro LockSetup
  !insertmacro RequireClosedGame
FunctionEnd

Section "Uninstall"
  !insertmacro RequireClosedGame
  SetShellVarContext current
  SetRegView 64
  SetOutPath "$TEMP"
  ClearErrors
  Delete "$INSTDIR\Aetheria.exe"
  Delete "$INSTDIR\README.md"
  Delete "$DESKTOP\Aetheria.lnk"
  Delete "$SMPROGRAMS\Aetheria\Aetheria.lnk"
  Delete "$SMPROGRAMS\Aetheria\Uninstall Aetheria.lnk"
  ${If} ${Errors}
    MessageBox MB_OK|MB_ICONSTOP "Some program files or shortcuts could not be removed. Close any application using them, then run the uninstaller again. Your saved journeys have not been touched." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  ClearErrors
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  ${If} ${Errors}
    MessageBox MB_OK|MB_ICONSTOP "The program was removed, but Windows app registration could not be removed. Your saved journeys have not been touched." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  ClearErrors
  Delete "$INSTDIR\Uninstall.exe"
  ${If} ${Errors}
    MessageBox MB_OK|MB_ICONSTOP "The game has been removed, but the uninstaller could not remove its own file. Your saved journeys have not been touched." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  RMDir "$SMPROGRAMS\Aetheria"
  RMDir "$INSTDIR"
SectionEnd
