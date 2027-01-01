Unicode true

!define APP_NAME "PinQuick"
!define APP_VERSION "1.5.0"
!define APP_EXE "PinQuick.App.exe"
!define APP_PUBLISHER "KTYSoft"
!define APP_ICON "src\PinQuick.App\Assets\AppIcon.ico"

!ifndef RID
  !define RID "win-x64"
!endif

!ifndef PUBLISH_DIR
  !define PUBLISH_DIR "src\PinQuick.App\bin\Release\net10.0-windows10.0.26100.0\${RID}\publish"
!endif

!include "MUI2.nsh"
!include "FileFunc.nsh"
!include "LogicLib.nsh"

; Kaldırıcının sileceği dosyalar, derleme sırasında publish klasöründen çıkarılır.
!tempfile UNINSTALL_FILES
!system 'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "installer\uninstall-files.ps1" -PublishDir "${PUBLISH_DIR}" -OutputFile "${UNINSTALL_FILES}"' = 0

Name "${APP_NAME} ${APP_VERSION}"
OutFile "Installers\PinQuickSetup-${APP_VERSION}-${RID}.exe"
InstallDir "$LOCALAPPDATA\Programs\${APP_NAME}"
InstallDirRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma

; Sessiz kurulumda yazılamayan dosya atlanmaz, kurulum başarısız sayılır.
AllowSkipFiles off

; Uygulama içinden güncelleme: "/S /UPDATE"
Var IsUpdate

; Çalışan exe yazmaya açılamaz. Kapanması için 30 sn beklenir; hâlâ açıksa kullanıcıya
; sorulur, sessiz kurulum iptal edilir.
!macro WaitForAppExit
  StrCpy $1 0
  ${DoWhile} ${FileExists} "$INSTDIR\${APP_EXE}"
    ClearErrors
    FileOpen $0 "$INSTDIR\${APP_EXE}" a
    ${IfNot} ${Errors}
      FileClose $0
      ${ExitDo}
    ${EndIf}
    IntOp $1 $1 + 1
    ${If} $1 >= 60
    ${OrIfNot} ${Silent}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "${APP_NAME} çalışıyor. Uygulamayı kapatıp yeniden deneyin.$\n${APP_NAME} is running. Close it and try again." /SD IDCANCEL IDRETRY +2
      Abort
    ${EndIf}
    Sleep 500
  ${Loop}
!macroend

!define MUI_ICON "${APP_ICON}"
!define MUI_UNICON "${APP_ICON}"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "${APP_NAME}'i şimdi çalıştır"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Turkish"
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  StrCpy $IsUpdate 0
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/UPDATE" $1
  ${IfNot} ${Errors}
    StrCpy $IsUpdate 1
  ${EndIf}
FunctionEnd

Function .onInstSuccess
  ${If} $IsUpdate == 1
    Exec '"$INSTDIR\${APP_EXE}"'
  ${EndIf}
FunctionEnd

Function .onInstFailed
  ${If} $IsUpdate == 1
    MessageBox MB_OK|MB_ICONSTOP "${APP_NAME} güncellenemedi. Kurulumu sürüm sayfasından yeniden indirip çalıştırın.$\n${APP_NAME} could not be updated. Download the installer again from the release page."
  ${EndIf}
FunctionEnd

Section "Ana dosyalar" SecMain
  SectionIn RO

  !insertmacro WaitForAppExit

  SetOutPath "$INSTDIR"
  File /r "${PUBLISH_DIR}\*"

  WriteUninstaller "$INSTDIR\Uninstall.exe"

  ; Güncellemede kullanıcının sildiği kısayollar geri getirilmez.
  ${If} $IsUpdate == 0
    CreateDirectory "$SMPROGRAMS\${APP_NAME}"
    CreateShortcut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0 "" "" "PinQuick ${APP_VERSION}"
    CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
  ${EndIf}

  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2

  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "NoRepair" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}" "EstimatedSize" $0
SectionEnd

Section "Uninstall"
  !insertmacro WaitForAppExit

  Delete "$INSTDIR\Uninstall.exe"

  Delete "$SMPROGRAMS\${APP_NAME}\*.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"
  Delete "$DESKTOP\${APP_NAME}.lnk"

  !include "${UNINSTALL_FILES}"
  !delfile "${UNINSTALL_FILES}"
  RMDir "$INSTDIR"

  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP_NAME}"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_NAME}"
SectionEnd