@echo off
rem Builds dist\MD102Control.exe using the C# compiler that comes with Windows
rem (.NET Framework 4.8 is built into Windows 10 and 11). Nothing to download.
setlocal
cd /d "%~dp0"

set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%FW%\csc.exe"
if not exist "%CSC%" (
  echo Could not find csc.exe from .NET Framework 4.
  echo It is part of Windows 10/11. Turn it on in "Turn Windows features on or off" if it is missing.
  goto :fail
)

if not exist dist mkdir dist

rem ---- Remove files from older versions (unzipping over an old copy leaves them behind)
if exist "src\MainForm.cs" del /q "src\MainForm.cs"

rem ---- Close a running copy so its exe can be replaced (settings are saved, mouse settings restored)
call :isrunning
if errorlevel 1 goto :build
echo MD102 Control is running. Closing it so it can be updated...
if exist "dist\MD102Control.exe" start "" "dist\MD102Control.exe" --exit
set /a tries=0
:waitloop
call :wait 2
call :isrunning
if errorlevel 1 goto :build
set /a tries+=1
if %tries% lss 6 goto :waitloop

:askexit
echo.
echo MD102 Control is still running.
echo Right-click its icon near the clock, choose Exit, then press any key here.
pause >nul
call :isrunning
if not errorlevel 1 goto :askexit

:build
echo Building MD102Control.exe ...
"%CSC%" /nologo /noconfig /codepage:65001 /target:winexe /optimize+ /debug- /highentropyva+ /platform:anycpu ^
  /out:dist\MD102Control.exe ^
  /win32icon:assets\app.ico ^
  /win32manifest:assets\app.manifest ^
  /lib:"%FW%\WPF" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll ^
  /r:System.Xaml.dll /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll ^
  /resource:ui\Theme.xaml,MD102Control.Theme.xaml ^
  src\*.cs src\UI\*.cs
if errorlevel 1 goto :fail

echo.
echo Done: %CD%\dist\MD102Control.exe
echo Copy that one file anywhere (USB stick, Desktop...) and double-click it.
if /i not "%~1"=="nopause" pause
exit /b 0

:fail
echo.
echo Build failed.
if /i not "%~1"=="nopause" pause
exit /b 1

rem ---- helpers ------------------------------------------------------------
:isrunning
rem errorlevel 0 = running, 1 = not running
tasklist /fi "imagename eq MD102Control.exe" 2>nul | find /i "MD102Control.exe" >nul
exit /b %errorlevel%

:wait
ping -n %1 127.0.0.1 >nul
exit /b 0
