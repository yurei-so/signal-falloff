#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
game_bin="${SPACE_ENGINEERS_BIN64:-/media/alu52/GSSD/SteamLibrary/steamapps/common/SpaceEngineers/Bin64}"

dotnet build "$repo_root/SignalFalloff.csproj" \
    --nologo \
    --verbosity minimal \
    -p:SpaceEngineersBin64="$game_bin"

dotnet run \
    --project "$repo_root/tests/SignalFalloff.CoreTests/SignalFalloff.CoreTests.csproj"

"$repo_root/scripts/package-mod.sh"
