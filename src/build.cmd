@echo off
setlocal
pushd "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /win32manifest:JuanJuan-Line.manifest /win32icon:JuanJuan-Line.ico /out:..\XiaoTangDesktopPet.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll Art.cs Motion.cs Desktop.cs Pet.cs
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
