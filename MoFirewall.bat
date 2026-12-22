@echo off
rem Mo port 5073 tren Windows Firewall de may khac trong mang LAN vao duoc web.
rem Chi can chay 1 lan: chuot phai file nay -> "Run as administrator".
net session >nul 2>&1
if errorlevel 1 (
    echo.
    echo  Can quyen Administrator: chuot phai file nay -^> "Run as administrator".
    echo.
    pause
    exit /b 1
)
powershell -NoProfile -Command "if (Get-NetFirewallRule -DisplayName 'NNG Web 5073' -ErrorAction SilentlyContinue) { 'Da co rule NNG Web 5073.' } else { New-NetFirewallRule -DisplayName 'NNG Web 5073' -Direction Inbound -Protocol TCP -LocalPort 5073 -Action Allow -Profile Any | Out-Null; 'Da mo port 5073.' }"
pause
