@echo off
setlocal
pushd "%~dp0.."
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:exe /optimize+ /out:tools\IconGen.exe /r:System.dll /r:System.Drawing.dll tools\IconGen.cs
if errorlevel 1 ( popd & exit /b 1 )
tools\IconGen.exe
set "RC=%ERRORLEVEL%"
popd
exit /b %RC%
