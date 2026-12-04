@echo off
rem Gera o Risca para Windows e para Linux, na pasta "publicar".
rem Precisa do .NET SDK 10 (https://dotnet.microsoft.com/download).
rem Quem só vai USAR o Risca não precisa instalar nada: o executável já leva tudo junto.

setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo O .NET SDK nao esta instalado. Baixe em https://dotnet.microsoft.com/download
  exit /b 1
)

echo Gerando versao Windows...
dotnet publish src\Risca.csproj -c Release -r win-x64 -o publicar\windows --nologo -v q
if errorlevel 1 goto falha

echo Gerando versao Linux...
dotnet publish src\Risca.csproj -c Release -r linux-x64 -o publicar\linux --nologo -v q
if errorlevel 1 goto falha
copy /y linux\instalar.sh publicar\linux\ >nul
copy /y recursos\icone.png publicar\linux\risca.png >nul

echo.
echo Pronto:
echo   publicar\windows\Risca.exe
echo   publicar\linux\Risca  (e o instalar.sh, que cria o atalho no menu)
exit /b 0

:falha
echo.
echo Falha ao compilar.
exit /b 1
