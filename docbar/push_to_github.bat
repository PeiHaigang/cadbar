@echo off
echo Starting git initialization and push...
cd /d D:\projects\docbar\docbar\docbar

echo 1. Initializing git repository...
git init
if errorlevel 1 (
    echo ERROR: git init failed
    pause
    exit /b 1
)

echo.
echo 2. Adding remote repository...
git remote add origin https://github.com/PeiHaigang/cadbar.git
if errorlevel 1 (
    echo Remote origin may already exist, continuing...
)

echo.
echo 3. Checking git status...
git status

echo.
echo 4. Staging all files...
git add .
if errorlevel 1 (
    echo ERROR: git add failed
    pause
    exit /b 1
)

echo.
echo 5. Checking what will be committed...
git status

echo.
echo 6. Creating initial commit...
git commit -m "Initial commit - DocBar C# project

Ultraworked with [Sisyphus](https://github.com/code-yeongyu/oh-my-opencode)
Co-authored-by: Sisyphus <clio-agent@sisyphuslabs.ai>"
if errorlevel 1 (
    echo ERROR: git commit failed
    pause
    exit /b 1
)

echo.
echo 7. Setting main branch...
git branch -M main
if errorlevel 1 (
    echo ERROR: git branch failed
    pause
    exit /b 1
)

echo.
echo 8. Pushing to remote repository...
git push -u origin main
if errorlevel 1 (
    echo ERROR: git push failed
    echo.
    echo You may need to authenticate. Please run:
    echo git push -u origin main
    pause
    exit /b 1
)

echo.
echo ====================================
echo SUCCESS! Code pushed to GitHub!
echo Repository: https://github.com/PeiHaigang/cadbar.git
echo ====================================
pause
