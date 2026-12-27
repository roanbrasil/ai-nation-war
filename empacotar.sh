#!/bin/bash
# Gera os pacotes: empacotar.sh [linux windows mac android ios servidor]   (sem nada: linux windows mac servidor)
# Precisa dos modelos de exportação do Godot 4.8 .NET em ~/.local/share/godot/export_templates/4.8.stable.mono
cd "$(dirname "$0")"; . env.sh; set -e; R=$PWD/pacotes; mkdir -p "$R" Game/dados
rm -f Game/dados/*.bin; for d in models tex snd ico; do for f in Game/$d/*.*; do cp "$f" "Game/dados/${d}_$(basename "$f").bin"; done; done
trap 'rm -rf "$PWD/Game/dados"' EXIT
exp(){ mkdir -p "$R/$1"; $GODOT --headless --path Game --export-release "$2" "$R/$1/$3" 2>&1 | grep -E 'ERROR|error' | head -5; ls -la "$R/$1" | tail -n +4; }
for a in ${@:-linux windows mac servidor}; do case $a in
  linux) exp linux Linux AINationWAR.x86_64;; windows) exp windows Windows AINationWAR.exe;; mac) exp mac macOS AINationWAR.zip;; android) exp android Android AINationWAR.apk;; ios) exp ios iOS AINationWAR.ipa;;
  servidor) for r in linux-x64 win-x64; do dotnet publish Server -c Release -r $r --self-contained -o "$R/servidor-$r" -v q 2>&1 | grep -E 'error' || true; ls -la "$R/servidor-$r" | tail -n +4; done;;
esac; done
