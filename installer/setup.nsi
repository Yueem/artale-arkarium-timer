Unicode true
!include "MUI2.nsh"

!ifndef VERSION
  !define VERSION "1.0.1"
!endif
!define APP "Artale Arkarium Timer"
!define HTML "Artale-Arkarium-Timer.html"
!define ICON "Artale-Arkarium-Timer.ico"
!define REGKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArtaleArkariumTimer"

Name "${APP}"
OutFile "../Artale-Arkarium-Timer-Setup-${VERSION}.exe"
InstallDir "$LOCALAPPDATA\${APP}"
InstallDirRegKey HKCU "${REGKEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
VIProductVersion "${VERSION}.0"

!define MUI_ICON "../assets/arkarium-icon.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION OpenTimer
!define MUI_FINISHPAGE_RUN_TEXT "$(LaunchTimer)"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "TradChinese"
!insertmacro MUI_LANGUAGE "English"

LangString LaunchTimer ${LANG_TRADCHINESE} "開啟阿卡伊農計時器"
LangString LaunchTimer ${LANG_ENGLISH} "Open the Arkarium timer"
LangString RemoveOld ${LANG_TRADCHINESE} "請先解除安裝舊版本，再選擇新的安裝路徑。"
LangString RemoveOld ${LANG_ENGLISH} "Uninstall the existing version before choosing a new location."

VIAddVersionKey /LANG=${LANG_TRADCHINESE} "ProductName" "${APP}"
VIAddVersionKey /LANG=${LANG_TRADCHINESE} "FileDescription" "${APP} 安裝程式"
VIAddVersionKey /LANG=${LANG_TRADCHINESE} "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=${LANG_TRADCHINESE} "LegalCopyright" ""
VIAddVersionKey /LANG=${LANG_ENGLISH} "ProductName" "${APP}"
VIAddVersionKey /LANG=${LANG_ENGLISH} "FileDescription" "${APP} Setup"
VIAddVersionKey /LANG=${LANG_ENGLISH} "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=${LANG_ENGLISH} "LegalCopyright" ""

Function .onVerifyInstDir
  ReadRegStr $0 HKCU "${REGKEY}" "InstallLocation"
  ${If} $0 != ""
  ${AndIf} $0 != $INSTDIR
    IfFileExists "$0\Uninstall-Artale-Arkarium-Timer.exe" 0 allow
    Abort "$(RemoveOld)"
  ${EndIf}
  allow:
FunctionEnd

Section "Install"
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  File "/oname=${HTML}" "../index.html"
  File "/oname=${ICON}" "../assets/arkarium-icon.ico"
  WriteUninstaller "$INSTDIR\Uninstall-Artale-Arkarium-Timer.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${HTML}" "" "$INSTDIR\${ICON}"
  WriteRegStr HKCU "${REGKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${REGKEY}" "DisplayIcon" "$INSTDIR\${ICON}"
  WriteRegStr HKCU "${REGKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${REGKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${REGKEY}" "UninstallString" '$\"$INSTDIR\Uninstall-Artale-Arkarium-Timer.exe$\"'
  WriteRegDWORD HKCU "${REGKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${REGKEY}" "NoRepair" 1
SectionEnd

Function OpenTimer
  ExecShell "open" "$INSTDIR\${HTML}"
FunctionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$INSTDIR\${HTML}"
  Delete "$INSTDIR\${ICON}"
  Delete "$INSTDIR\Uninstall-Artale-Arkarium-Timer.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${REGKEY}"
SectionEnd
