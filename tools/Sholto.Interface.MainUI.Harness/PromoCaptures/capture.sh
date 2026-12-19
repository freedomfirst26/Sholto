#!/usr/bin/env bash
# Captures the promo video's screen clips (C1-C12) with the real app renderer (MainUI harness, headless: no X server,
# no GPU) over the made-up demo library (../DocScreenshots/tracks.tsv), never the real one.
#   bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh [WORKDIR] [CLIP...]
# e.g. capture.sh /tmp/promo c03-magnalock c07-vocal-clash   (proof gates first)
# Needs the .NET 10 SDK, ffmpeg and python3 with Pillow. Writes WORKDIR/out/cNN-name.mp4 (H.264 CRF 14, yuv420p,
# 30 fps, +faststart), a contact sheet per clip and WORKDIR/out/report.txt. Each clip's raw PNG frames are deleted
# once it is encoded (a 4K frame is ~1 MB). Look at every contact sheet before using a clip.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
WORK="${1:-$(mktemp -d)}"; shift || true
mkdir -p "$WORK"; WORK="$(cd "$WORK" && pwd)"
ONLY=("$@")
mkdir -p "$WORK/library" "$WORK/out"
while IFS=$'\t' read -r artist title seconds _bpm _key; do
  f="$WORK/library/$artist - $title.mp3"
  [ -f "$f" ] || ffmpeg -nostdin -loglevel error -f lavfi -i anullsrc=r=22050:cl=mono -t "$seconds" \
    -c:a libmp3lame -b:a 8k -metadata artist="$artist" -metadata title="$title" "$f"
done < "$HERE/../DocScreenshots/tracks.tsv"
python3 "$HERE/scenarios.py" "$WORK"
dotnet build "$ROOT/tools/Sholto.Interface.MainUI.Harness" -nologo -v q -m:2 -nodeReuse:false -p:UseSharedCompilation=false
# dll-not-rebuilding trap (CLAUDE.md): show the dll stamp so a stale build is visible
stat -c 'dll %y %n' "$ROOT"/tools/Sholto.Interface.MainUI.Harness/bin/Debug/net10.0/Sholto.Interface.MainUI.Harness.dll
# Kill only the process tree of the run this script started (by PID); never match other Sholto processes.
RUNPID=""
killtree() { local c; for c in $(pgrep -P "$1" 2>/dev/null); do killtree "$c"; done; kill -9 "$1" 2>/dev/null || true; }
trap '[ -n "$RUNPID" ] && killtree "$RUNPID"; true' EXIT
for s in "$WORK"/sc/c*.json; do
  name="$(basename "$s" .json)"
  if [ ${#ONLY[@]} -gt 0 ] && [[ ! " ${ONLY[*]} " == *" $name "* ]]; then continue; fi
  rm -rf "$WORK/raw/$name"; mkdir -p "$WORK/raw/$name"
  echo "$(date +%T) $name"
  dotnet run --no-build --project "$ROOT/tools/Sholto.Interface.MainUI.Harness" -- ui --scenario "$s" > "${s%.json}.out" 2>&1 &
  RUNPID=$!
  wait "$RUNPID" || { echo "$name: harness run failed, see ${s%.json}.out"; RUNPID=""; continue; }
  RUNPID=""
  python3 "$HERE/encode.py" "$WORK" "$name" && rm -rf "$WORK/raw/$name"
done
python3 "$HERE/encode.py" "$WORK" --report
echo "clips in $WORK/out"
