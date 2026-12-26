; The Windows installer players download (MercenariesOfAsgardV2-win-Setup.exe). Velopack's own Setup.exe asks
; nothing and always installs to %LocalAppData%; this one asks for a folder first and then runs it with --installto.
; tools/installer/build-installer.sh builds it after vpk pack.
;
;   makensis -DVERSION=<x.y.z> -DVELOPACK_SETUP=<vpk's Setup.exe> -DICON=<.ico> -DOUTFILE=<installer.exe> installer.nsi

Unicode true
ManifestDPIAware true

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"

; a test build passes another -DAPP_ID, so it can't find or overwrite a real install
!ifndef APP_ID
    !define APP_ID "MercenariesOfAsgardV2"
!endif
!define APP_NAME "Mercenaries of Asgard v2"
; Velopack writes the install folder here (HKCU, per user)
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APP_ID}"
!define SETUP_LOG "$TEMP\${APP_ID}-setup.log"

Name "${APP_NAME}"
Caption "${APP_NAME} ${VERSION} Setup"
OutFile "${OUTFILE}"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\${APP_ID}"
BrandingText "${APP_NAME} ${VERSION}"
; Velopack's Setup.exe is compressed already
SetCompress off

!define MUI_ICON "${ICON}"
!define MUI_ABORTWARNING
!define MUI_DIRECTORYPAGE_TEXT_TOP "Choose where to install ${APP_NAME}. It goes into a folder of its own named ${APP_ID}.$\r$\n$\r$\nLater updates come through the launcher's Update button, wherever the game is installed. Your characters and settings are kept separately, in your Windows user folder."
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE DirectoryLeave
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Var Existing
Var Problem

Function .onInit
    ReadRegStr $Existing HKCU "${UNINSTALL_KEY}" "InstallLocation"
    ${IfNot} ${FileExists} "$Existing\Update.exe"
        StrCpy $Existing ""
    ${EndIf}
    ; a reinstall offers the folder it is already in (a silent run keeps the /D= folder it was given)
    ${If} $Existing != ""
    ${AndIfNot} ${Silent}
        StrCpy $INSTDIR $Existing
    ${EndIf}
FunctionEnd

; Sets $INSTDIR to the folder the game will really go in and $Problem to why it can't, or "".
Function CheckFolder
    StrCpy $Problem ""
    ; Velopack empties the folder it installs to, so the game always gets one of its own
    StrCpy $0 $INSTDIR 1 -1
    ${If} $0 == "\"
        StrCpy $INSTDIR $INSTDIR -1
    ${EndIf}
    ${GetFileName} $INSTDIR $0
    ${If} $0 != "${APP_ID}"
        StrCpy $INSTDIR "$INSTDIR\${APP_ID}"
    ${EndIf}

    ${If} $Existing != ""
    ${AndIf} $INSTDIR != $Existing
        StrCpy $Problem "${APP_NAME} is already installed in$\r$\n$Existing$\r$\n$\r$\nTo move it, uninstall it first (Windows Settings > Apps > ${APP_NAME}; your characters and settings are kept), then run this setup again. Or install to the same folder to repair it."
        Return
    ${EndIf}

    ; installing for one user can't write where Windows wants administrator rights
    ${ForEach} $1 0 2 + 1
        ${If} $1 == 0
            StrCpy $2 $PROGRAMFILES32
        ${ElseIf} $1 == 1
            StrCpy $2 $PROGRAMFILES64
        ${Else}
            StrCpy $2 $WINDIR
        ${EndIf}
        StrLen $3 $2
        StrCpy $4 $INSTDIR $3
        StrCpy $5 $INSTDIR 1 $3
        ${If} $4 == $2
        ${AndIf} $5 == "\"
            StrCpy $Problem "$2 needs administrator rights, so the game can't be installed there.$\r$\n$\r$\nChoose another folder, for example on another drive or in C:\Games."
            Return
        ${EndIf}
    ${Next}

    ${If} ${FileExists} "$INSTDIR\*.*"
    ${AndIfNot} ${FileExists} "$INSTDIR\Update.exe"
        FindFirst $1 $2 "$INSTDIR\*.*"
        ${DoWhile} $2 != ""
            ${If} $2 != "."
            ${AndIf} $2 != ".."
                StrCpy $Problem "$INSTDIR already has other files in it, and setup would delete them.$\r$\n$\r$\nChoose an empty folder or a new one."
                ${Break}
            ${EndIf}
            FindNext $1 $2
        ${Loop}
        FindClose $1
    ${EndIf}
FunctionEnd

Function DirectoryLeave
    Call CheckFolder
    ${If} $Problem != ""
        MessageBox MB_OK|MB_ICONEXCLAMATION $Problem
        Abort
    ${EndIf}
FunctionEnd

Section
    Call CheckFolder
    ${If} $Problem != ""
        DetailPrint $Problem
        SetErrorLevel 2
        Abort
    ${EndIf}
    DetailPrint "Installing to $INSTDIR"

    InitPluginsDir
    File "/oname=$PLUGINSDIR\velopack-setup.exe" "${VELOPACK_SETUP}"
    ${If} ${Silent}
        StrCpy $1 "--silent "
    ${Else}
        StrCpy $1 ""
    ${EndIf}
    ExecWait '"$PLUGINSDIR\velopack-setup.exe" $1--installto "$INSTDIR" --log "${SETUP_LOG}"' $0
    ${If} $0 != 0
        DetailPrint "Setup stopped (code $0). Its log: ${SETUP_LOG}"
        ${IfNot} ${Silent}
            MessageBox MB_OK|MB_ICONSTOP "Setup didn't finish (code $0).$\r$\n$\r$\nIts log is in ${SETUP_LOG}"
        ${EndIf}
        SetErrorLevel 1
        Abort
    ${EndIf}
    SetAutoClose true
SectionEnd
