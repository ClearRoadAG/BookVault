@echo off
setlocal
cd /d "%~dp0"
if exist "..\Validation\Lab\sdk\dotnet.exe" set "DOTNET_ROOT=%~dp0..\Validation\Lab\sdk"
set "app=src\BookVault.Desktop\bin\Debug\net10.0-windows\BookVault.Desktop.exe"
if not exist "%app%" (
  echo Build BookVault.sln in Debug first.
  pause
  exit /b 1
)
start "" "%app%"
