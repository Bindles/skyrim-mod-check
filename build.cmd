@echo off
setlocal
pushd "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find the .NET Framework C# compiler at "%CSC%".
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu ^
  /out:SkyrimModCheck.exe ^
  /win32icon:assets\app.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /r:System.Web.Extensions.dll /r:System.IO.Compression.dll ^
  /resource:src\OcrHelper.ps1,SkyrimModCheck.OcrHelper.ps1 ^
  src\Models.cs src\Paths.cs src\PluginParser.cs src\SaveParser.cs src\Util.cs ^
  src\Checker.cs src\FixEngine.cs src\ManualGuide.cs src\GameUi.cs src\BuffyBrain.cs src\ReportBuilder.cs ^
  src\Theme.cs src\Controls.cs src\Cards.cs src\ChatPanel.cs ^
  src\MainForm.cs ^
  src\FoldersForm.cs src\Program.cs
set "RC=%ERRORLEVEL%"
popd
exit /b %RC%
