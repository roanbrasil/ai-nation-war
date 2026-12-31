; makensis -DVERSAO=0.3.0 -DORIGEM=<pasta> -DSAIDA=<arquivo> windows.nsi
Unicode true
!include MUI2.nsh
Name "AI Nation WAR"
OutFile "${SAIDA}"
InstallDir "$LOCALAPPDATA\Programs\AINationWAR"
RequestExecutionLevel user
SetCompressor /SOLID lzma
!define UN "Software\Microsoft\Windows\CurrentVersion\Uninstall\AINationWAR"
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\AINationWAR.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "PortugueseBR"
Section
  SetOutPath "$INSTDIR"
  File /r "${ORIGEM}/*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\AI Nation WAR.lnk" "$INSTDIR\AINationWAR.exe"
  CreateShortcut "$DESKTOP\AI Nation WAR.lnk" "$INSTDIR\AINationWAR.exe"
  WriteRegStr HKCU "${UN}" "DisplayName" "AI Nation WAR"
  WriteRegStr HKCU "${UN}" "DisplayVersion" "${VERSAO}"
  WriteRegStr HKCU "${UN}" "Publisher" "roanbrasil"
  WriteRegStr HKCU "${UN}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd
; a pasta é fixa (sem página de escolha): por isso apagar tudo dentro dela é seguro
Section Uninstall
  RMDir /r "$INSTDIR"
  Delete "$SMPROGRAMS\AI Nation WAR.lnk"
  Delete "$DESKTOP\AI Nation WAR.lnk"
  DeleteRegKey HKCU "${UN}"
SectionEnd
