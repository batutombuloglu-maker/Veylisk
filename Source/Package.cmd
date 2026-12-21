@echo off
cd /d "%~dp0"
call Build.cmd
if errorlevel 1 exit /b 1
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /target:winexe /optimize+ /win32icon:Liquid.ico /win32manifest:app.manifest /out:..\LiquidIsland-Setup.exe /resource:..\LiquidIsland.exe,LiquidIsland.exe /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll Packaging\Setup.cs Packaging\Login.cs
exit /b %errorlevel%
