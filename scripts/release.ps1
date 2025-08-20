# Release script for Resolution Tweak
# This script helps build and prepare releases for GitHub

param(
    [Parameter(Mandatory=$true)]
    [string]$Version,
    
    [Parameter(Mandatory=$false)]
    [string]$Configuration = "Release"
)

Write-Host "🚀 Building Resolution Tweak v$Version" -ForegroundColor Green

# Clean previous builds
Write-Host "🧹 Cleaning previous builds..." -ForegroundColor Yellow
dotnet clean ResolutionTweak/ResolutionTweak.csproj
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Clean failed" -ForegroundColor Red
    exit 1
}

# Build the project
Write-Host "🔨 Building $Configuration configuration..." -ForegroundColor Yellow
dotnet build ResolutionTweak/ResolutionTweak.csproj --configuration $Configuration
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Build failed" -ForegroundColor Red
    exit 1
}

# Create release directory
$ReleaseDir = "releases/v$Version"
if (Test-Path $ReleaseDir) {
    Remove-Item $ReleaseDir -Recurse -Force
}
New-Item -ItemType Directory -Path $ReleaseDir -Force | Out-Null

# Copy release files
Write-Host "📁 Copying release files..." -ForegroundColor Yellow
$SourceDir = "ResolutionTweak/bin/$Configuration/net6.0-windows"
Copy-Item "$SourceDir/*" $ReleaseDir -Recurse -Force

# Create ZIP archive
Write-Host "📦 Creating ZIP archive..." -ForegroundColor Yellow
$ZipPath = "releases/ResolutionTweak-v$Version.zip"
if (Test-Path $ZipPath) {
    Remove-Item $ZipPath -Force
}

# Use PowerShell's Compress-Archive
Compress-Archive -Path "$ReleaseDir/*" -DestinationPath $ZipPath -Force

# Verify the ZIP was created
if (Test-Path $ZipPath) {
    $ZipSize = (Get-Item $ZipPath).Length / 1MB
    Write-Host "✅ Release created successfully!" -ForegroundColor Green
    Write-Host "📦 ZIP file: $ZipPath" -ForegroundColor Cyan
    Write-Host "📏 Size: $([math]::Round($ZipSize, 2)) MB" -ForegroundColor Cyan
    Write-Host "📁 Release directory: $ReleaseDir" -ForegroundColor Cyan
} else {
    Write-Host "❌ Failed to create ZIP archive" -ForegroundColor Red
    exit 1
}

# Create release notes template
$ReleaseNotesPath = "releases/release-notes-v$Version.md"
$ReleaseNotes = @"
# Resolution Tweak v$Version

## 🎉 Release Notes

### ✨ New Features
- 

### 🐛 Bug Fixes
- 

### 🔧 Improvements
- 

### 📚 Documentation
- 

## 📥 Download
- **ZIP Archive**: [ResolutionTweak-v$Version.zip]($ZipPath)
- **Size**: $([math]::Round($ZipSize, 2)) MB

## 🚀 Installation
1. Download the ZIP file
2. Extract to a folder
3. Right-click `ResolutionTweak.exe` and select "Run as administrator"

## 📋 System Requirements
- Windows 10/11
- .NET 6.0 Runtime
- Administrative privileges

## 🔍 Changes Since Last Release
- 

## 🐛 Known Issues
- 

## 📞 Support
If you encounter any issues, please create an issue on GitHub with:
- Windows version
- Monitor configuration
- Error details
- Steps to reproduce

---
*Built with ❤️ for the Windows community*
"@

Set-Content -Path $ReleaseNotesPath -Value $ReleaseNotes
Write-Host "📝 Release notes template created: $ReleaseNotesPath" -ForegroundColor Cyan

Write-Host "`n🎯 Next steps:" -ForegroundColor Green
Write-Host "1. Review the release files in: $ReleaseDir" -ForegroundColor White
Write-Host "2. Edit release notes: $ReleaseNotesPath" -ForegroundColor White
Write-Host "3. Create a GitHub release with the ZIP file" -ForegroundColor White
Write-Host "4. Update CHANGELOG.md with the new version" -ForegroundColor White

Write-Host "`n✨ Release preparation complete!" -ForegroundColor Green
