@echo off
rem Baut Langblick-Setup.exe mit dem Compiler, der in Windows steckt (.NET Framework 4).
rem Doppelklick genuegt. Die fertige Datei liegt danach in diesem Ordner.
setlocal
cd /d "%~dp0"
set "N=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%N%\csc.exe" set "N=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if exist Langblick-Setup.exe del Langblick-Setup.exe
"%N%\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:app.ico /out:Langblick-Setup.exe /define:VIDEO /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Xml.dll /r:"%N%\WPF\PresentationCore.dll" /r:"%N%\WPF\WindowsBase.dll" /r:"%N%\System.Xaml.dll" ..\quellcode\*.cs
if errorlevel 1 goto fehler
if not exist Langblick-Setup.exe goto fehler
echo Fertig: Langblick-Setup.exe
if not defined CI pause
exit /b 0
:fehler
echo Das hat nicht geklappt.
if not defined CI pause
exit /b 1
