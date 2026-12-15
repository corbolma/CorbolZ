@echo off
rem Compila CorbolZ.exe usando il compilatore C# incluso in Windows (.NET Framework 4.x)
rem "build.bat cli" crea CorbolZ-cli.exe (console) per i comandi /test /calc /render
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
for %%I in ("%CSC%") do set WPF=%%~dpIWPF
cd /d "%~dp0"
set TARGET=winexe
set OUT=CorbolZ.exe
if /i "%1"=="cli" (set TARGET=exe& set OUT=CorbolZ-cli.exe)
rem Traduzioni: ogni lang\*.txt (tranne _template.txt) viene incorporato nell'exe
set LANGRES=
if exist lang for %%F in (lang\*.txt) do if /i not "%%~nF"=="_template" call set LANGRES=%%LANGRES%% /resource:"%%F",CorbolZ.lang.%%~nF.txt
set ICON=
if not exist corbolz.ico powershell -NoProfile -ExecutionPolicy Bypass -File make-icon.ps1
if exist corbolz.ico set ICON=/win32icon:corbolz.ico
"%CSC%" /nologo /codepage:65001 /target:%TARGET% /optimize+ /out:%OUT% %ICON% ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Numerics.dll ^
  /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\WindowsBase.dll" /r:"%WPF%\WindowsFormsIntegration.dll" /r:System.Xaml.dll ^
  CorbolZ.cs View4D.cs Scene.cs Presets.cs Zeta.cs Expr.cs Tests.cs Tabs.cs StepView.cs Data.cs Assistant.cs Ai.cs AiLocal.cs Updater.cs Lang.cs Version.cs CorbolLink.cs CorbolAi.cs CorbolAiForm.cs AiHost.cs %LANGRES%
if errorlevel 1 (
  echo Compilazione fallita.
  exit /b 1
)
echo Creato %OUT%
