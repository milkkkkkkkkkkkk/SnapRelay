@echo off
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /resource:Mark.png,Mark.png /main:Test /out:Test.exe /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.Security.dll SnapRelay.cs Style.cs Mark.cs Test.cs
if errorlevel 1 exit /b 1
Test.exe
