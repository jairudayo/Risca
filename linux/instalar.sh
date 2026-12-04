#!/bin/sh
# Coloca o Risca no menu de aplicativos do Linux, só para o seu usuário
# (não pede senha de administrador). Rode na pasta onde estão Risca e risca.png:
#   sh instalar.sh
# Para remover: sh instalar.sh --remover
set -e
cd "$(dirname "$0")"

PASTA_APP="$HOME/.local/share/risca"
ATALHO="$HOME/.local/share/applications/risca.desktop"

if [ "$1" = "--remover" ]; then
  rm -rf "$PASTA_APP" "$ATALHO"
  echo "Risca removido do menu. Suas tarefas continuam em ~/.config/Risca."
  exit 0
fi

mkdir -p "$PASTA_APP" "$(dirname "$ATALHO")"
cp Risca "$PASTA_APP/Risca"
cp risca.png "$PASTA_APP/risca.png"
chmod +x "$PASTA_APP/Risca"

cat > "$ATALHO" <<EOF
[Desktop Entry]
Type=Application
Name=Risca
Comment=Tarefas simples
Exec="$PASTA_APP/Risca"
Icon=$PASTA_APP/risca.png
Terminal=false
Categories=Utility;Office;
StartupWMClass=Risca
EOF
chmod +x "$ATALHO"

echo "Pronto: o Risca está no menu de aplicativos."
