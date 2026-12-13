@echo off
setlocal

set SRC_BIN=%~dp0bin
set SRC_LIB=%~dp0lib
set SRC_SQL=%~dp0src\POMODORO.PPMS.Data\Migrations
set PUBLISH=%~dp0Publish

if not exist "%SRC_BIN%\POMODORO.PPMS.UI.exe" (
    echo Build output not found. Run build.bat first.
    pause
    exit /b 1
)

if not exist "%PUBLISH%" mkdir "%PUBLISH%"
if not exist "%PUBLISH%\data" mkdir "%PUBLISH%\data"
if not exist "%PUBLISH%\data\migrations" mkdir "%PUBLISH%\data\migrations"

echo Copying application files...
copy /Y "%SRC_BIN%\POMODORO.PPMS.UI.exe" "%PUBLISH%\" >nul
copy /Y "%SRC_BIN%\POMODORO.PPMS.*.dll" "%PUBLISH%\" >nul
if exist "%SRC_BIN%\POMODORO.PPMS.UI.exe.config" copy /Y "%SRC_BIN%\POMODORO.PPMS.UI.exe.config" "%PUBLISH%\" >nul

echo Copying native SQLite library...
copy /Y "%SRC_LIB%\sqlite3.dll" "%PUBLISH%\" >nul

echo Copying database migrations...
copy /Y "%SRC_SQL%\*.sql" "%PUBLISH%\data\migrations\" >nul

echo ========================================
echo  PORTABLE FOLDER READY
echo  Location: %PUBLISH%
echo ========================================
echo.
echo  Run:      %PUBLISH%\POMODORO.PPMS.UI.exe
echo  Database: %PUBLISH%\data\local_user.db (created on first run)
echo  Portable: copy the whole Publish folder to a USB drive
echo ========================================
pause
