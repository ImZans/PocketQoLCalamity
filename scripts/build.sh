#!/usr/bin/env bash
# Build PocketQoLCalamity.tmod. Usage: bash scripts/build.sh
set -euo pipefail
TML_DIR="$HOME/tml"
MODSRC="$HOME/.local/share/Terraria/tModLoader/ModSources"
SRC="$MODSRC/PocketQoLCalamity"

# Ensure PocketQoL dependency is built first
if [ ! -f "$MODSRC/PocketQoL/bin/Release/net8.0/PocketQoL.dll" ]; then
  bash "$MODSRC/PocketQoL/scripts/build.sh"
fi

python3 "$SRC/scripts/make_assets.py"
(cd "$SRC" && dotnet build -c Release)
mkdir -p "$SRC/dist"
cp "$HOME/.local/share/Terraria/tModLoader/Mods/PocketQoLCalamity.tmod" "$SRC/dist/"
echo "OK -> $SRC/dist/PocketQoLCalamity.tmod"
