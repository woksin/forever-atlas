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

if command -v luac5.1 >/dev/null 2>&1; then
    luac=luac5.1
elif command -v luac >/dev/null 2>&1; then
    luac=luac
else
    luac=
    printf 'Lua syntax check skipped: luac5.1 and luac not found.\n' >&2
fi
if [[ -n "$luac" ]]; then
    find "$addon" -type f -name '*.lua' -exec "$luac" -p {} +
fi

mkdir -p -- "$dist"
archive="ForeverAtlas-$version.zip"
(
    cd -- "$root/addon"
    zip -r -X -FS "$dist/$archive" ForeverAtlas -x '*/.*'
)
(
    cd -- "$dist"
    if command -v shasum >/dev/null 2>&1; then
        shasum -a 256 "$archive" > "$archive.sha256"
    else
        sha256sum "$archive" > "$archive.sha256"
    fi
)
