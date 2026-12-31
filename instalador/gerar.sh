#!/bin/bash
# Depois de ./empacotar.sh linux windows servidor: gera os arquivos da página de downloads em pacotes/release
# Uso: MAKENSIS=/caminho/makensis instalador/gerar.sh 0.3.0
set -e; cd "$(dirname "$0")/.."; V=${1:?versão}; P=$PWD/pacotes; O=$P/release; T=$P/tmp; rm -rf "$O" "$T"; mkdir -p "$O" "$T"
linux(){ local N=AINationWAR-$V-linux-x64; mkdir -p "$T/$N"; cp -r "$P/linux" "$T/$N/jogo"; cp Game/icone.png LICENSE "$T/$N/jogo/"; cp instalador/instalar.sh instalador/ainationwar.desktop "$T/$N/"; chmod +x "$T/$N/instalar.sh"; tar -C "$T" -czf "$O/$N.tar.gz" "$N"; }
deb(){ local D=$T/deb; mkdir -p "$D/DEBIAN" "$D/opt/ainationwar" "$D/usr/share/applications"; cp -r "$P/linux/." "$D/opt/ainationwar/"; cp Game/icone.png LICENSE "$D/opt/ainationwar/"; chmod -R u=rwX,go=rX "$D"; chmod 755 "$D/opt/ainationwar/AINationWAR.x86_64"; sed 's|@PASTA@|/opt/ainationwar|g' instalador/ainationwar.desktop > "$D/usr/share/applications/ainationwar.desktop"
printf 'Package: ainationwar\nVersion: %s\nArchitecture: amd64\nMaintainer: roanbrasil\nSection: games\nPriority: optional\nDepends: libc6, libx11-6, libvulkan1\nHomepage: https://github.com/roanbrasil/ai-nation-war\nDescription: AI Nation WAR, a real-time strategy game\n' "$V" > "$D/DEBIAN/control"; dpkg-deb --root-owner-group -Zxz -z3 --build "$D" "$O/AINationWAR-$V-linux-x64.deb" >/dev/null; }
win(){ cp LICENSE "$P/windows/LICENSE.txt"; (cd "$P/windows" && zip -qr "$O/AINationWAR-$V-windows-x64-portable.zip" .) & "${MAKENSIS:-makensis}" -V2 -DVERSAO="$V" -DORIGEM="$P/windows" -DSAIDA="$O/AINationWAR-$V-windows-x64-setup.exe" instalador/windows.nsi; wait; }
serv(){ (cd "$P/servidor-linux-x64" && tar -czf "$O/AINationWAR-server-$V-linux-x64.tar.gz" .); (cd "$P/servidor-win-x64" && zip -qr "$O/AINationWAR-server-$V-windows-x64.zip" .); }
linux & a=$!; deb & b=$!; win & c=$!; serv & d=$!; for j in $a $b $c $d; do wait $j; done
rm -rf "$T"; (cd "$O" && sha256sum AINationWAR* > SHA256SUMS.txt); ls -l "$O"
