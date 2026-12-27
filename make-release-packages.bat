@echo off
setlocal

set "PROJECT_ROOT=%~dp0"
set "TRANSLATION_ROOT=%PROJECT_ROOT%..\spt-korean-translate"
set "PYTHON_EXE=%TRANSLATION_ROOT%\.venv\Scripts\python.exe"

if not exist "%PYTHON_EXE%" set "PYTHON_EXE=python"

"%PYTHON_EXE%" "%PROJECT_ROOT%tools\package_release.py" --translation-root "%TRANSLATION_ROOT%" %*
set "EXIT_CODE=%ERRORLEVEL%"

echo.
if not "%EXIT_CODE%"=="0" (
    echo Release package build failed.
    pause
    exit /b %EXIT_CODE%
)

echo The release ZIP is ready under the artifacts folder:
echo %PROJECT_ROOT%artifacts
pause
