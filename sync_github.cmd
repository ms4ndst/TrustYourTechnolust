@echo off
setlocal
cd /d "%~dp0"

echo [1/6] Preparing clean orphan branch...
git checkout --orphan clean-main || goto :err

echo [2/6] Resetting index and adding tracked project files...
git rm -r --cached . >nul 2>nul
git add . || goto :err

echo [3/6] Creating clean initial commit...
git commit -m "Initial commit: TrustYourTechnolust" || goto :err

echo [4/6] Switching branch to main...
git branch -M main || goto :err

echo [5/6] Ensuring correct origin remote...
git remote remove origin >nul 2>nul
git remote add origin https://github.com/ms4ndst/TrustYourTechnolust.git || goto :err

echo [6/6] Force pushing clean history to GitHub...
git push -u origin main --force || goto :err

echo.
echo SUCCESS: https://github.com/ms4ndst/TrustYourTechnolust
exit /b 0

:err
echo.
echo FAILED at step above.
exit /b 1
