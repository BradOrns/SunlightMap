@echo off
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /win32manifest:SunlightMap.manifest ScreenCheck.cs
if errorlevel 1 exit /b 1
ScreenCheck.exe 16
