#!/bin/bash
# Instala o AI Nation WAR só para o seu usuário, sem sudo. Remover: ./instalar.sh --remover
# Installs AI Nation WAR for the current user, no sudo. Uninstall: ./instalar.sh --remover
set -e; cd "$(dirname "$0")"; B="${XDG_DATA_HOME:-$HOME/.local/share}"; D="$B/ainationwar"; A="$B/applications/ainationwar.desktop"
if [ "$1" = "--remover" ]; then rm -rf "$D"; rm -f "$A"; echo "Removido / Removed. As partidas salvas ficam / Saved games are kept."; exit; fi
[ -f jogo/AINationWAR.x86_64 ] || { echo "Extraia o pacote inteiro primeiro / Extract the whole package first"; exit 1; }
rm -rf "$D"; mkdir -p "$D" "$B/applications"; cp -r jogo/. "$D/"; cp instalar.sh "$D/"; chmod +x "$D/AINationWAR.x86_64"
sed "s|@PASTA@|$D|g" ainationwar.desktop > "$A"
echo "Pronto / Done: AI Nation WAR está no menu de aplicativos / is in the applications menu. ($D)"
