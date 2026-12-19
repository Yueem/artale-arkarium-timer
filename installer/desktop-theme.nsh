Var WizardPage
Var WizardBitmap
Var WizardThemeLibrary
Var WizardStyleButtonProc
Var WizardRemoveThemeProc

!macro StyleWizardButton CONTROL ROLE
  ${If} $WizardStyleButtonProc != 0
    System::Call '::$WizardStyleButtonProc(p ${CONTROL}, i ${ROLE}) i .r0 ?c'
  ${EndIf}
!macroend

!macro PlaceWizardControl CONTROL X Y WIDTH HEIGHT
  System::Call '*(i ${X}, i ${Y}, i ${WIDTH}, i ${HEIGHT}) p.r0'
  System::Call 'user32::MapDialogRect(p $WizardPage, p r0)'
  System::Call '*$0(i .r1, i .r2, i .r3, i .r4)'
  System::Free $0
  System::Call 'user32::SetWindowPos(p ${CONTROL}, p 0, i r1, i r2, i r3, i r4, i 0x14)'
!macroend

Function WizardThemeInit
  StrCpy $WizardBitmap 0
  InitPluginsDir
  File "/oname=$PLUGINSDIR\desktop-wizard-theme.dll" "art/desktop-wizard-theme.dll"
  ; Keep the native subclass code loaded until the themed controls are removed.
  System::Call 'kernel32::LoadLibraryW(w "$PLUGINSDIR\desktop-wizard-theme.dll") p.s'
  Pop $WizardThemeLibrary
  StrCpy $WizardStyleButtonProc 0
  StrCpy $WizardRemoveThemeProc 0
  ${If} $WizardThemeLibrary != 0
    System::Call 'kernel32::GetProcAddress(p $WizardThemeLibrary, m "StyleInstallerButton") p.s'
    Pop $WizardStyleButtonProc
    System::Call 'kernel32::GetProcAddress(p $WizardThemeLibrary, m "RemoveInstallerTheme") p.s'
    Pop $WizardRemoveThemeProc
  ${EndIf}
  SetCtlColors $HWNDPARENT "${MUI_TEXTCOLOR}" "${MUI_BGCOLOR}"
  SetCtlColors $mui.Header.Text "FFF0E8" "${MUI_BGCOLOR}"
  SetCtlColors $mui.Header.SubText "E6CBC8" "${MUI_BGCOLOR}"
  SetCtlColors $mui.Branding.Text "DCB9B2" "${MUI_BGCOLOR}"
  SetCtlColors $mui.Branding.Background "" "${MUI_BGCOLOR}"
  !insertmacro StyleWizardButton $mui.Button.Next 1
  !insertmacro StyleWizardButton $mui.Button.Back 0
  !insertmacro StyleWizardButton $mui.Button.Cancel 0
FunctionEnd

Function DrawWizardBackdrop
  ${If} $WizardBitmap != 0
    System::Call 'gdi32::DeleteObject(p $WizardBitmap)'
    StrCpy $WizardBitmap 0
  ${EndIf}
  InitPluginsDir
  IfFileExists "$PLUGINSDIR\desktop-wallpaper.bmp" loaded
  File "/oname=$PLUGINSDIR\desktop-wallpaper.bmp" "art/desktop-wallpaper.bmp"
  loaded:
  SetCtlColors $WizardPage "${MUI_TEXTCOLOR}" "${MUI_BGCOLOR}"
  System::Call '*(i, i, i, i) p.r0'
  System::Call 'user32::GetClientRect(p $WizardPage, p r0)'
  System::Call '*$0(i, i, i .r3, i .r4)'
  System::Free $0
  ; Load an HBITMAP at the visible page size so its edges reach each corner at any DPI.
  System::Call 'user32::LoadImageW(p 0, w "$PLUGINSDIR\desktop-wallpaper.bmp", i 0, i r3, i r4, i 0x10) p.s'
  Pop $WizardBitmap
  ${If} $WizardBitmap != 0
    ; Keep the bitmap hidden until it is behind the controls. Clip its painting at sibling HWNDs.
    System::Call 'user32::CreateWindowExW(i 0, w "STATIC", w "", i 0x4400020E, i 0, i 0, i r3, i r4, p $WizardPage, p 0, p 0, p 0) p.r2'
    ${If} $2 != 0
      SendMessage $2 ${STM_SETIMAGE} 0 $WizardBitmap
      System::Call 'user32::SetWindowPos(p r2, p 1, i 0, i 0, i 0, i 0, i 0x53)'
    ${Else}
      System::Call 'gdi32::DeleteObject(p $WizardBitmap)'
      StrCpy $WizardBitmap 0
    ${EndIf}
  ${EndIf}
FunctionEnd

Function .onGUIEnd
  ${If} $WizardThemeLibrary != 0
    ${If} $WizardRemoveThemeProc != 0
      System::Call '::$WizardRemoveThemeProc(p $HWNDPARENT) v ?c'
    ${EndIf}
    System::Call 'kernel32::FreeLibrary(p $WizardThemeLibrary)'
  ${EndIf}
  ${If} $WizardBitmap != 0
    System::Call 'gdi32::DeleteObject(p $WizardBitmap)'
  ${EndIf}
