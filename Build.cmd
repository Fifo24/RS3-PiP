@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist dist mkdir dist
"%compiler%" /nologo /target:winexe /win32icon:RS3PiP.ico /platform:x64 /optimize+ /out:dist\RS3PiP.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll RS3PiP.cs RegionPicker.cs Indicators.cs Placement.cs
if errorlevel 1 goto failed
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $hash=(Get-FileHash -Algorithm SHA256 -LiteralPath 'dist\RS3PiP.exe').Hash; Set-Content -Encoding Ascii -Path 'dist\SHA256.txt' -Value ($hash+'  RS3PiP.exe')"
if errorlevel 1 goto failed
echo Built dist\RS3PiP.exe and dist\SHA256.txt
popd
exit /b 0
:failed
echo Build failed. Do not publish previous output.
popd
exit /b 1
