@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0INSTALL-LOCAL.ps1" -Rollback
if errorlevel 1 (echo Rollback failed. Read the message above.)
pause
