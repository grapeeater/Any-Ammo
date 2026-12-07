#!/usr/bin/env bash
# Build Any Ammo: generate the plugin, compile the scripts, and (with --lab) copy the result into
# the isolated Mod Organizer test instance. Never writes to the real game folder. Never launches
# the game.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd -W 2>/dev/null || pwd)"
FO4="${FO4_DIR:-C:/Program Files (x86)/Steam/steamapps/common/Fallout 4}"
HOME_W="$(cd "$HOME" && pwd -W 2>/dev/null || pwd)"
DOTNET="${DOTNET:-$HOME_W/CODrimLab/tools/dotnet/dotnet.exe}"
CAPRICA="${CAPRICA:-$HOME_W/CODrimLab/tools/caprica/Caprica.exe}"
HEADERS="${FO4_SCRIPT_HEADERS:-$HOME_W/CommonwealthChaosEngine/ref/psc}"
LAB="${LAB_MODS:-$HOME_W/CommonwealthChaosEngine/lab/mo2/mods}"

"$DOTNET" build "$ROOT/tools/PluginBuilder" -c Release -v q --nologo | grep -E "error|Build succeeded" | sort -u
"$ROOT/tools/PluginBuilder/bin/Release/net10.0/PluginBuilder.exe" "$FO4/Data" "$ROOT/build/AnyAmmo.esp" "$ROOT/src/papyrus/AnyAmmo/Forms.psc"

OUT=$(cd "$ROOT/src/papyrus" && "$CAPRICA" --game fallout4 --ignorecwd -q -f "$ROOT/scripts/fo4_flags.flg" -i "$ROOT/src/papyrus" -i "$HEADERS" -o "$ROOT/build/scripts" AnyAmmo/Switcher.psc AnyAmmo/Forms.psc 2>&1 | grep -v -E '^(Adding|Import|Compiling)' || true)
echo "$OUT"
if echo "$OUT" | grep -qE 'Error|error'; then exit 1; fi
ls -l "$ROOT/build/scripts/AnyAmmo/"

if [ "$1" = "--lab" ]; then
  MOD="$LAB/AnyAmmo"
  mkdir -p "$MOD/Scripts/AnyAmmo" "$MOD/Scripts/Source/User/AnyAmmo"
  cp "$ROOT/build/AnyAmmo.esp" "$MOD/"
  cp "$ROOT/build/scripts/AnyAmmo/"*.pex "$MOD/Scripts/AnyAmmo/"
  cp "$ROOT/src/papyrus/AnyAmmo/"*.psc "$MOD/Scripts/Source/User/AnyAmmo/"
  echo "staged in $MOD"
fi
