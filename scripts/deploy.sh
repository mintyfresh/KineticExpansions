#!/usr/bin/env bash
# Build the mod and copy it into the game's UMM Mods folder.
# Usage: scripts/deploy.sh [Debug|Release]   (default: Release)
set -euo pipefail

config="${1:-Release}"
repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mod="KineticExpansions"

if [[ -z "${WrathPath:-}" ]]; then
  echo "WrathPath is not set. Run through mise (mise run deploy) or export it." >&2
  exit 1
fi

mods_dir="$WrathPath/Mods"
if [[ ! -d "$mods_dir" ]]; then
  echo "No Mods folder at $mods_dir. Install Unity Mod Manager into the game first." >&2
  exit 1
fi

dotnet build "$repo/$mod.slnx" -c "$config"

out="$repo/$mod/bin/$config"
dest="$mods_dir/$mod"
mkdir -p "$dest"
# Copy over existing files rather than replacing the folder, so UMM's Settings.xml survives.
cp "$out/$mod.dll" "$out/$mod.pdb" "$out/Info.json" "$out/LocalizedStrings.json" "$dest/"
echo "Deployed $config build to $dest"
