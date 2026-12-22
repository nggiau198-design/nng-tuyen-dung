@echo off
rem Chay web cho cac may trong cung mang LAN/wifi truy cap.
rem Dong cua so nay = tat web.
cd /d "%~dp0"
title Web Cong ty NNG - LAN

set ASPNETCORE_ENVIRONMENT=Production
set PORT=5073

echo.
echo  Web Cong ty NNG dang khoi dong...
echo  Gui cac dia chi duoi day cho nguoi dung chung mang:
echo.
powershell -NoProfile -Command "Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254*' } | ForEach-Object { '    http://' + $_.IPAddress + ':%PORT%' }"
echo.
echo  (Dong cua so nay de tat web)
echo.

dotnet run --no-launch-profile --urls http://0.0.0.0:%PORT%
pause
