#!/usr/bin/env bash
# Builds Sharp86 (Release) and starts Worms Armageddon with it.
#
#   ./run.sh [Sharp86 options]          e.g. ./run.sh --windowed
#
# The game folder is ../WormsArmageddon/Worms Armageddon next to this repository; set WA_DIR to use another one.
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
game="${WA_DIR:-$repo/../WormsArmageddon/Worms Armageddon}"

if [[ ! -f "$game/WA.exe" ]]; then
    echo "WA.exe not found in: $game (set WA_DIR)" >&2
    exit 1
fi

dotnet build "$repo/src/Sharp86.slnx" -c Release -v quiet -nologo

# macOS takes the name in the menu bar and the Dock from the app bundle a program is started from
contents="$repo/src/Sharp86/bin/Worms Armageddon.app/Contents"
mkdir -p "$contents/MacOS"
ln -sf "$repo/src/Sharp86/bin/Release/net10.0/Sharp86" "$contents/MacOS/Sharp86"
cat > "$contents/Info.plist" <<'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>Worms Armageddon</string>
    <key>CFBundleIdentifier</key><string>sharp86.worms-armageddon</string>
    <key>CFBundleExecutable</key><string>Sharp86</string>
    <key>CFBundlePackageType</key><string>APPL</string>
</dict>
</plist>
EOF

cd "$game"
exec "$contents/MacOS/Sharp86" "$@" WA.exe
