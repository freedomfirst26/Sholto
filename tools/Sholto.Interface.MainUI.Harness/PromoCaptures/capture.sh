#!/usr/bin/env bash
# Takes the promo video's screen captures (C1-C12) with the real app renderer (MainUI harness, headless: no X server,
# no GPU) over the made-up demo library, and encodes each into OUT/cNN-name.mp4 plus a contact sheet.
#   bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh WORKDIR [OUT] [SCALE] [CLIP...]
# OUT defaults to WORKDIR/out; SCALE to 2 (3840x2160; C10 is always 1x); CLIP names (e.g. c03-magnalock) limit the run.
# Needs ffmpeg, python3 with Pillow, and fonts-noto-core (the harness draws text in the system sans). Raw frames are
# deleted once a clip encodes (a 2x clip is ~1 MB a frame). Look at every contact sheet before using a clip.
# Kills only the harness runs it started (by PID).
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
WORK="$(mkdir -p "$1" && cd "$1" && pwd)"; shift
OUT="${1:-$WORK/out}"; shift || true
SCALE="${1:-2}"; shift || true
ONLY=("$@")
mkdir -p "$WORK/library" "$OUT"
while IFS=$'\t' read -r artist title seconds _bpm _key; do
  f="$WORK/library/$artist - $title.mp3"
  [ -f "$f" ] || ffmpeg -nostdin -loglevel error -f lavfi -i anullsrc=r=22050:cl=mono -t "$seconds" \
    -c:a libmp3lame -b:a 8k -metadata artist="$artist" -metadata title="$title" "$f"
done < "$HERE/../DocScreenshots/tracks.tsv"
rm -f "$WORK"/sc/c*.json
python3 "$HERE/scenarios.py" "$WORK" "$SCALE"
dotnet build "$ROOT/tools/Sholto.Interface.MainUI.Harness" -nologo -v q -m:2 -nodeReuse:false -p:UseSharedCompilation=false
# dll-not-rebuilding trap (CLAUDE.md): show the stamp so a stale build is visible
stat -c 'dll %y %n' "$ROOT"/tools/Sholto.Interface.MainUI.Harness/bin/Debug/net10.0/Sholto.Interface.MainUI.Harness.dll 2>/dev/null || true
RUNPID=""
killtree() { local c; for c in $(pgrep -P "$1" 2>/dev/null); do killtree "$c"; done; kill -9 "$1" 2>/dev/null || true; }
trap '[ -n "$RUNPID" ] && killtree "$RUNPID"; true' EXIT
for s in "$WORK"/sc/c*.json; do
  name="$(basename "$s" .json)"
  if [ ${#ONLY[@]} -gt 0 ] && [[ ! " ${ONLY[*]} " == *" $name "* ]]; then continue; fi
  rm -rf "$WORK/raw/$name"; mkdir -p "$WORK/raw/$name"
  dotnet run --no-build --project "$ROOT/tools/Sholto.Interface.MainUI.Harness" -- ui --scenario "$s" > "${s%.json}.out" 2>&1 &
  RUNPID=$!
  wait "$RUNPID" || { echo "$name: harness run failed, see ${s%.json}.out"; RUNPID=""; continue; }
  RUNPID=""
  python3 "$HERE/encode.py" "$WORK/raw/$name" "$OUT" | tee -a "$OUT/clips.tsv" && rm -rf "$WORK/raw/$name"
done
echo "clips in $OUT"