FunctionEnd

Function SkinWelcomePage
  StrCpy $WizardPage $mui.WelcomePage
  Call DrawWizardBackdrop
  ${If} $WizardBitmap != 0
    ShowWindow $mui.WelcomePage.Image ${SW_HIDE}
    !insertmacro PlaceWizardControl $mui.WelcomePage.Title 20 42 175 28
    !insertmacro PlaceWizardControl $mui.WelcomePage.Text 22 77 149 74
    SetCtlColors $mui.WelcomePage.Title "FFF0E8" "${MUI_BGCOLOR}"
    SetCtlColors $mui.WelcomePage.Text "ECD6D1" "${MUI_BGCOLOR}"
  ${EndIf}
FunctionEnd

Function SkinDirectoryPage
  StrCpy $WizardPage $mui.DirectoryPage
  Call DrawWizardBackdrop
  SetCtlColors $mui.DirectoryPage.Text "FFF0E8" "${MUI_BGCOLOR}"
  SetCtlColors $mui.DirectoryPage.SpaceRequired "ECD6D1" "${MUI_BGCOLOR}"
  SetCtlColors $mui.DirectoryPage.SpaceAvailable "ECD6D1" "${MUI_BGCOLOR}"
  SetCtlColors $mui.DirectoryPage.Directory "2A1B29" "FFF2EA"
  ShowWindow $mui.DirectoryPage.DirectoryBox ${SW_HIDE}
  !insertmacro StyleWizardButton $mui.DirectoryPage.BrowseButton 0
  ; The path edit and browse button are native NSIS controls: show them above the frame on the first paint.
  System::Call 'user32::SetWindowPos(p $mui.DirectoryPage.Directory, p 0, i 0, i 0, i 0, i 0, i 0x53)'
  System::Call 'user32::SetWindowPos(p $mui.DirectoryPage.BrowseButton, p 0, i 0, i 0, i 0, i 0, i 0x53)'
  System::Call 'user32::RedrawWindow(p $WizardPage, p 0, p 0, i 0x585)'
FunctionEnd

Function SkinProgressPage
  StrCpy $WizardPage $mui.InstFilesPage
  Call DrawWizardBackdrop
  SetCtlColors $mui.InstFilesPage.Text "FFF0E8" "${MUI_BGCOLOR}"
  !insertmacro StyleWizardButton $mui.InstFilesPage.ShowLogButton 0

  ; Keep the NSIS progress control linked to actual install progress and skin its native track.
  System::Call 'uxtheme::SetWindowTheme(p $mui.InstFilesPage.ProgressBar, w "", w "")'
  SendMessage $mui.InstFilesPage.ProgressBar ${PBM_SETBKCOLOR} 0 0x473043
  SendMessage $mui.InstFilesPage.ProgressBar ${PBM_SETBARCOLOR} 0 0x6DAAFF
  System::Call '*(i, i, i, i) p.r0'
  System::Call 'user32::GetWindowRect(p $mui.InstFilesPage.ProgressBar, p r0)'
  System::Call '*$0(i .r1, i .r2, i .r3, i .r4)'
  System::Free $0
  IntOp $3 $3 - $1
  IntOp $4 $4 - $2
  IntOp $1 $4 / 2
  System::Call 'gdi32::CreateRoundRectRgn(i 0, i 0, i r3, i r4, i r1, i r1) p.r2'
  ${If} $2 != 0
    System::Call 'user32::SetWindowRgn(p $mui.InstFilesPage.ProgressBar, p r2, i 1) i.r0'
    ${If} $0 == 0
      System::Call 'gdi32::DeleteObject(p r2)'
    ${EndIf}
  ${EndIf}
FunctionEnd

Function SkinFinishPage
  StrCpy $WizardPage $mui.FinishPage
  Call DrawWizardBackdrop
  ${If} $WizardBitmap != 0
    ShowWindow $mui.FinishPage.Image ${SW_HIDE}
    !insertmacro PlaceWizardControl $mui.FinishPage.Title 20 30 170 25
    !insertmacro PlaceWizardControl $mui.FinishPage.Text 22 61 149 45
    SetCtlColors $mui.FinishPage.Title "FFF0E8" "${MUI_BGCOLOR}"
    SetCtlColors $mui.FinishPage.Text "ECD6D1" "${MUI_BGCOLOR}"
    ${If} $mui.FinishPage.Run != 0
      !insertmacro PlaceWizardControl $mui.FinishPage.Run 22 113 150 14
      SetCtlColors $mui.FinishPage.Run "FFF0E8" "241822"
      !insertmacro StyleWizardButton $mui.FinishPage.Run 2
    ${EndIf}
    ${If} $mui.FinishPage.ShowReadme != 0
      !insertmacro PlaceWizardControl $mui.FinishPage.ShowReadme 22 134 150 14
      SetCtlColors $mui.FinishPage.ShowReadme "FFF0E8" "241822"
      !insertmacro StyleWizardButton $mui.FinishPage.ShowReadme 2
    ${EndIf}
  ${EndIf}
FunctionEnd
