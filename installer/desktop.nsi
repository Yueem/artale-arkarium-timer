Unicode true
!include "MUI2.nsh"

!ifndef VERSION
  !define VERSION "2.4.11"
!endif
!define BUILD_EXE "Artale-Arkarium-Desktop.exe"
!ifdef PREVIEW
  !define APP "Artale Arkarium Desktop Preview"
  !define EXE "Artale-Arkarium-Desktop-Preview.exe"
  !define ICON "Artale-Arkarium-Desktop-Preview.ico"
  !define UNINSTALLER "Uninstall-Artale-Arkarium-Desktop-Preview.exe"
  !define REGKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArtaleArkariumDesktopPreview"
  !define DISPLAY_VERSION "${VERSION}-${PREVIEW}"
!else
  !define APP "Artale Arkarium Desktop"
  !define EXE "${BUILD_EXE}"
  !define ICON "Artale-Arkarium-Desktop.ico"
  !define UNINSTALLER "Uninstall-Artale-Arkarium-Desktop.exe"
  !define REGKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ArtaleArkariumDesktop"
  !define DISPLAY_VERSION "${VERSION}"
!endif

Name "${APP}"
BrandingText "Artale · Arkarium Timer"
OutFile "../Artale-Arkarium-Desktop-Setup-${DISPLAY_VERSION}.exe"
InstallDir "$LOCALAPPDATA\${APP}"
InstallDirRegKey HKCU "${REGKEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
VIProductVersion "${VERSION}.0"

!define MUI_ICON "../assets/arkarium-icon.ico"
!define MUI_BGCOLOR "FFF3EE"
!define MUI_TEXTCOLOR "331E2A"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "art/desktop-header.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP "art/desktop-sidebar.bmp"
!define MUI_INSTFILESPAGE_COLORS "F6E6EE 241722"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION OpenTimer
!define MUI_FINISHPAGE_RUN_TEXT "$(LaunchTimer)"
!define MUI_FINISHPAGE_SHOWREADME
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION CreateDesktopShortcut
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(DesktopShortcut)"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "TradChinese"
!insertmacro MUI_LANGUAGE "English"

LangString LaunchTimer ${LANG_TRADCHINESE} "開啟阿卡伊農桌面版"
LangString LaunchTimer ${LANG_ENGLISH} "Open the Arkarium timer"
LangString DesktopShortcut ${LANG_TRADCHINESE} "建立桌面捷徑"
LangString DesktopShortcut ${LANG_ENGLISH} "Create a desktop shortcut"
LangString ShortcutFailed ${LANG_TRADCHINESE} "無法建立桌面捷徑。仍可從開始功能表開啟計時器。"
LangString ShortcutFailed ${LANG_ENGLISH} "Could not create a desktop shortcut. You can still open the timer from the Start menu."
LangString RemoveOld ${LANG_TRADCHINESE} "請先解除安裝舊版本，再選擇新的安裝路徑。"
LangString RemoveOld ${LANG_ENGLISH} "Uninstall the existing version before choosing a new location."

LangString FrameworkRequired ${LANG_TRADCHINESE} "桌面版需要 .NET Framework 4.8 或更新版本。請先透過 Windows Update 安裝。"
LangString FrameworkRequired ${LANG_ENGLISH} "This desktop app requires .NET Framework 4.8 or later."

VIAddVersionKey /LANG=${LANG_TRADCHINESE} "ProductName" "${APP}"
VIAddVersionKey /LANG=${LANG_TRADCHINESE} "FileDescription" "${APP} 安裝程式"
VIAddVersionKey /LANG=${LANG_TRADCHINESE} "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=${LANG_TRADCHINESE} "LegalCopyright" ""
VIAddVersionKey /LANG=${LANG_ENGLISH} "ProductName" "${APP}"
VIAddVersionKey /LANG=${LANG_ENGLISH} "FileDescription" "${APP} Setup"
VIAddVersionKey /LANG=${LANG_ENGLISH} "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=${LANG_ENGLISH} "LegalCopyright" ""

Function .onInit
  ClearErrors
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} ${Errors}
  ${OrIf} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "$(FrameworkRequired)"
    Abort
  ${EndIf}
FunctionEnd

Function .onVerifyInstDir
  ReadRegStr $0 HKCU "${REGKEY}" "InstallLocation"
  ${If} $0 != ""
  ${AndIf} $0 != $INSTDIR
    IfFileExists "$0\${UNINSTALLER}" 0 allow
    Abort "$(RemoveOld)"
  ${EndIf}
  allow:
FunctionEnd

Section "Install"
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  File "/oname=${EXE}" "../desktop/bin/Release/net48/${BUILD_EXE}"
  File "/oname=${ICON}" "../assets/arkarium-icon.ico"
  WriteUninstaller "$INSTDIR\${UNINSTALLER}"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${ICON}"
  WriteRegStr HKCU "${REGKEY}" "DisplayName" "${APP}"
  WriteRegStr HKCU "${REGKEY}" "DisplayIcon" "$INSTDIR\${ICON}"
  WriteRegStr HKCU "${REGKEY}" "DisplayVersion" "${DISPLAY_VERSION}"
  WriteRegStr HKCU "${REGKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${REGKEY}" "UninstallString" '$\"$INSTDIR\${UNINSTALLER}$\"'
  WriteRegDWORD HKCU "${REGKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${REGKEY}" "NoRepair" 1
SectionEnd

Function OpenTimer
  ExecShell "open" "$INSTDIR\${EXE}"
FunctionEnd

Function CreateDesktopShortcut
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  ClearErrors
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${ICON}"
  ${If} ${Errors}
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(ShortcutFailed)"
  ${EndIf}
FunctionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$DESKTOP\${APP}.lnk"
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$INSTDIR\${EXE}"
  Delete "$INSTDIR\${ICON}"
  Delete "$INSTDIR\${UNINSTALLER}"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${REGKEY}"
SectionEnd
