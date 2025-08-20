@echo off
echo Building Resolution Tweak Application...
echo.

REM Check if .NET 6.0 SDK is installed
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: .NET 6.0 SDK is not installed or not in PATH
    echo Please install .NET 6.0 SDK from: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo .NET SDK found. Building application...
echo.

REM Clean previous builds
if exist "ResolutionTweak\bin" rmdir /s /q "ResolutionTweak\bin"
if exist "ResolutionTweak\obj" rmdir /s /q "ResolutionTweak\obj"

REM Build the application
dotnet build ResolutionTweak\ResolutionTweak.csproj --configuration Release

if %errorlevel% equ 0 (
    echo.
    echo Build successful!
    echo.
    echo The application is located at: ResolutionTweak\bin\Release\net6.0-windows\ResolutionTweak.exe
    echo.
    echo IMPORTANT: Run the application as Administrator for full functionality.
    echo.
    pause
) else (
    echo.
    echo Build failed! Please check the error messages above.
    echo.
    pause
    exit /b 1
)
