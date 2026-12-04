#!/bin/sh
# Gera o Risca para Linux (e para Windows), na pasta "publicar".
# Precisa do .NET SDK 10 (https://dotnet.microsoft.com/download).
set -e
cd "$(dirname "$0")"

if ! command -v dotnet >/dev/null 2>&1; then
  echo "O .NET SDK não está instalado. Veja https://dotnet.microsoft.com/download"
  exit 1
fi

echo "Gerando versão Linux..."
dotnet publish src/Risca.csproj -c Release -r linux-x64 -o publicar/linux --nologo -v q
cp linux/instalar.sh publicar/linux/
cp recursos/icone.png publicar/linux/risca.png
chmod +x publicar/linux/Risca publicar/linux/instalar.sh

echo "Gerando versão Windows..."
dotnet publish src/Risca.csproj -c Release -r win-x64 -o publicar/windows --nologo -v q

echo
echo "Pronto:"
echo "  publicar/linux/Risca  (e o instalar.sh, que cria o atalho no menu)"
echo "  publicar/windows/Risca.exe"
