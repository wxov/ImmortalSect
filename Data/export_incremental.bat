@echo off
chcp 65001 >nul
set "PYTHONUTF8=1"
setlocal
cd /d "%~dp0Excel"

set "PY=python"
python --version >nul 2>nul
if not errorlevel 1 goto :check_deps

set "PY=py -3"
py -3 --version >nul 2>nul
if not errorlevel 1 goto :check_deps

echo.
echo [ERROR] Python not found. Install Python 3 and add it to PATH.
pause
exit /b 1

:check_deps
%PY% -c "import openpyxl" >nul 2>nul
if not errorlevel 1 goto :run
echo.
echo [SETUP] Dependency 'openpyxl' missing, installing ...
%PY% -m pip install openpyxl
if errorlevel 1 (
    echo.
    echo [ERROR] Failed to install openpyxl. Run manually: %PY% -m pip install openpyxl
    pause
    exit /b 1
)

:run
echo ===== Incremental Export =====
%PY% export_incremental.py
if errorlevel 1 (
    echo.
    echo [ERROR] Export failed. See message above.
    pause
    exit /b 1
)
echo.
echo [DONE] Incremental export completed.
echo Output: Data\Config\ and Assets\Scripts\Gen\Config\
pause
endlocal
