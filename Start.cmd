@echo off
setlocal DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
if not exist "XiaoTangDesktopPet.exe" (
    call "src\build.cmd"
    if errorlevel 1 goto failed
)
if not exist "XiaoTangDesktopPet.exe" goto failed
start "" ".\XiaoTangDesktopPet.exe" --settings
if errorlevel 1 goto failed
popd
exit /b 0

:failed
echo Could not start XiaoTang. Extract the whole archive to a writable folder first.
popd
pause
exit /b 1
