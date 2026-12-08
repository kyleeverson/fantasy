#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

runtime="${1:-osx-arm64}"
case "$runtime" in
  osx-arm64) architecture="arm64" ;;
  osx-x64) architecture="x86_64" ;;
  *) echo "Usage: bash build-macos.sh [osx-arm64|osx-x64]" >&2; exit 2 ;;
esac
if [[ "$(uname -s)" != "Darwin" ]]; then
  echo "Build the native Mac application on macOS with Xcode Command Line Tools installed." >&2
  exit 1
fi
dotnet="$(command -v dotnet || true)"
if [[ -z "$dotnet" && -x "$HOME/.dotnet/dotnet" ]]; then dotnet="$HOME/.dotnet/dotnet"; fi
if [[ -z "$dotnet" ]]; then echo "Install the .NET 10 SDK before building." >&2; exit 1; fi
xcrun --find swiftc >/dev/null

output="$PWD/artifacts/$runtime"
app="$output/Aetheria.app"
version=$(/usr/libexec/PlistBuddy -c "Print CFBundleShortVersionString" src/Aetheria.Mac/Info.plist)
minimum_os=$(/usr/libexec/PlistBuddy -c "Print LSMinimumSystemVersion" src/Aetheria.Mac/Info.plist)
engine_version="$("$dotnet" msbuild src/Aetheria.Mac.Engine/Aetheria.Mac.Engine.csproj -nologo -getProperty:Version)"
if [[ "$version" != "$engine_version" ]]; then
  echo "Mac bundle and engine versions must match ($version != $engine_version)." >&2
  exit 1
fi
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources/Engine"
"$dotnet" publish src/Aetheria.Mac.Engine/Aetheria.Mac.Engine.csproj \
  -c Release -r "$runtime" --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=None -p:DebugSymbols=false \
  -o "$app/Contents/Resources/Engine" --nologo -v quiet
xcrun swiftc -O -warnings-as-errors -swift-version 5 -target "$architecture-apple-macos$minimum_os" \
  -framework AppKit -framework UniformTypeIdentifiers \
  src/Aetheria.Mac/Models.swift src/Aetheria.Mac/MapView.swift \
  src/Aetheria.Mac/App.swift src/Aetheria.Mac/main.swift \
  -o "$app/Contents/MacOS/Aetheria"
cp src/Aetheria.Mac/Info.plist "$app/Contents/Info.plist"
cp README.md "$app/Contents/Resources/README.md"
printf 'APPL????' > "$app/Contents/PkgInfo"
codesign --force --sign - "$app/Contents/Resources/Engine/Aetheria.Engine"
codesign --force --sign - "$app"
codesign --verify --deep --strict "$app"
archive="$output/Aetheria-$version-$runtime.zip"
ditto -c -k --sequesterRsrc --keepParent "$app" "$archive"
echo "Built $app"
echo "Release archive: $archive"
