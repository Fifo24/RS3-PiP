#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
export MACOSX_DEPLOYMENT_TARGET=14.0
out="$PWD/out"
mkdir -p "$out"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
xcrun swiftc -swift-version 5 Model.swift tests/main.swift -o "$tmp/test"
"$tmp/test"
for arch in arm64 x86_64; do
  xcrun swiftc -swift-version 5 -target "$arch-apple-macosx14.0" -O \
    -sdk "$(xcrun --show-sdk-path)" -framework AppKit -framework ScreenCaptureKit \
    -framework CoreImage -framework CoreMedia -framework CoreVideo \
    Model.swift Picker.swift Preview.swift Capture.swift main.swift -o "$tmp/$arch"
done
app="$out/RS3 PiP.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp Info.plist "$app/Contents/"
plutil -lint "$app/Contents/Info.plist"
bin="$app/Contents/MacOS/RS3PiP"
xcrun lipo -create "$tmp/arm64" "$tmp/x86_64" -output "$bin"
xcrun lipo -verify_arch arm64 x86_64 "$bin"
icons="$tmp/RS3PiP.iconset"
mkdir -p "$icons"
for n in 16 32 128 256 512; do
  sips -z "$n" "$n" ../assets/RS3PiP.png --out "$icons/icon_${n}x${n}.png" >/dev/null
  sips -z "$((2*n))" "$((2*n))" ../assets/RS3PiP.png --out "$icons/icon_${n}x${n}@2x.png" >/dev/null
done
iconutil -c icns "$icons" -o "$app/Contents/Resources/RS3PiP.icns"
codesign --force --sign - --timestamp=none "$app"
codesign --verify --strict --verbose=2 "$app"
cd "$out"
ditto -c -k --sequesterRsrc --keepParent "RS3 PiP.app" RS3PiP-macOS-universal.zip
shasum -a 256 RS3PiP-macOS-universal.zip > SHA256.txt
echo "Local app: $app"
