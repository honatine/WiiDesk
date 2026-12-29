@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "SRC=/codepage:65001 CustomPointer.cs Desk.cs Remote.cs Aim.cs Pad.cs Bindings.cs Shell.cs Pair.cs Menu.cs Range.cs Editor.cs Swing.cs PointerIcon.cs Language.cs /lib:%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll"
if not exist work mkdir work
"%CSC%" /nologo /optimize+ /target:winexe /win32icon:WiiDesk.ico /out:WiiDesk.exe %SRC%
if errorlevel 1 exit /b 1
if /i not "%~1"=="test" exit /b 0
"%CSC%" /nologo /main:Tests /out:work\Tests.exe Tests.cs %SRC%
if errorlevel 1 exit /b 1
work\Tests.exe
if errorlevel 1 exit /b 1
"%CSC%" /nologo /main:ScreenTests /out:work\ScreenTests.exe UItest.cs %SRC%
if errorlevel 1 exit /b 1
work\ScreenTests.exe
exit /b %errorlevel%
