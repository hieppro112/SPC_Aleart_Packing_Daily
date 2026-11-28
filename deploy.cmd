@echo off
rem Cap nhat auto_aleart: git pull -> MSBuild (Release) vao build\out -> thay run\app (giu ban cu run\app.prev).
rem Tool Manager chay: run\app\auto_aleart.exe, thu muc lam viec = thu muc repo.
rem Dung: deploy.cmd            (pull + build + thay exe)
rem       deploy.cmd --no-pull  (chi build + thay exe, dung tren may dev)
rem Tim MSBuild bang vswhere (Visual Studio / Build Tools 2019+), hoac dat san bien MSBUILD=duong dan MSBuild.exe
setlocal
cd /d "%~dp0"

if /i not "%~1"=="--no-pull" (
    echo === git pull
    git pull --ff-only
    if errorlevel 1 goto :fail
)

if defined MSBUILD goto :havemsbuild
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto :nomsbuild
for /f "usebackq tokens=*" %%m in (`"%VSWHERE%" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do set "MSBUILD=%%m"
:havemsbuild
if not defined MSBUILD goto :nomsbuild
if not exist "%MSBUILD%" goto :nomsbuild

for /f %%c in ('git rev-parse --short HEAD') do set COMMIT=%%c
echo === Build commit %COMMIT% (ban dang chay chua bi anh huong)

echo === Restore NuGet (packages.config)
"%MSBUILD%" "%~dp0auto_aleart.sln" -nologo -v:minimal -t:restore -p:RestorePackagesConfig=true
if errorlevel 1 goto :fail

if exist build\out rmdir /s /q build\out
rem Tat ky manifest ClickOnce: build thuong khong can file .pfx / chung chi
"%MSBUILD%" "%~dp0auto_aleart\auto_aleart.csproj" -nologo -v:minimal -t:Build -p:Configuration=Release -p:Platform=AnyCPU -p:OutDir="%~dp0build\out\\" -p:GenerateManifests=false -p:SignManifests=false
if errorlevel 1 goto :fail
if not exist build\out\auto_aleart.exe (
    echo Khong thay build\out\auto_aleart.exe
    goto :fail
)

if not exist run mkdir run
if not exist run\app goto :copy

rem Xoa ban .prev cu de cho cho ban hien tai
if exist run\app.prev rmdir /s /q run\app.prev
if exist run\app.prev (
    echo Khong xoa duoc run\app.prev
    goto :fail
)

rem exe/dll dang chay bi Windows khoa: cho den khi tool duoc Stop
set ASKED=
:wait
move /y run\app run\app.prev >nul 2>&1
if not errorlevel 1 goto :copy
if not defined ASKED (
    echo.
    echo Build xong. Bam STOP tool auto_aleart trong Tool Manager de thay exe...
    set ASKED=1
)
ping -n 3 127.0.0.1 >nul
goto :wait

:copy
robocopy build\out run\app /MIR /NJH /NJS /NFL /NDL /NP >nul
if errorlevel 8 goto :fail
echo %COMMIT% %DATE% %TIME%> run\version.txt
echo.
echo === Xong: run\app = commit %COMMIT%. Bam START tool auto_aleart trong Tool Manager.
echo     Ban cu: run\app.prev (quay lai bang rollback.cmd)
exit /b 0

:nomsbuild
echo Khong tim thay MSBuild.exe. Cai Visual Studio Build Tools (.NET desktop build tools)
echo hoac dat bien MSBUILD=duong dan toi MSBuild.exe
goto :fail

:fail
echo.
echo === LOI: dung lai, ban dang chay khong bi thay doi.
exit /b 1
