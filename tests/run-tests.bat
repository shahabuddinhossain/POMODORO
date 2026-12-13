@echo off
setlocal

set ROOT=%~dp0..
set OUT=%~dp0bin
set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe

if not exist "%OUT%" mkdir "%OUT%"
if not exist "%OUT%\data\migrations" mkdir "%OUT%\data\migrations"

if not exist "%ROOT%\bin\POMODORO.PPMS.Business.dll" (
    echo Build the application first: build.bat
    exit /b 1
)

copy /Y "%ROOT%\lib\sqlite3.dll" "%OUT%\" >nul
copy /Y "%ROOT%\bin\POMODORO.PPMS.*.dll" "%OUT%\" >nul
copy /Y "%ROOT%\bin\POMODORO.PPMS.UI.exe" "%OUT%\" >nul
copy /Y "%ROOT%\src\POMODORO.PPMS.Data\Migrations\*.sql" "%OUT%\data\migrations\" >nul

"%CSC%" /nologo /target:exe /out:"%OUT%\AuthSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0AuthSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\TaskTemplateSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0TaskTemplateSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\WeekdayScheduleSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0WeekdayScheduleSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\UnitTestRunner.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0UnitTestRunner.cs" "%ROOT%\src\POMODORO.PPMS.Tests\*.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\PomodoroPerformanceSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0PomodoroPerformanceSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\ImportExportSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0ImportExportSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\AdminPanelSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0AdminPanelSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\DashboardAndClockSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0DashboardAndClockSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\TaskHistoryAndSyncSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0TaskHistoryAndSyncSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\AllRequirementsSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Infrastructure.dll" ^
    /reference:System.dll /reference:System.Core.dll ^
    "%~dp0AllRequirementsSmokeTest.cs"
if errorlevel 1 exit /b 1

"%CSC%" /nologo /target:exe /out:"%OUT%\UiFormsSmokeTest.exe" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Core.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Data.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Business.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Security.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.Infrastructure.dll" ^
    /reference:"%ROOT%\bin\POMODORO.PPMS.UI.exe" ^
    /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
    "%~dp0UiFormsSmokeTest.cs"
if errorlevel 1 exit /b 1

"%OUT%\UnitTestRunner.exe"
if errorlevel 1 exit /b 1

"%OUT%\AuthSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\TaskTemplateSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\WeekdayScheduleSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\PomodoroPerformanceSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\ImportExportSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\AdminPanelSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\DashboardAndClockSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\TaskHistoryAndSyncSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\AllRequirementsSmokeTest.exe"
if errorlevel 1 exit /b 1

"%OUT%\UiFormsSmokeTest.exe"
exit /b %errorlevel%
