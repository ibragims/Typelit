#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
ROOT=..
VERSION=$(tr -d ' \r\n' < "$ROOT/version.txt")
OUT=build
APP="$OUT/Typelit.app"

rm -rf "$OUT"
mkdir -p "$OUT" "$ROOT/dist"

echo "== Typelit for macOS $VERSION"
echo "== Tests"
swiftc -O Engine/*.swift Tests/main.swift -o "$OUT/tests"
"$OUT/tests" "$ROOT/Layouts"

echo "== App"
for arch in arm64 x86_64; do
  swiftc -O -target "$arch-apple-macos11.0" \
    -framework Cocoa -framework InputMethodKit -framework Carbon \
    Engine/*.swift App/*.swift -o "$OUT/Typelit-$arch"
done

mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources/Layouts"
lipo -create "$OUT/Typelit-arm64" "$OUT/Typelit-x86_64" -output "$APP/Contents/MacOS/Typelit"
cp Resources/Info.plist "$APP/Contents/Info.plist"
plutil -replace CFBundleShortVersionString -string "$VERSION" "$APP/Contents/Info.plist"
plutil -replace CFBundleVersion -string "$VERSION" "$APP/Contents/Info.plist"
cp -R Resources/en.lproj "$APP/Contents/Resources/"
cp Resources/Typelit.icns "$APP/Contents/Resources/"
tiffutil -cathidpicheck "$ROOT/Icons/tray/16/Typelit-transliteration.png" "$ROOT/Icons/tray/32/Typelit-transliteration.png" \
  -out "$APP/Contents/Resources/menu.tiff" >/dev/null
cp "$ROOT"/Layouts/*.lzu "$APP/Contents/Resources/Layouts/"
cp "$ROOT/LICENSE.txt" "$APP/Contents/Resources/"
codesign --force --deep --sign - "$APP"

ZIP="$ROOT/dist/Typelit-mac-$VERSION.zip"
rm -f "$ZIP"
ditto -c -k --keepParent "$APP" "$ZIP"
echo "App: mac/$APP"
echo "Zip: dist/Typelit-mac-$VERSION.zip"

echo "== Installer"
PKGS="$OUT/pkgs"
SCRIPTS="$OUT/scripts"
PKG="$ROOT/dist/Typelit-mac-$VERSION.pkg"
mkdir -p "$PKGS" "$SCRIPTS/app" "$OUT/pkgroot"
cp -R "$APP" "$OUT/pkgroot/"
install -m 755 Installer/preinstall.sh "$SCRIPTS/app/preinstall"
install -m 755 Installer/postinstall.sh "$SCRIPTS/app/postinstall"
pkgbuild --analyze --root "$OUT/pkgroot" "$OUT/component.plist"
plutil -replace 0.BundleIsRelocatable -bool NO "$OUT/component.plist"
pkgbuild --root "$OUT/pkgroot" --component-plist "$OUT/component.plist" --install-location "/Library/Input Methods" --scripts "$SCRIPTS/app" --identifier com.ibragims.pkg.Typelit --version "$VERSION" "$PKGS/Typelit.pkg"
for file in "$ROOT"/Layouts/*.lzu; do
	name=$(basename "$file" .lzu)
	grep -q ">$name.pkg<" Installer/distribution.xml
	mkdir -p "$SCRIPTS/$name"
	install -m 755 Installer/postinstall.sh "$SCRIPTS/$name/postinstall"
	printf '%s' "$name" > "$SCRIPTS/$name/language"
	pkgbuild --nopayload --scripts "$SCRIPTS/$name" --identifier "com.ibragims.pkg.Typelit.$name" --version "$VERSION" "$PKGS/$name.pkg"
done
rm -f "$PKG"
productbuild --distribution Installer/distribution.xml --resources Installer/Resources --package-path "$PKGS" "$PKG"
echo "Installer: dist/Typelit-mac-$VERSION.pkg"
