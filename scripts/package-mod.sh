#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source_root="$repo_root/Data/Scripts/SignalFalloff"
package_root="$repo_root/dist/SignalFalloff"
package_scripts="$package_root/Data/Scripts/SignalFalloff"

if [[ ! -d "$source_root" ]]; then
    echo "error: source directory not found: $source_root" >&2
    exit 1
fi

mkdir -p "$package_scripts"
find "$package_scripts" -type f -name '*.cs' -delete
find "$package_scripts" -depth -type d -empty -delete
mkdir -p "$package_scripts"

while IFS= read -r -d '' source_file; do
    relative_path="${source_file#"$source_root/"}"
    destination="$package_scripts/$relative_path"
    mkdir -p "$(dirname "$destination")"
    cp "$source_file" "$destination"
done < <(find "$source_root" -type f -name '*.cs' -print0)

cp "$repo_root/modinfo.sbmi" "$package_root/modinfo.sbmi"

source_count="$(find "$package_scripts" -type f -name '*.cs' | wc -l)"
echo "Packaged $source_count runtime source files in ${package_root#"$repo_root/"}."
