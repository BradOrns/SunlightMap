@echo off
setlocal
pushd "%~dp0.."
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /win32manifest:SunlightMap.manifest /out:tools\ScreenCheck.exe tools\ScreenCheck.cs
if errorlevel 1 (popd & exit /b 1)
tools\ScreenCheck.exe 16
set "rc=%errorlevel%"
popd
exit /b %rc%
