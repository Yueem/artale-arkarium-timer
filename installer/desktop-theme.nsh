Var WizardPage
Var WizardBitmap

!macro StyleWizardButton CONTROL FOREGROUND BACKGROUND
  Push ${CONTROL}
  Call RoundWizardButton
  SetCtlColors ${CONTROL} "${FOREGROUND}" "${BACKGROUND}"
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
  SetCtlColors $HWNDPARENT "${MUI_TEXTCOLOR}" "${MUI_BGCOLOR}"
  SetCtlColors $mui.Branding.Text "DCB9B2" "${MUI_BGCOLOR}"
  SetCtlColors $mui.Branding.Background "" "${MUI_BGCOLOR}"
  !insertmacro StyleWizardButton $mui.Button.Next "231520" "FFBF9B"
  !insertmacro StyleWizardButton $mui.Button.Back "261B26" "F4E8EA"
  !insertmacro StyleWizardButton $mui.Button.Cancel "261B26" "F4E8EA"
FunctionEnd

Function RoundWizardButton
  Pop $0
  ${If} $0 == 0
    Return
  ${EndIf}
  ; Preserve the native button, including default, pressed, focus and disabled states.
  System::Call 'uxtheme::SetWindowTheme(p r0, w "", w "")'
  System::Call 'user32::GetWindowLongW(p r0, i -16) i.r1'
  IntOp $1 $1 | 0x8000 ; BS_FLAT
  System::Call 'user32::SetWindowLongW(p r0, i -16, i r1)'
  System::Call '*(i, i, i, i) p.r1'
  System::Call 'user32::GetWindowRect(p r0, p r1)'
  System::Call '*$1(i .r2, i .r3, i .r4, i .r5)'
  System::Free $1
  IntOp $4 $4 - $2
  IntOp $5 $5 - $3
  IntOp $3 $5 / 2
  System::Call 'gdi32::CreateRoundRectRgn(i 0, i 0, i r4, i r5, i r3, i r3) p.r2'
  ${If} $2 != 0
    System::Call 'user32::SetWindowRgn(p r0, p r2, i 1) i.r1'
    ${If} $1 == 0
      System::Call 'gdi32::DeleteObject(p r2)'
    ${EndIf}
  ${EndIf}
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
    SetCtlColors $mui.WelcomePage.Title "FFF0E8" "transparent"
    SetCtlColors $mui.WelcomePage.Text "E6CBC8" "transparent"
  ${EndIf}
FunctionEnd

Function SkinDirectoryPage
  StrCpy $WizardPage $mui.DirectoryPage
  Call DrawWizardBackdrop
  SetCtlColors $mui.DirectoryPage.Text "FFF0E8" "transparent"
  SetCtlColors $mui.DirectoryPage.SpaceRequired "E6CBC8" "transparent"
  SetCtlColors $mui.DirectoryPage.SpaceAvailable "E6CBC8" "transparent"
  System::Call 'uxtheme::SetWindowTheme(p $mui.DirectoryPage.DirectoryBox, w "", w "")'
  SetCtlColors $mui.DirectoryPage.DirectoryBox "FFF0E8" "transparent"
  !insertmacro StyleWizardButton $mui.DirectoryPage.BrowseButton "261B26" "F4E8EA"
  ; The path edit and browse button are native NSIS controls: show them above the frame on the first paint.
  System::Call 'user32::SetWindowPos(p $mui.DirectoryPage.Directory, p 0, i 0, i 0, i 0, i 0, i 0x53)'
  System::Call 'user32::SetWindowPos(p $mui.DirectoryPage.BrowseButton, p 0, i 0, i 0, i 0, i 0, i 0x53)'
  System::Call 'user32::RedrawWindow(p $WizardPage, p 0, p 0, i 0x585)'
FunctionEnd

Function SkinProgressPage
  StrCpy $WizardPage $mui.InstFilesPage
  Call DrawWizardBackdrop
  SetCtlColors $mui.InstFilesPage.Text "FFF0E8" "transparent"
  !insertmacro StyleWizardButton $mui.InstFilesPage.ShowLogButton "261B26" "F4E8EA"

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
    SetCtlColors $mui.FinishPage.Title "FFF0E8" "transparent"
    SetCtlColors $mui.FinishPage.Text "E6CBC8" "transparent"
    ${If} $mui.FinishPage.Run != 0
      !insertmacro PlaceWizardControl $mui.FinishPage.Run 22 113 150 14
      SetCtlColors $mui.FinishPage.Run "FFF0E8" "241822"
    ${EndIf}
    ${If} $mui.FinishPage.ShowReadme != 0
      !insertmacro PlaceWizardControl $mui.FinishPage.ShowReadme 22 134 150 14
      SetCtlColors $mui.FinishPage.ShowReadme "FFF0E8" "241822"
    ${EndIf}
  ${EndIf}
FunctionEnd
