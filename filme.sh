#!/bin/bash
# Filma o clipe no motor do jogo: filme.sh <pasta> [cenas...]   depois monta com Art/clipe.py
cd "$(dirname "$0")"; P=$1; shift; mkdir -p $P; printf '[display]\nwindow/size/viewport_width=1920\nwindow/size/viewport_height=1080\n[editor]\nmovie_writer/video_quality=0.95\nmovie_writer/mjpeg_quality=0.95\n' > Game/override.cfg; trap 'rm -f "$PWD/Game/override.cfg"' EXIT
n=0; for i in ${@:-0 1 2 3 4 5 6 7 8}; do (PLACA=1 LIM=115 EXTRA="--write-movie $P/c$i.avi --fixed-fps 30" ./foto.sh 1920x1080 "filme:$i" | grep -E 'ERRO|error|at Cinzas' | sort -u | head -5) & n=$((n+1)); [ $((n%3)) = 0 ] && wait; done; wait
