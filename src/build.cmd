@echo off
setlocal DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Microsoft .NET Framework 4.x compiler not found.
    popd
    exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /win32manifest:JuanJuan-Line.manifest /win32icon:JuanJuan-Line.ico /out:..\XiaoTangDesktopPet.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Art.cs Motion.cs Desktop.cs Pet.cs Startup.cs Settings.cs
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
