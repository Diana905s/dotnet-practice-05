@echo off
cd /d "%~dp0"
echo Building, please wait. The first time may take a few minutes...
dotnet build Shop.Api > build.log 2>&1
if errorlevel 1 (
  type build.log
  pause
  exit /b
)
dotnet user-secrets list --project Shop.Api | findstr /c:"Jwt:Key" >nul
if not errorlevel 1 goto run
for /f "delims=" %%k in ('powershell -NoProfile -Command "[guid]::NewGuid().ToString('N')+[guid]::NewGuid().ToString('N')"') do dotnet user-secrets set "Jwt:Key" "%%k" --project Shop.Api >nul
:run
echo Open in browser: http://localhost:5024/scalar
start "" /b cmd /c "timeout /t 6 >nul & start http://localhost:5024/scalar"
dotnet run --project Shop.Api --no-build
pause
