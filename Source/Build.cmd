@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" LiquidIsland.csproj /nologo /v:minimal
exit /b %errorlevel%
