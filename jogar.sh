#!/bin/bash
# Abre o jogo na placa de vídeo.
cd "$(dirname "$(readlink -f "$0")")/Game"; . ../env.sh
if ! nvidia-smi >/dev/null 2>&1; then
  # Driver atualizado sem reiniciar: usa, só para o jogo, a cópia da versão que está carregada na memória.
  V=$(grep -oP 'x86_64\s+\K[0-9.]+' /proc/driver/nvidia/version 2>/dev/null); D=${FERRAMENTAS:-/opt}/nvidia-$V
  if [ -n "$V" ] && [ -f "$D/icd.json" ]; then export LD_LIBRARY_PATH="$D/lib" VK_ICD_FILENAMES="$D/icd.json"
  else
    M="A placa de vídeo não está respondendo. Reinicie o computador e abra o jogo de novo.\n\nAbrir mesmo assim? Vai ficar muito lento."
    if command -v zenity >/dev/null; then zenity --question --title "AI Nation WAR" --width 420 --text "$M" --ok-label "Abrir assim mesmo" --cancel-label "Fechar" || exit 0; else echo -e "$M"; fi
  fi
fi
exec "$GODOT" --path . "$@" > ../ultimo-jogo.log 2>&1
