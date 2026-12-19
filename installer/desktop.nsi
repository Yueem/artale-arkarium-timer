Unicode true
!include "MUI2.nsh"

!ifndef VERSION
  !define VERSION "2.4.20"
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
!define MUI_BGCOLOR "18111B"
!define MUI_TEXTCOLOR "FFF0E8"
!define MUI_HEADER_TRANSPARENT_TEXT
!define MUI_WELCOMEFINISHPAGE_BITMAP "art/desktop-sidebar.bmp"
!define MUI_INSTFILESPAGE_COLORS "F9E9E2 221923"
!define MUI_INSTFILESPAGE_PROGRESSBAR "smooth"
!define MUI_DIRECTORYPAGE_BGCOLOR "F8ECE8"
!define MUI_DIRECTORYPAGE_TEXTCOLOR "2A1B29"
!define MUI_CUSTOMFUNCTION_GUIINIT WizardThemeInit
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION OpenTimer
!define MUI_FINISHPAGE_RUN_TEXT "$(LaunchTimer)"
!define MUI_FINISHPAGE_SHOWREADME
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION CreateDesktopShortcut
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(DesktopShortcut)"
!define MUI_WELCOMEPAGE_TITLE "$(WelcomeTitle)"
!define MUI_WELCOMEPAGE_TEXT "$(WelcomeText)"
!define MUI_FINISHPAGE_TITLE "$(FinishTitle)"
!define MUI_FINISHPAGE_TEXT "$(FinishText)"
!define MUI_PAGE_CUSTOMFUNCTION_SHOW SkinWelcomePage
!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_CUSTOMFUNCTION_SHOW SkinDirectoryPage
!insertmacro MUI_PAGE_DIRECTORY
!define MUI_PAGE_CUSTOMFUNCTION_SHOW SkinProgressPage
!insertmacro MUI_PAGE_INSTFILES
!define MUI_PAGE_CUSTOMFUNCTION_SHOW SkinFinishPage
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "TradChinese"
!insertmacro MUI_LANGUAGE "English"

!include "desktop-theme.nsh"

LangString WelcomeTitle ${LANG_TRADCHINESE} "安裝阿卡伊農計時器"
LangString WelcomeTitle ${LANG_ENGLISH} "Install Arkarium Timer"
LangString WelcomeText ${LANG_TRADCHINESE} "選擇安裝位置後，即可在 Windows 使用招式倒數、語音提醒與置頂浮窗。"
LangString WelcomeText ${LANG_ENGLISH} "Choose where to install Arkarium Timer for Windows, with skill countdowns, voice alerts and an always-on-top overlay."
LangString FinishTitle ${LANG_TRADCHINESE} "安裝完成"
LangString FinishTitle ${LANG_ENGLISH} "Installation complete"
LangString FinishText ${LANG_TRADCHINESE} "可以從開始功能表開啟計時器。也可勾選下方選項立即啟動或建立桌面捷徑。"
LangString FinishText ${LANG_ENGLISH} "Open the timer from Start, or use the options below to launch it now or create a desktop shortcut."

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
