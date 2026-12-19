#!/usr/bin/env bash
# Installs what Sholto needs in a Claude Code cloud session (Ubuntu 24.04) that the image lacks:
# the .NET 10 SDK, ffmpeg (the real-tool tests) and the beat model (the beat-tracker golden tests).
# It mirrors .github/workflows/ci.yml. Run by the SessionStart hook in .claude/settings.json.
# Does nothing outside a cloud session. Idempotent: a second run only checks. Always exits 0.
set -uo pipefail

[ "${CLAUDE_CODE_REMOTE:-}" = "true" ] || exit 0

log() { echo "cloud setup: $*" >&2; }
SUDO=""; [ "$(id -u)" -ne 0 ] && SUDO="sudo"
export DEBIAN_FRONTEND=noninteractive DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

have_sdk() { command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks 2>/dev/null | grep -q '^10\.0\.'; }
have_ffmpeg() { command -v ffmpeg >/dev/null 2>&1 && command -v ffprobe >/dev/null 2>&1; }

want=()
have_sdk || want+=(dotnet-sdk-10.0)
have_ffmpeg || want+=(ffmpeg)

if [ ${#want[@]} -gt 0 ]; then
  log "installing ${want[*]} from the Ubuntu archive"
  # The image's package lists are stale: without an update apt finds no candidate for dotnet-sdk-10.0.
  $SUDO apt-get update -qq >&2 || log "apt-get update reported errors; trying the install anyway"
  $SUDO apt-get install -y -qq --no-install-recommends "${want[@]}" >&2 || log "apt-get install failed"
fi

[ -n "${CLAUDE_ENV_FILE:-}" ] && printf 'export DOTNET_CLI_TELEMETRY_OPTOUT=1\nexport DOTNET_NOLOGO=1\n' >> "$CLAUDE_ENV_FILE"

# The beat model, same file and checksum as CI and `just beat-model`.
dir="${XDG_DATA_HOME:-$HOME/.local/share}/sholto/models"
model="$dir/beat-this-final0.sbm"
sha="a26f6d9bf7c1269062eaafc7b37515f6eae7923e09647a0c991696bdd951cf5e"
beat="beat model present"
if [ ! -f "$model" ]; then
  mkdir -p "$dir"
  if curl -fsSL --retry 3 -o "$model.part" https://github.com/freedomfirst26/sholto/releases/download/models-v1/beat-this-final0.sbm \
     && echo "$sha  $model.part" | sha256sum -c - >/dev/null 2>&1; then
    mv "$model.part" "$model"; beat="beat model fetched"
  else
    rm -f "$model.part"; beat="beat model MISSING (beat-tracker golden tests will fail)"
  fi
fi

if ! have_sdk; then
  echo "NO-DOTNET: tools/cloud/setup.sh could not install the .NET 10 SDK from the Ubuntu archive"
  exit 0
fi
ff="ffmpeg missing"; have_ffmpeg && ff="ffmpeg $(ffmpeg -version 2>/dev/null | awk 'NR==1{print $3}')"
echo "cloud setup: dotnet $(dotnet --version), $ff, $beat"
exit 0
