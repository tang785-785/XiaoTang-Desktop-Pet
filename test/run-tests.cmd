@echo off
setlocal
pushd "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:exe /main:Tests /platform:anycpu /codepage:65001 /optimize+ /win32manifest:..\src\JuanJuan-Line.manifest /win32icon:..\src\JuanJuan-Line.ico /out:Tests.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll ..\src\*.cs Tests.cs
if not errorlevel 1 Tests.exe %*
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
