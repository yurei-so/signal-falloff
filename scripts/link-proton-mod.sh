#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
package_root="$repo_root/dist/SignalFalloff"
mods_root="${SPACE_ENGINEERS_MODS_DIR:-/media/alu52/GSSD/SteamLibrary/steamapps/compatdata/244850/pfx/drive_c/users/steamuser/AppData/Roaming/SpaceEngineers/Mods}"
link_path="$mods_root/SignalFalloff"

if [[ ! -d "$package_root" ]]; then
    echo "error: packaged mod not found: $package_root" >&2
    echo "run scripts/package-mod.sh first" >&2
    exit 1
fi

mkdir -p "$mods_root"

if [[ -L "$link_path" ]]; then
    current_target="$(readlink -f "$link_path")"
    if [[ "$current_target" == "$package_root" ]]; then
        echo "Proton mod link already points to $package_root."
        exit 0
    fi

    echo "error: refusing to replace existing symlink: $link_path -> $current_target" >&2
    exit 1
fi

if [[ -e "$link_path" ]]; then
    echo "error: refusing to replace existing path: $link_path" >&2
    exit 1
fi

ln -s "$package_root" "$link_path"
echo "Linked $link_path -> $package_root"
