# Game environment. With no changes, it uses the `godot` and `dotnet` on your PATH.
# To point to another folder, create env.local.sh (ignored by git) with, for example:
#   export FERRAMENTAS=/opt/jogos GODOT=/opt/jogos/godot/godot DOTNET_ROOT=/opt/jogos/dotnet10
_L="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/env.local.sh"; [ -f "$_L" ] && . "$_L"; unset _L
[ -n "$DOTNET_ROOT" ] && export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 GODOT="${GODOT:-godot}"
