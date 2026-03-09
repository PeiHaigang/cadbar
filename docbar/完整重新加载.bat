@echo off
chcp 65001 >nul
cls
echo ========================================
echo   海跃DocBar - 完整重新加载工具
echo   版本 3.0 检查脚本
echo ========================================
echo.

REM 检查管理员权限
net session >nul 2>&1
if %errorLevel% NEQ 0 (
    echo ⚠️  警告: 建议以管理员身份运行此脚本
    echo.
    pause
)

echo [步骤 1/10] 检查 AutoCAD 进程...
tasklist /FI "IMAGENAME eq acad.exe" 2>NUL | find /I /N "acad.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo    ❌ AutoCAD 仍在运行中！
    echo.
    echo    请按以下步骤操作：
    echo    1. 保存所有 AutoCAD 工作内容
    echo    2. 完全关闭 AutoCAD 2010
    echo    3. 检查任务管理器，确保 acad.exe 进程已结束
    echo.
    choice /C YN /M "是否已关闭 AutoCAD (Y/N)"
    if errorlevel 2 goto :autocad_running
    if errorlevel 1 goto :continue
) else (
    echo    ✅ AutoCAD 已关闭
)
echo.

:continue
echo [步骤 2/10] 清除旧日志...
if exist "%LOCALAPPDATA%\海跃DocBar\hydocbar.log" (
    del "%LOCALAPPDATA%\海跃DocBar\hydocbar.log" /f /q
    echo    ✅ 已删除: %LOCALAPPDATA%\海跃DocBar\hydocbar.log
) else (
    echo    ⚠️  旧日志不存在
)
echo.

echo [步骤 3/10] 清除 AutoCAD 插件缓存...
if exist "C:\Program Files\AutoCAD 2010\hydocbar*.dll" (
    del "C:\Program Files\AutoCAD 2010\hydocbar*.dll" /f /q
    echo    ✅ 已清除: C:\Program Files\AutoCAD 2010\hydocbar*.dll
) else (
    echo    ⚠️  未找到 AutoCAD 目录中的插件
)

if exist "C:\Program Files (x86)\AutoCAD 2010\hydocbar*.dll" (
    del "C:\Program Files (x86)\AutoCAD 2010\hydocbar*.dll" /f /q
    echo    ✅ 已清除: C:\Program Files (x86)\AutoCAD 2010\hydocbar*.dll
) else (
    echo    ⚠️  未找到 AutoCAD (x86) 目录中的插件
)

if exist "C:\Program Files\AutoCAD 2010\hydocbar" (
    rmdir /s /q "C:\Program Files\AutoCAD 2010\hydocbar"
    echo    ✅ 已删除: C:\Program Files\AutoCAD 2010\hydocbar\
)
echo.

echo [步骤 4/10] 清除临时文件...
if exist "%TEMP%\hydocbar*.dll" (
    del "%TEMP%\hydocbar*.dll" /f /q
    echo    ✅ 已清除临时文件
)
echo.

echo [步骤 5/10] 验证源 DLL 文件...
if not exist "D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll" (
    echo    ❌ DLL 文件不存在！
    echo    路径: D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll
    echo.
    pause
    exit /b 1
)
echo    ✅ 源 DLL 存在
dir "D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll" | find "hydocbar.dll"
echo.

echo [步骤 6/10] 复制 DLL 到 AutoCAD 目录...
mkdir "C:\Program Files\AutoCAD 2010\hydocbar" 2>NUL
copy "D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll" "C:\Program Files\AutoCAD 2010\hydocbar\" /Y >NUL
if %ERRORLEVEL% EQU 0 (
    echo    ✅ DLL 已复制到 AutoCAD 目录
    dir "C:\Program Files\AutoCAD 2010\hydocbar\hydocbar.dll" | find "hydocbar.dll"
) else (
    echo    ❌ 复制失败！请检查权限
    echo.
    pause
    exit /b 1
)
echo.

echo [步骤 7/10] 创建日志目录...
if not exist "%LOCALAPPDATA%\海跃DocBar" (
    mkdir "%LOCALAPPDATA%\海跃DocBar"
    echo    ✅ 已创建日志目录
) else (
    echo    ✅ 日志目录已存在
)
echo.

echo [步骤 8/10] 记录加载信息...
echo ======================================== > "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo    海跃DocBar 加载信息 >> "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo ======================================== >> "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo 加载时间: %date% %time% >> "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo DLL 来源: D:\projects\docbar\docbar\docbar\海跃DocBar.bundle\Contents\Win32\hydocbar.dll >> "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo DLL 时间: 2026-03-09 09:22 >> "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo ======================================== >> "%LOCALAPPDATA%\海跃DocBar\加载日志.txt"
echo    ✅ 加载信息已记录
echo.

echo [步骤 9/10] 显示加载路径...
echo    加载路径: C:\Program Files\AutoCAD 2010\hydocbar\hydocbar.dll
echo.

echo [步骤 10/10] 准备完成！
echo.
echo ========================================
echo       ✅ 所有准备步骤已完成
echo ========================================
echo.
echo 请按以下步骤操作：
echo.
echo 1. 启动 AutoCAD 2010
echo.
echo 2. 在命令行输入: NETLOAD
echo.
echo 3. 选择以下文件:
echo    C:\Program Files\AutoCAD 2010\hydocbar\hydocbar.dll
echo.
echo 4. 输入: DOCBAR
echo.
echo 5. 打开 2-3 个 DWG 文件
echo.
echo 6. 输入: DOCBARLOG
echo.
echo ========================================
echo       如何确认加载了新版本
echo ========================================
echo.
echo ✨ 新版本日志应该显示:
echo    【最新版本】3.0 - 2026-03-08 21:45:00
echo    关键修复: 移除事件中的自动创建Palette
echo.
echo ❌ 如果看到旧版本日志:
echo    【新版本】2.3 - 修复多Palette问题
echo    说明 AutoCAD 仍在使用缓存
echo.
echo 📋 日志文件位置:
echo    %LOCALAPPDATA%\海跃DocBar\hydocbar.log
echo.
echo 📋 加载信息文件:
echo    %LOCALAPPDATA%\海跃DocBar\加载日志.txt
echo.
echo ========================================
echo.

choice /C YN /M "是否已准备好启动 AutoCAD (Y/N)"
if errorlevel 2 goto :end
if errorlevel 1 goto :launch_autocad

:launch_autocad
echo.
echo 正在启动 AutoCAD 2010...
start "" "C:\Program Files\AutoCAD 2010\acad.exe"
echo ✅ AutoCAD 已启动
echo.
pause
goto :end

:autocad_running
echo.
echo ⚠️  请先关闭 AutoCAD，然后重新运行此脚本
echo.
pause

:end
echo.
echo 脚本执行完毕
pause
