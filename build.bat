@echo off
setlocal enabledelayedexpansion

echo ========================================
echo  POMODORO PPMS - Manual Build (csc.exe)
echo ========================================

set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
set SRC=D:\MyPomodoro\src
set OUT=D:\MyPomodoro\bin

if not exist "%OUT%" mkdir "%OUT%"

echo [1/6] Compiling Core...
"%CSC%" /target:library /out:"%OUT%\POMODORO.PPMS.Core.dll" /reference:System.dll /reference:System.Core.dll /reference:System.Data.dll /recurse:"%SRC%\POMODORO.PPMS.Core\*.cs"
if errorlevel 1 goto error

echo [2/6] Compiling Data...
"%CSC%" /target:library /out:"%OUT%\POMODORO.PPMS.Data.dll" /reference:"%OUT%\POMODORO.PPMS.Core.dll" /reference:System.dll /reference:System.Core.dll /reference:System.Data.dll /reference:System.Transactions.dll /reference:System.Configuration.dll /recurse:"%SRC%\POMODORO.PPMS.Data\*.cs"
if errorlevel 1 goto error

echo [3/6] Compiling Security...
"%CSC%" /target:library /out:"%OUT%\POMODORO.PPMS.Security.dll" /reference:"%OUT%\POMODORO.PPMS.Core.dll" /reference:System.dll /reference:System.Core.dll /reference:System.Security.dll /recurse:"%SRC%\POMODORO.PPMS.Security\*.cs"
if errorlevel 1 goto error

echo [4/6] Compiling Business...
"%CSC%" /target:library /out:"%OUT%\POMODORO.PPMS.Business.dll" /reference:"%OUT%\POMODORO.PPMS.Core.dll" /reference:"%OUT%\POMODORO.PPMS.Data.dll" /reference:"%OUT%\POMODORO.PPMS.Security.dll" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll /recurse:"%SRC%\POMODORO.PPMS.Business\*.cs"
if errorlevel 1 goto error

echo [5/6] Compiling Infrastructure...
"%CSC%" /target:library /out:"%OUT%\POMODORO.PPMS.Infrastructure.dll" /reference:"%OUT%\POMODORO.PPMS.Core.dll" /reference:System.dll /reference:System.Core.dll /reference:System.Configuration.dll /recurse:"%SRC%\POMODORO.PPMS.Infrastructure\*.cs"
if errorlevel 1 goto error

echo [6/6] Compiling UI (Windows Forms)...
"%CSC%" /target:winexe /out:"%OUT%\POMODORO.PPMS.UI.exe" /reference:"%OUT%\POMODORO.PPMS.Core.dll" /reference:"%OUT%\POMODORO.PPMS.Data.dll" /reference:"%OUT%\POMODORO.PPMS.Business.dll" /reference:"%OUT%\POMODORO.PPMS.Security.dll" /reference:"%OUT%\POMODORO.PPMS.Infrastructure.dll" /reference:System.dll /reference:System.Core.dll /reference:System.Data.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Configuration.dll /recurse:"%SRC%\POMODORO.PPMS.UI\*.cs"
if errorlevel 1 goto error

echo [7/7] Preparing runtime files...
if not exist "%OUT%\data\migrations" mkdir "%OUT%\data\migrations"
copy /Y "%SRC%\POMODORO.PPMS.Data\Migrations\*.sql" "%OUT%\data\migrations\" >nul
copy /Y "D:\MyPomodoro\lib\sqlite3.dll" "%OUT%\" >nul
if exist "%SRC%\POMODORO.PPMS.UI\app.config" copy /Y "%SRC%\POMODORO.PPMS.UI\app.config" "%OUT%\POMODORO.PPMS.UI.exe.config" >nul

echo ========================================
echo  BUILD SUCCESSFUL!
echo  Output: %OUT%\POMODORO.PPMS.UI.exe
echo ========================================
goto end

:error
echo ========================================
echo  BUILD FAILED!
echo ========================================
pause
exit /b 1

:end
pause
echo Done.
