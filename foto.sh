#!/bin/bash
# Fotos sem janela: foto.sh <largura>x<altura> <teste>  (ver Autoteste.cs). PLACA=1 usa a placa de vídeo.
cd "$(dirname "$0")/Game"; . ../env.sh
if [ "$PLACA" = 1 ]; then V=$(grep -oP 'x86_64\s+\K[0-9.]+' /proc/driver/nvidia/version); D=${FERRAMENTAS:-/opt}/nvidia-$V; [ -f $D/icd.json ] && export LD_LIBRARY_PATH=$D/lib VK_ICD_FILENAMES=$D/icd.json; else export VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.x86_64.json; fi
# perfil próprio: os testes não mexem nas opções, partidas e registros de quem joga
export XDG_DATA_HOME="$(cd .. && pwd)/.perfil-teste"; mkdir -p "$XDG_DATA_HOME"
AINW_TESTE="$2" timeout ${LIM:-110} xvfb-run -a -s "-screen 0 1920x1080x24" $GODOT --path . --windowed --resolution $1 --audio-driver Dummy $EXTRA 2>&1 | grep -vE '_create_xic|xim server|^$'
