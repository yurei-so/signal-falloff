#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source_data="$repo_root/Data"
source_root="$source_data/Scripts/SignalFalloff"
source_textures="$repo_root/Textures"
package_root="$repo_root/dist/SignalFalloff"
package_data="$package_root/Data"
package_scripts="$package_root/Data/Scripts/SignalFalloff"
package_textures="$package_root/Textures"

if [[ ! -d "$source_root" ]]; then
    echo "error: source directory not found: $source_root" >&2
    exit 1
fi

mkdir -p "$package_data"
find "$package_data" -type f -delete
find "$package_data" -depth -type d -empty -delete
mkdir -p "$package_data"
cp -R "$source_data/." "$package_data/"

mkdir -p "$package_textures"
find "$package_textures" -type f -delete
find "$package_textures" -depth -type d -empty -delete
mkdir -p "$package_textures"
cp -R "$source_textures/." "$package_textures/"

cp "$repo_root/modinfo.sbmi" "$package_root/modinfo.sbmi"

source_count="$(find "$package_scripts" -type f -name '*.cs' | wc -l)"
asset_count="$(find "$package_data" "$package_textures" -type f ! -name '*.cs' | wc -l)"
echo "Packaged $source_count runtime source files and $asset_count data assets in ${package_root#"$repo_root/"}."
