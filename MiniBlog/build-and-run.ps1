#!/usr/bin/env pwsh
# MiniBlog Build and Run Script
# This script will build and run the MiniBlog application

Write-Host "🚀 Starting MiniBlog Build and Run Process..." -ForegroundColor Green
Write-Host "==================================================" -ForegroundColor Yellow

# Check if dotnet is available
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "❌ Error: dotnet CLI not found. Please install .NET SDK 8.0 or later." -ForegroundColor Red
    Write-Host "   Download from: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    exit 1
}

Write-Host "✅ Detected .NET SDK:" -ForegroundColor Green
dotnet --version
Write-Host ""

# Check if we're in the right directory
if (!(Test-Path "MiniBlog.csproj")) {
    Write-Host "❌ Error: MiniBlog.csproj not found. Please run this script from the MiniBlog directory." -ForegroundColor Red
    exit 1
}

Write-Host "📦 Restoring NuGet packages..." -ForegroundColor Cyan
try {
    dotnet restore --no-cache
    if ($LASTEXITCODE -ne 0) {
        Write-Host "⚠️  Warning: Package restore had issues, but continuing..." -ForegroundColor Yellow
    } else {
        Write-Host "✅ Package restore completed successfully" -ForegroundColor Green
    }
} catch {
    Write-Host "⚠️  Warning: Package restore encountered an issue, continuing..." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "🔨 Building the project..." -ForegroundColor Cyan
try {
    dotnet build --configuration Release
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Build succeeded!" -ForegroundColor Green
    } else {
        Write-Host "❌ Build failed. Trying alternate approach..." -ForegroundColor Yellow
        Write-Host "🔄 Running with implicit build..." -ForegroundColor Green
        dotnet run --configuration Release
        exit $LASTEXITCODE
    }
} catch {
    Write-Host "❌ ERROR: Could not build the application" -ForegroundColor Red
    Write-Host "Error: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "🔧 Try running manually:" -ForegroundColor Yellow
    Write-Host "  dotnet restore" -ForegroundColor Yellow
    Write-Host "  dotnet build" -ForegroundColor Yellow
    Write-Host "  dotnet run" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "🎯 Build successful! Starting application..." -ForegroundColor Green
Write-Host "==================================================" -ForegroundColor Yellow
Write-Host "🌐 Application will be available at: http://localhost:5219" -ForegroundColor Green
Write-Host "🏠 Home Page: http://localhost:5219/" -ForegroundColor Green
Write-Host "📝 Add Post: http://localhost:5219/posts/add" -ForegroundColor Green
Write-Host "📂 Add Category: http://localhost:5219/categories/add" -ForegroundColor Green
Write-Host "==================================================" -ForegroundColor Yellow
Write-Host "Press Ctrl+C to stop the application" -ForegroundColor Yellow
Write-Host ""

# Run the application
dotnet run --configuration Release --no-build
    exit 1
}
