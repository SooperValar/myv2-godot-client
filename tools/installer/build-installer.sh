#!/usr/bin/env bash
# Turns vpk's one-click Setup.exe into the installer that asks for a folder (installer.nsi).
# Usage: build-installer.sh <version> <vpk's Setup.exe, replaced by the installer> <.ico>
# Needs NSIS (makensis) on PATH or in its usual Windows folder.
set -euo pipefail

# makensis reads paths from the script's folder, so relative ones would point there
absolute() {
    printf '%s/%s\n' "$(cd "$(dirname "$1")" && pwd)" "$(basename "$1")"
}

version=$1
setup=$(absolute "$2")
icon=$(absolute "$3")
here=$(cd "$(dirname "$0")" && pwd)

makensis=$(command -v makensis || true)
if [ -z "$makensis" ] && [ -x "/c/Program Files (x86)/NSIS/makensis.exe" ]; then
    makensis="/c/Program Files (x86)/NSIS/makensis.exe"
fi
if [ -z "$makensis" ]; then
    echo "makensis (NSIS) isn't installed" >&2
    exit 1
fi

# Git Bash hands POSIX paths to Windows programs unchanged inside -DNAME=value arguments
native() {
    if command -v cygpath > /dev/null; then cygpath -w "$1"; else printf '%s\n' "$1"; fi
}

velopack_setup="$(dirname "$setup")/velopack-one-click-setup.exe"
mv "$setup" "$velopack_setup"
trap '[ -f "$setup" ] || mv "$velopack_setup" "$setup"' ERR
"$makensis" -V2 \
    "-DVERSION=$version" \
    "-DVELOPACK_SETUP=$(native "$velopack_setup")" \
    "-DICON=$(native "$icon")" \
    "-DOUTFILE=$(native "$setup")" \
    "$(native "$here/installer.nsi")"
rm "$velopack_setup"
