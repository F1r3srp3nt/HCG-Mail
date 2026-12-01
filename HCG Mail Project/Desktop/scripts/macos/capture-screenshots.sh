#!/bin/bash
# Screenshots of the real HCG Mail Release app for the HCG Store product page, on this Mac:
#   capture-screenshots.sh "<HCG Mail.app>" <output folder>
# Starts the app with an isolated, empty data folder (no account, no message, nothing personal) once in each theme
# (HCG Dark = HcgFuture, HCG Light = HcgClassic), captures only HCG Mail's window (with its shadow removed) and quits.
# Writes hcg-mail-macos-<theme>.png and screenshots.json (macOS version, architecture, app version, window size, whether
# the window had drawn and after how many seconds). Exits non-zero if a window never draws (HCG_SCREENSHOT_READY_TIMEOUT, 90 s).
set -uo pipefail
APP="$1"; OUT="$2"; mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
EXE="$APP/Contents/MacOS/$(plutil -extract CFBundleExecutable raw -o - "$APP/Contents/Info.plist")"
W="$(mktemp -d "${TMPDIR:-/tmp}/hcg-mail-shots.XXXXXX")"; trap 'rm -rf "$W"' EXIT
cat > "$W/window.swift" <<'SWIFT'
import CoreGraphics
// The largest normal (layer 0) on-screen window of the given process: its window number and size.
let pid = Int32(CommandLine.arguments[1])!
let info = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] ?? []
var best = (id: 0, w: 0.0, h: 0.0)
for w in info {
    guard (w[kCGWindowOwnerPID as String] as? Int32) == pid, (w[kCGWindowLayer as String] as? Int) == 0,
          let b = w[kCGWindowBounds as String] as? [String: Any] else { continue }
    let width = (b["Width"] as? Double) ?? 0, height = (b["Height"] as? Double) ?? 0
    if width * height > best.w * best.h { best = ((w[kCGWindowNumber as String] as? Int) ?? 0, width, height) }
}
print("\(best.id) \(Int(best.w))x\(Int(best.h))")
SWIFT
swiftc -O -o "$W/window" "$W/window.swift" 2> "$OUT/swiftc.txt" || echo "window finder not built (see swiftc.txt): whole-screen captures instead"

# True when an image shows a drawn window rather than an empty one: a 40 x 40 grid of samples must have at least 20
# colours, and at least 30 % of them must differ from the most common colour. Calibrated on real captures: an empty
# window had 5 colours / 8 %; drawn HCG Mail windows 62–159 colours / 65–67 % (both themes).
rendered() {
  sips -s format bmp "$1" --out "$W/probe.bmp" > /dev/null 2>&1 || return 1
  python3 -I - "$W/probe.bmp" <<'PY'
import struct, sys
from collections import Counter
b = open(sys.argv[1], "rb").read()
off, = struct.unpack_from("<I", b, 10); w, h = struct.unpack_from("<ii", b, 18); bpp, = struct.unpack_from("<H", b, 28)
step = bpp // 8; stride = (w * step + 3) & ~3; rows = abs(h)
samples = []
for gy in range(40):
    y = int(gy * (rows - 1) / 39)
    for gx in range(40):
        x = int(gx * (w - 1) / 39); i = off + y * stride + x * step
        samples.append(bytes(b[i:i + 3]))
c = Counter(samples)
sys.exit(0 if len(c) >= 20 and 1 - c.most_common(1)[0][1] / len(samples) >= 0.30 else 1)
PY
}
READY_TIMEOUT="${HCG_SCREENSHOT_READY_TIMEOUT:-90}"
failed=0
results=""
for pair in "dark:0" "light:1"; do
  theme="${pair%%:*}"; value="${pair##*:}"
  data="$W/data-$theme"; mkdir -p "$data"
  printf '{"version":1,"theme":%s}\n' "$value" > "$data/settings.json"
  HCG_MAIL_DATA_DIR="$data" "$EXE" > "$OUT/app-$theme.log" 2>&1 &
  pid=$!
  file="$OUT/hcg-mail-macos-$theme.png"
  # Wait until the window has actually drawn, instead of a fixed delay: a first launch on a CI Mac can show an empty
  # window for more than 20 s (run 46563396291: the dark capture was blank, the light one fine). Capture every 3 s for
  # up to READY_TIMEOUT seconds and stop at the first image with real content.
  ready=0; waited=0; win=""; size=""
  while [ $waited -lt "$READY_TIMEOUT" ]; do
    sleep 3; waited=$((waited + 3))
    kill -0 $pid 2>/dev/null || break
    win=""; size=""
    [ -x "$W/window" ] && read -r win size < <("$W/window" $pid)
    if [ -n "$win" ] && [ "$win" != 0 ] && screencapture -x -o -l "$win" "$W/probe.png" 2>/dev/null && rendered "$W/probe.png"; then
      ready=1; break
    fi
  done
  if ! kill -0 $pid 2>/dev/null; then echo "HCG Mail exited before the $theme screenshot"; tail -20 "$OUT/app-$theme.log"; failed=1; continue; fi
  osascript -e "tell application \"System Events\" to set frontmost of (first process whose unix id is $pid) to true" > /dev/null 2>&1 || true
  sleep 2
  [ -x "$W/window" ] && read -r win size < <("$W/window" $pid)
  if [ -n "$win" ] && [ "$win" != 0 ]; then screencapture -x -o -l "$win" "$file"; else screencapture -x "$file"; size="whole screen"; fi
  drawn=false; [ -s "$file" ] && rendered "$file" && drawn=true
  kill -TERM $pid 2>/dev/null; for _ in $(seq 1 15); do kill -0 $pid 2>/dev/null || break; sleep 1; done; kill -KILL $pid 2>/dev/null
  if [ -s "$file" ]; then
    echo "screenshot: $file ($size); window drawn: $drawn (first drawn after ${waited} s)"
    results="$results{\"theme\":\"$theme\",\"file\":\"$(basename "$file")\",\"window\":\"$size\",\"rendered\":$drawn,\"readyAfterSeconds\":$([ $ready = 1 ] && echo $waited || echo null)},"
  fi
  [ "$drawn" = true ] || { echo "the $theme window had not drawn its content within ${READY_TIMEOUT} s"; failed=1; }
done
version="$(LC_ALL=C grep -a -o '1\.[0-9]*\.[0-9]*-[a-z]*\.[0-9]*' "$EXE" | sort | uniq -c | sort -rn | head -1 | awk '{print $2}')"
printf '{"macos":"%s","machine":"%s","appVersion":"%s","data":"empty isolated data folder: no account, no messages","screenshots":[%s]}\n' \
  "$(sw_vers -productVersion)" "$(uname -m)" "$version" "${results%,}" > "$OUT/screenshots.json"
cat "$OUT/screenshots.json"
[ -n "$results" ] && [ "$failed" = 0 ]
