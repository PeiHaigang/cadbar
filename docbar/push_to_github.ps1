# PowerShell script to initialize git and push to GitHub
$ErrorActionPreference = "Stop"

Write-Host "Starting git initialization and push..." -ForegroundColor Green

$projectDir = "D:\projects\docbar\docbar\docbar"
Set-Location $projectDir

Write-Host "`n1. Initializing git repository..." -ForegroundColor Yellow
git init
if ($LASTEXITCODE -ne 0) { throw "git init failed" }

Write-Host "`n2. Adding remote repository..." -ForegroundColor Yellow
git remote add origin https://github.com/PeiHaigang/cadbar.git
# Ignore error if remote already exists

Write-Host "`n3. Checking git status..." -ForegroundColor Yellow
git status

Write-Host "`n4. Staging all files..." -ForegroundColor Yellow
git add .
if ($LASTEXITCODE -ne 0) { throw "git add failed" }

Write-Host "`n5. Checking what will be committed..." -ForegroundColor Yellow
git status

Write-Host "`n6. Creating initial commit..." -ForegroundColor Yellow
git commit -m "Initial commit - DocBar C# project

Ultraworked with [Sisyphus](https://github.com/code-yeongyu/oh-my-opencode)
Co-authored-by: Sisyphus <clio-agent@sisyphuslabs.ai>"
if ($LASTEXITCODE -ne 0) { throw "git commit failed" }

Write-Host "`n7. Setting main branch..." -ForegroundColor Yellow
git branch -M main
if ($LASTEXITCODE -ne 0) { throw "git branch failed" }

Write-Host "`n8. Pushing to remote repository..." -ForegroundColor Yellow
git push -u origin main
if ($LASTEXITCODE -ne 0) {
    Write-Host "`nERROR: git push failed" -ForegroundColor Red
    Write-Host "You may need to authenticate. Please run:" -ForegroundColor Yellow
    Write-Host "  git push -u origin main" -ForegroundColor Cyan
    throw "git push failed"
}

Write-Host "`n====================================" -ForegroundColor Green
Write-Host "SUCCESS! Code pushed to GitHub!" -ForegroundColor Green
Write-Host "Repository: https://github.com/PeiHaigang/cadbar.git" -ForegroundColor Cyan
Write-Host "====================================" -ForegroundColor Green
