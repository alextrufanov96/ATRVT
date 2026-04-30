@echo off
echo ====================================
echo Сборка плагина для Revit 2024 в VS Code
echo ====================================
echo.

REM Проверка наличия MSBuild
where msbuild >nul 2>&1
if %errorlevel% neq 0 (
    echo ОШИБКА: MSBuild не найден.
    echo Установите Visual Studio Build Tools или Visual Studio.
    echo Или используйте: "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
    pause
    exit /b 1
)

REM Восстановление пакетов NuGet
echo Восстановление пакетов NuGet...
msbuild /t:Restore ReinforcementPlugin.sln

if %errorlevel% neq 0 (
    echo ОШИБКА при восстановлении пакетов.
    pause
    exit /b 1
)

REM Сборка проекта
echo.
echo Сборка проекта...
msbuild ReinforcementPlugin.sln /p:Configuration=Debug /p:Platform="Any CPU"

if %errorlevel% neq 0 (
    echo ОШИБКА при сборке проекта.
    pause
    exit /b 1
)

echo.
echo Сборка завершена успешно!
echo Файлы находятся в папке: bin\
echo.
echo Копирование файлов в папку Revit Addins?
choice /C YN /M "Скопировать файлы в Revit Addins (Y/N)"

if errorlevel 2 goto :end
if errorlevel 1 (
    set "addinsPath=%APPDATA%\Autodesk\Revit\Addins\2024"
    if not exist "%addinsPath%" mkdir "%addinsPath%"
    copy /Y bin\ReinforcementPlugin.dll "%addinsPath%"
    copy /Y ReinforcementPlugin\Manifest.addin "%addinsPath%"
    echo Файлы скопированы в: %addinsPath%
)

:end
echo.
pause