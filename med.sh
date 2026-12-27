#!/bin/bash
# mede o equilíbrio: med.sh <partidas por processo> <nações>  (5 processos em paralelo, cópia em memória)
cd "$(dirname "$0")"; . env.sh; D=$(mktemp -d -p /dev/shm); cp -r Core Sim $D/; rm -rf $D/*/{bin,obj}; cd $D/Sim; dotnet build -c Release -v q 2>&1 | grep ' error '
for s in ${SEM:-1 100 200 300 400}; do timeout 110 dotnet bin/Release/net10.0/Sim.dll $1 $2 $s | head -1 & done; wait; rm -rf "$D"
