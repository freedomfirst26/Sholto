#!/usr/bin/env bash
# Sholto — download the latest release, install its runtime tools, add an
# app-menu entry, and run it.
#
#   curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
#
# Installs into ~/sholto (override with SHOLTO_DIR=/path). Re-run any time to
# update to the newest release. Pass --no-run to install without launching.
set -euo pipefail

REPO="freedomfirst26/sholto"
DIR="${SHOLTO_DIR:-$HOME/sholto}"
RUN=1
[ "${1:-}" = "--no-run" ] && RUN=0

need() { command -v "$1" >/dev/null 2>&1 || { echo "error: '$1' is required" >&2; exit 1; }; }
need curl; need tar

echo "Sholto — install"
echo "  finding the latest release..."
API=$(curl -fsSL "https://api.github.com/repos/$REPO/releases/latest")
TAG=$(printf '%s' "$API" | sed -n 's/.*"tag_name": *"\([^"]*\)".*/\1/p' | head -1)
URL=$(printf '%s' "$API" | sed -n 's/.*"browser_download_url": *"\([^"]*linux-x64\.tar\.gz\)".*/\1/p' | head -1)
[ -n "$TAG" ] && [ -n "$URL" ] || { echo "error: could not find a linux-x64 release on GitHub" >&2; exit 1; }

if [ -f "$DIR/.version" ] && [ "$(cat "$DIR/.version")" = "$TAG" ]; then
  echo "  $TAG is already installed in $DIR"
else
  echo "  downloading $TAG into $DIR"
  mkdir -p "$DIR"
  TMP=$(mktemp)
  curl -fL --progress-bar -o "$TMP" "$URL"
  tar -xzf "$TMP" -C "$DIR"
  rm -f "$TMP"
  chmod +x "$DIR/Sholto"
  printf '%s\n' "$TAG" > "$DIR/.version"
  echo "  installing runtime tools (ffmpeg, libraries) — may ask for your password"
  # When run as `curl ... | bash`, stdin is the script itself, so sudo could not
  # read a password. Hand the installer the real terminal when there is one.
  # [ -r /dev/tty ] can be true with no controlling terminal, so test by opening it.
  if (exec </dev/tty) 2>/dev/null; then
    bash "$DIR/install-deps.sh" < /dev/tty
  else
    bash "$DIR/install-deps.sh" --yes
  fi
fi

# App-menu launcher. Rewritten on every run so an update keeps it right.
APPS="$HOME/.local/share/applications"
mkdir -p "$APPS"
ICON="$DIR/sholto.png"
{
  echo "[Desktop Entry]"
  echo "Type=Application"
  echo "Name=Sholto"
  echo "Comment=DJ software for the Pioneer DDJ-FLX4"
  echo "Exec=$DIR/Sholto"
  echo "Path=$DIR"
  [ -f "$ICON" ] && echo "Icon=$ICON"
  echo "Terminal=false"
  echo "Categories=AudioVideo;Audio;Music;"
} > "$APPS/sholto.desktop"
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database "$APPS" >/dev/null 2>&1 || true
fi

echo "  done: $DIR/Sholto"
echo "  Next time, open Sholto from your app menu, or run: $DIR/Sholto"
if [ "$RUN" = 1 ]; then
  echo "  launching..."
  cd "$DIR"
  exec ./Sholto
fi
