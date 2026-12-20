#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
APP=build/Typelit.app
[ -d "$APP" ] || bash build.sh
DEST="$HOME/Library/Input Methods"
mkdir -p "$DEST"
pkill -x Typelit 2>/dev/null || true
rm -rf "$DEST/Typelit.app"
cp -R "$APP" "$DEST/"
"$DEST/Typelit.app/Contents/MacOS/Typelit" --register "${@:-russian}"
echo
echo "Installed to $DEST/Typelit.app"
echo "Add languages: System Settings > Keyboard > Input Sources > Edit > + (Russian, Chechen, ...) > Typelit."
echo "If Typelit is not in the list yet, log out and log back in."
