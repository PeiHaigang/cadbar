@echo off
echo ========================================
echo    海跃DocBar 重新加载脚本
echo ========================================
echo.

echo [1/6] 检查 AutoCAD 进程...
tasklist /FI "IMAGENAME eq acad.exe" 2>NUL | find /I /N "acad.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo    ❌ AutoCAD 仍在运行中！
    echo    请完全关闭 AutoCAD 2010 后再运行此脚本。
    echo.
    pause
    exit /b 1
)
echo    ✅ AutoCAD 已关闭
echo.

echo [2/6] 清除旧日志...
if exist "%LOCALAPPDATA%\海跃DocBar\hydocbar.log" (
    del "%LOCALAPPDATA%\海跃DocBar\hydocbar.log" /f /q
    echo    ✅ 已删除旧日志
) else (
    echo    ⚠️  旧日志不存在
)
echo.

echo [3/6] 清除 AutoCAD 插件缓存...
if exist "C:\Program Files\AutoCAD 2010\hydocbar.dll" (
    del "C:\Program Files\AutoCAD 2010\hydocbar.dll" /f /q
    echo    ✅ 已清除 AutoCAD 目录中的旧插件
)
if exist "C:\Program Files (x86)\AutoCAD 2010\hydocbar.dll" (
    del "C:\Program Files (x86)\AutoCAD 2010\hydocbar.dll" /f /q
    echo    ✅ 已清除 AutoCAD (x86) 目录中的旧插件
)
echo.

echo [4/6] 确认 DLL 文件...
if exist "D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll" (
    dir "D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll" | find "hydocbar.dll"
    echo    ✅ DLL 文件存在
) else (
    echo    ❌ DLL 文件不存在！
    pause
    exit /b 1
)
echo.

echo [5/6] 复制 DLL 到 AutoCAD 目录...
mkdir "C:\Program Files\AutoCAD 2010\hydocbar" 2>NUL
copy "D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll" "C:\Program Files\AutoCAD 2010\hydocbar\" /Y >NUL
if %ERRORLEVEL% EQU 0 (
    echo    ✅ DLL 已复制到 AutoCAD 目录
) else (
    echo    ❌ 复制失败！请检查权限
    pause
    exit /b 1
)
echo.

echo [6/6] 准备就绪！
echo.
echo ========================================
echo    请按以下步骤操作：
echo ========================================
echo.
echo 1. 启动 AutoCAD 2010
echo 2. 在命令行输入: NETLOAD
echo 3. 选择文件: C:\Program Files\AutoCAD 2010\hydocbar\hydocbar.dll
echo 4. 输入: DOCBAR
echo 5. 打开 2-3 个 DWG 文件
echo 6. 输入: DOCBARLOG
echo.
echo ✨ 新版本应该显示:
echo    【新版本】2.3 - 修复多Palette问题
echo    触发刷新 - DocumentCreated【新版本】
echo.
pause
