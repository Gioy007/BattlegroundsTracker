#!/usr/bin/env bash
# Builds artifacts/BattlegroundsTracker-Setup.exe. Usage: scripts/package.sh <version>
# CI runs it on every push. It needs Inno Setup 6, which GitHub's Windows runners have.
set -euo pipefail
cd "$(dirname "$0")/.."
export VERSION=$1
app=artifacts/app
rm -rf "$app"

# Self-contained: the player needs no .NET of their own.
dotnet publish src/BgTracker.App -c Release -r win-x64 --self-contained -p:Version="$VERSION" -p:DebugType=none -p:SatelliteResourceLanguages=en -o "$app"
if grep -qai vcruntime140 "$app/combat_odds.dll"; then
  echo "combat_odds.dll needs the Visual C++ runtime, which a player's PC may not have: see native/.cargo/config.toml"; exit 1
fi

# The licences of everything that goes into the installer.
mkdir "$app/licenses"
cp LICENSE THIRD-PARTY-NOTICES.md "$app"
cp src/UnitySpy/LICENSE "$app/licenses/UnitySpy.txt"
dotnet=$(dirname "$(command -v dotnet)")
cp "$dotnet/LICENSE.txt" "$app/licenses/dotnet.txt"
cp "$dotnet/ThirdPartyNotices.txt" "$app/licenses/dotnet-third-party.txt"
cp "$(rustc --print sysroot)/share/doc/rust/COPYRIGHT-library.html" "$app/licenses/rust-library.html"
cargo tree --manifest-path native/Cargo.toml --locked -p combat-odds -e normal --prefix none --format '{p}' | sort -u | while read -r name version _; do
  for licence in ~/.cargo/registry/src/*/"$name-${version#v}"/LICENSE*; do
    # The vendored crates are not in the registry: LICENSE covers them.
    if [ -e "$licence" ]; then cp "$licence" "$app/licenses/$name-$(basename "$licence")"; fi
  done
done

"/c/Program Files (x86)/Inno Setup 6/ISCC.exe" scripts/installer.iss
