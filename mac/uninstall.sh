#!/bin/bash
set -euo pipefail
pkill -x Typelit 2>/dev/null || true
rm -rf "$HOME/Library/Input Methods/Typelit.app"
echo "Typelit removed. Your languages and learned words stay in ~/Library/Application Support/Typelit."
echo "Log out and log back in to clear it from the input menu."
