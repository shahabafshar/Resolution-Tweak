@echo off
echo Resolution Tweak Launcher
echo ========================
echo.

REM Check if application exists
if not exist "ResolutionTweak\bin\Release\net6.0-windows\ResolutionTweak.exe" (
    echo ERROR: Application not found!
    echo Please build the application first using build.bat or build.ps1
    echo.
    pause
    exit /b 1
)

echo Application found. Launching with administrative privileges...
echo.

REM Launch the application with admin rights
powershell -Command "Start-Process 'ResolutionTweak\bin\Release\net6.0-windows\ResolutionTweak.exe' -Verb RunAs"

if %errorlevel% equ 0 (
    echo Application launched successfully!
) else (
    echo Failed to launch application. Please try running manually as Administrator.
)

echo.
pause
