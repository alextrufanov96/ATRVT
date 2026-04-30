# Скрипт сборки плагина для Revit 2024
# Требует установленный .NET Framework 4.8 SDK или Visual Studio

Write-Host "Сборка плагина ReinforcementPlugin для Revit 2024..." -ForegroundColor Green

# Проверка наличия dotnet CLI
if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    Write-Host "Используется dotnet CLI" -ForegroundColor Yellow
    dotnet restore "ReinforcementPlugin.sln"
    dotnet build "ReinforcementPlugin.sln" -c Release
} else {
    Write-Host "dotnet CLI не найден. Попробуйте открыть проект в Visual Studio 2022." -ForegroundColor Red
    exit 1
}

# Копирование файлов в папку Revit Addins (опционально)
$revitAddinsPath = "$env:APPDATA\Autodesk\Revit\Addins\2024"

if (Test-Path $revitAddinsPath) {
    Write-Host "Копирование файлов в $revitAddinsPath..." -ForegroundColor Yellow
    Copy-Item -Path "bin\ReinforcementPlugin.dll" -Destination $revitAddinsPath -Force
    Copy-Item -Path "ReinforcementPlugin\Manifest.addin" -Destination $revitAddinsPath -Force
    Write-Host "Файлы скопированы. Перезапустите Revit для активации плагина." -ForegroundColor Green
} else {
    Write-Host "Папка Revit Addins не найдена. Скопируйте файлы вручную." -ForegroundColor Yellow
}

Write-Host "Сборка завершена!" -ForegroundColor Green