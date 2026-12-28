@echo off
setlocal
cd /d "%~dp0"

rem Look for the .NET Framework C# compiler in the standard 64-bit and 32-bit locations.
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo ERROR: csc.exe was not found.
    echo Install or enable the .NET Framework compiler/developer tools, then try again.
    pause
    exit /b 1
)

"%CSC%" /nologo /codepage:65001 /target:winexe /out:ThemeMaker.exe /win32icon:assets\icon.ico /resource:assets\template.css,template.css /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
if errorlevel 1 (
    echo.
    echo Build failed. Review the compiler errors above.
    pause
    exit /b 1
)

echo.
echo Build successful: ThemeMaker.exe
pause
endlocal
