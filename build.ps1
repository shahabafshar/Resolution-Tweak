# Resolution Tweak Build Script
# Run this script in PowerShell to build the application

Write-Host "Building Resolution Tweak Application..." -ForegroundColor Green
Write-Host ""

# Check if .NET 6.0 SDK is installed
try {
    $dotnetVersion = dotnet --version
    Write-Host ".NET SDK found: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "ERROR: .NET 6.0 SDK is not installed or not in PATH" -ForegroundColor Red
    Write-Host "Please install .NET 6.0 SDK from: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host ""

# Clean previous builds
if (Test-Path "ResolutionTweak\bin") {
    Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
    Remove-Item "ResolutionTweak\bin" -Recurse -Force
}
if (Test-Path "ResolutionTweak\obj") {
    Remove-Item "ResolutionTweak\obj" -Recurse -Force
}

Write-Host "Building application..." -ForegroundColor Yellow
Write-Host ""

# Build the application
try {
    dotnet build ResolutionTweak\ResolutionTweak.csproj --configuration Release
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "Build successful!" -ForegroundColor Green
        Write-Host ""
        Write-Host "The application is located at:" -ForegroundColor White
        Write-Host "ResolutionTweak\bin\Release\net6.0-windows\ResolutionTweak.exe" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "IMPORTANT: Run the application as Administrator for full functionality." -ForegroundColor Yellow
        Write-Host ""
        
        # Ask if user wants to run the application
        $runApp = Read-Host "Would you like to run the application now? (y/n)"
        if ($runApp -eq "y" -or $runApp -eq "Y") {
            Write-Host "Launching application..." -ForegroundColor Green
            Start-Process "ResolutionTweak\bin\Release\net6.0-windows\ResolutionTweak.exe" -Verb RunAs
        }
    } else {
        Write-Host ""
        Write-Host "Build failed! Please check the error messages above." -ForegroundColor Red
        Write-Host ""
    }
} catch {
    Write-Host ""
    Write-Host "Build failed with exception: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

Read-Host "Press Enter to exit"
