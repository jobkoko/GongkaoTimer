@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
    echo.
    echo 编译失败，请检查上方错误信息。
    pause
    exit /b 1
)
echo.
echo 编译完成！可直接双击 build\公考计时器.exe 运行。
pause
