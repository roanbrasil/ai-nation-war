#!/bin/bash
# ./foto.sh saida.png [tick]   Dois robôs jogam até o tick pedido e o jogo fotografa a si mesmo.
SAIDA=$(realpath -m "$1"); cd "$(dirname "$0")/Jogo" || exit 1

MINI_FOTO="$SAIDA" MINI_TICK="${2:-600}" timeout 90 xvfb-run -a -s "-screen 0 1280x720x24" \
  "${GODOT:-godot}" --path . --resolution 1280x720 --audio-driver Dummy
