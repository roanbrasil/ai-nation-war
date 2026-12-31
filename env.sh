# Ambiente do jogo. Sem ajuste nenhum, usa o `godot` e o `dotnet` do PATH.
# Para apontar para outra pasta, crie env.local.sh (fica fora do git) com, por exemplo:
#   export FERRAMENTAS=/opt/jogos GODOT=/opt/jogos/godot/godot DOTNET_ROOT=/opt/jogos/dotnet10
_L="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/env.local.sh"; [ -f "$_L" ] && . "$_L"; unset _L
[ -n "$DOTNET_ROOT" ] && export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 GODOT="${GODOT:-godot}"
