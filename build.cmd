@echo off
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize /target:winexe /win32manifest:SunlightMap.manifest /win32icon:sun.ico /resource:eclipses.txt,eclipses /resource:land.txt,land /resource:lakes.txt,lakes /resource:places.txt,places /resource:Notices.txt,notices /out:SunlightMap.exe Sunlight.cs Eclipse.cs EclipseControls.cs EclipseTests.cs
