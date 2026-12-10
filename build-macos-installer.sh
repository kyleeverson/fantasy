#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

runtime="${1:-osx-arm64}"
case "$runtime" in
  osx-arm64|osx-x64) ;;
  *) echo "Usage: bash build-macos-installer.sh [osx-arm64|osx-x64]" >&2; exit 2 ;;
esac

bash build-macos.sh "$runtime"

output="$PWD/artifacts/$runtime"
version=$(/usr/libexec/PlistBuddy -c "Print CFBundleShortVersionString" src/Aetheria.Mac/Info.plist)
staging="$(mktemp -d "$output/.dmg-stage.XXXXXX")"
trap 'rm -rf "$staging"' EXIT

mkdir "$staging/payload"
ditto "$output/Aetheria.app" "$staging/payload/Aetheria.app"
ln -s /Applications "$staging/payload/Applications"
cp "installer/macos/Read Me.txt" "$staging/payload/Read Me.txt"

image="$output/Aetheria-$version-$runtime.dmg"
hdiutil create -quiet -volname "Aetheria $version" -srcfolder "$staging/payload" \
  -format UDZO -fs HFS+ "$staging/installer.dmg"
hdiutil verify -quiet "$staging/installer.dmg"
mv -f "$staging/installer.dmg" "$image"
echo "Mac installer: $image"
