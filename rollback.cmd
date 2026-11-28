@echo off
rem Quay lai ban truoc: run\app.prev -> run\app (ban loi giu lai o run\app.bad).
setlocal
cd /d "%~dp0"

if not exist run\app.prev\auto_aleart.exe (
    echo Khong co ban truoc run\app.prev
    echo === LOI: khong the quay lai.
    exit /b 1
)

if exist run\app.bad rmdir /s /q run\app.bad
if exist run\app.bad (
    echo Khong xoa duoc run\app.bad
    echo === LOI: khong the quay lai.
    exit /b 1
)

set ASKED=
:wait
if not exist run\app goto :swap
move /y run\app run\app.bad >nul 2>&1
if not errorlevel 1 goto :swap
if not defined ASKED (
    echo Bam STOP tool auto_aleart trong Tool Manager de quay lai ban truoc...
    set ASKED=1
)
ping -n 3 127.0.0.1 >nul
goto :wait

:swap
move /y run\app.prev run\app >nul
if errorlevel 1 (
    echo === LOI: khong doi ten duoc run\app.prev thanh run\app.
    exit /b 1
)
echo rollback %DATE% %TIME%> run\version.txt
echo === Xong: da quay lai ban truoc. Bam START tool auto_aleart trong Tool Manager.
exit /b 0
