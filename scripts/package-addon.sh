#!/usr/bin/env bash
set -euo pipefail

root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
addon="$root/addon/ForeverAtlas"
dist="$root/dist"
version="$(awk '/^## Version:[[:space:]]/ { print $3; exit }' "$addon/ForeverAtlas.toc")"
if [[ ! "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[a-zA-Z0-9.-]+)?$ ]]; then
    printf 'Invalid ## Version in ForeverAtlas.toc: %s\n' "$version" >&2
    exit 1
fi

# The companion may replace runtime files on a player's installation. Never package those copies.
if ! printf '%s\n' 'ForeverAtlasRecommendations = { schema = 1 }' | cmp -s - "$addon/Generated/Recommendations.lua"; then
    printf 'Refusing to package a non-default Generated/Recommendations.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasAgenda = { schema = 1 }' | cmp -s - "$addon/Generated/Agenda.lua"; then
    printf 'Refusing to package a non-default Generated/Agenda.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasShopping = { schema = 1 }' | cmp -s - "$addon/Generated/Shopping.lua"; then
    printf 'Refusing to package a non-default Generated/Shopping.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasRaidPrep = { schema = 1 }' | cmp -s - "$addon/Generated/RaidPrep.lua"; then
    printf 'Refusing to package a non-default Generated/RaidPrep.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasSell = { schema = 1 }' | cmp -s - "$addon/Generated/Sell.lua"; then
    printf 'Refusing to package a non-default Generated/Sell.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasSellHints = { schema = 1 }' | cmp -s - "$addon/Generated/SellHints.lua"; then
    printf 'Refusing to package a non-default Generated/SellHints.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'local _, ns = ...' 'ns.opportunityChecklist = { schema = 1 }' | cmp -s - "$addon/Generated/OpportunityChecklist.lua"; then
    printf 'Refusing to package a non-default Generated/OpportunityChecklist.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasCraftQueue = { schema = 1 }' | cmp -s - "$addon/Generated/CraftQueue.lua"; then
    printf 'Refusing to package a non-default Generated/CraftQueue.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasAlsoOn = { schema = 1 }' | cmp -s - "$addon/Generated/AlsoOn.lua"; then
    printf 'Refusing to package a non-default Generated/AlsoOn.lua. Use a clean release checkout.\n' >&2
    exit 1
fi
if ! printf '%s\n' 'ForeverAtlasTooltipPrices = { schema = 2 }' | cmp -s - "$addon/Generated/TooltipPrices.lua"; then
    printf 'Refusing to package a non-default Generated/TooltipPrices.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasLevelSplits = { schema = 1 }' | cmp -s - "$addon/Generated/LevelSplits.lua"; then
    printf 'Refusing to package a non-default Generated/LevelSplits.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasFarmPace = { schema = 1 }' | cmp -s - "$addon/Generated/FarmPace.lua"; then
    printf 'Refusing to package a non-default Generated/FarmPace.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasSessionPlan = { schema = 1 }' | cmp -s - "$addon/Generated/SessionPlan.lua"; then
    printf 'Refusing to package a non-default Generated/SessionPlan.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasRoute = { schema = 1 }' | cmp -s - "$addon/Generated/Route.lua"; then
    printf 'Refusing to package a non-default Generated/Route.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if ! printf '%s\n' 'ForeverAtlasTargets = { schema = 1 }' | cmp -s - "$addon/Generated/Targets.lua"; then
    printf 'Refusing to package a non-default Generated/Targets.lua. Use a clean release checkout.\n' >&2
    exit 1
fi
if ! printf '%s\n' 'ForeverAtlasGoals = { schema = 1 }' | cmp -s - "$addon/Generated/Goals.lua"; then
    printf 'Refusing to package a non-default Generated/Goals.lua. Use a clean release checkout.\n' >&2
    exit 1
fi
if ! printf '%s\n' 'ForeverAtlasMail = { schema = 1 }' | cmp -s - "$addon/Generated/Mail.lua"; then
    printf 'Refusing to package a non-default Generated/Mail.lua. Use a clean release checkout.\n' >&2
    exit 1
fi

if command -v luac5.1 >/dev/null 2>&1; then
    luac=luac5.1
elif command -v luac >/dev/null 2>&1; then
    luac=luac
else
    luac=
    printf 'Lua syntax check skipped: luac5.1 and luac not found.\n' >&2
fi

# Ship only declared Lua sources and these public files, even in a developer checkout.
files=(ForeverAtlas.toc LICENSE README.md CHANGELOG.md)
while IFS= read -r line; do
    line="${line%$'\r'}"
    if [[ -z "$line" || "$line" == \#* ]]; then
        continue
    fi
    if [[ ! "$line" =~ ^([a-zA-Z]+/)?[a-zA-Z][a-zA-Z0-9]*\.lua$ ]]; then
        printf 'Unsupported TOC entry in ForeverAtlas.toc: %s\n' "$line" >&2
        exit 1
    fi
    files+=("$line")
done < "$addon/ForeverAtlas.toc"

if command -v shasum >/dev/null 2>&1; then
    checksum=(shasum -a 256)
else
    checksum=(sha256sum)
fi

mkdir -p -- "$dist"
stage="$(mktemp -d "$dist/.addon.XXXXXXXX")"
trap 'rm -rf -- "$stage"' EXIT
archive="ForeverAtlas-$version.zip"
paths=()
for file in "${files[@]}"; do
    if [[ ! -f "$addon/$file" || -L "$addon/$file" || -L "$(dirname -- "$addon/$file")" ]]; then
        printf 'Expected regular addon source: %s\n' "$file" >&2
        exit 1
    fi
    path="ForeverAtlas/$file"
    mkdir -p -- "$stage/$(dirname -- "$path")"
    cp -- "$addon/$file" "$stage/$path"
    if [[ -n "$luac" && "$file" == *.lua ]]; then
        "$luac" -p "$stage/$path"
    fi
    chmod 0644 "$stage/$path"
    TZ=UTC touch -t 200001010000 "$stage/$path"
    paths+=("$path")
done
(
    cd -- "$stage"
    unset ZIPOPT
    # Keep TOC order and omit host metadata and compressor-dependent bytes.
    LC_ALL=C TZ=UTC zip -0 -X "$archive" "${paths[@]}"
    "${checksum[@]}" "${paths[@]}" > "$archive.manifest"
    "${checksum[@]}" "$archive" > "$archive.sha256"
)
mv -- "$stage/$archive" "$stage/$archive.manifest" "$stage/$archive.sha256" "$dist/"
