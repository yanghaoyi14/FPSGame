@echo off
setlocal

set PORT=7777
if not "%~1"=="" set PORT=%~1

echo Starting dedicated server on port %PORT% ...
echo Clients should Join to 127.0.0.1:%PORT%

if exist "%~dp0FPSGame.Server.exe" (
	"%~dp0FPSGame.Server.exe" --headless -- --server --port=%PORT%
) else if exist "%~dp0FPSGame.exe" (
	"%~dp0FPSGame.exe" --headless -- --server --port=%PORT%
) else (
	echo Export FPSGame.Server.exe or FPSGame.exe to this folder first.
	exit /b 1
)
