@echo off
rem Build HaKey with the C# compiler that ships with Windows (.NET Framework 4.x).
rem Output: HaKey.exe (single file, copy to any Windows 10/11 machine).
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist build mkdir build

"%CSC%" /nologo /codepage:65001 /out:build\MakeIcon.exe /r:System.Drawing.dll tools\MakeIcon.cs src\Glyph.cs || goto :err
build\MakeIcon.exe build\app.ico || goto :err

"%CSC%" /nologo /codepage:65001 /out:build\Tests.exe tests\Tests.cs src\Engine.cs src\Lang.cs src\Charset.cs src\TextCase.cs || goto :err
build\Tests.exe || goto :err
"%CSC%" /nologo /codepage:65001 /out:build\HookTests.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll tests\HookTests.cs src\Engine.cs src\Lang.cs src\Charset.cs src\Settings.cs src\Input.cs src\TextCase.cs src\Installer.cs || goto :err
build\HookTests.exe || goto :err

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu /win32icon:build\app.ico /out:HaKey.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs || goto :err

echo.
echo OK: %~dp0HaKey.exe
exit /b 0
:err
echo.
echo BUILD FAILED
exit /b 1
