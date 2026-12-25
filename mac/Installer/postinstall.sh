#!/bin/bash
LANGUAGE="$(dirname "$0")/language"
APP="$HOME/Library/Input Methods/Typelit.app"
AS_USER=()
WANTED=()
[ -f "$LANGUAGE" ] && WANTED=("$(cat "$LANGUAGE")")
if [ "$(id -u)" = 0 ]; then
	APP="/Library/Input Methods/Typelit.app"
	OWNER=$(stat -f %Su /dev/console)
	AS_USER=(launchctl asuser "$(id -u "$OWNER")" sudo -u "$OWNER")
fi
"${AS_USER[@]}" "$APP/Contents/MacOS/Typelit" --register "${WANTED[@]}"
exit 0
