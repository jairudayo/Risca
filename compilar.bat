@echo off
rem Compila o Risca usando o compilador C# que ja vem com o Windows (.NET Framework 4.8).
rem Nao precisa instalar nada. Gera o arquivo Risca.exe nesta pasta.

setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist "%FW%\csc.exe" set FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319
set WPF=%FW%\WPF

"%FW%\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:Risca.exe ^
  /win32icon:recursos\Risca.ico ^
  /resource:src\Tema.xaml,Risca.Tema.xaml ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:"%FW%\System.Xaml.dll" ^
  /r:"%FW%\System.Core.dll" ^
  /r:"%FW%\System.Runtime.Serialization.dll" ^
  src\*.cs

if errorlevel 1 (
  echo.
  echo Falha ao compilar.
  exit /b 1
)
echo Pronto: Risca.exe
