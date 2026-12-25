@echo off
setlocal

set "SECTION=%~1"
if "%SECTION%"=="" set "SECTION=all"

powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Section "%SECTION%"
exit /b %errorlevel%
