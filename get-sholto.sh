#!/usr/bin/env bash
# Sholto: fetch the installer, sholto-setup, and run it. Everything else is in sholto-setup (the same C# on Windows).
#   curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
# Options pass through: ... | bash -s -- --no-run. SHOLTO_DIR=/path installs somewhere other than ~/sholto.
set -euo pipefail
url="https://github.com/freedomfirst26/sholto/releases/latest/download/sholto-setup-linux-x64"
dir="${XDG_CACHE_HOME:-$HOME/.cache}/sholto"   # not /tmp: it can be mounted noexec
mkdir -p "$dir"
curl -fL --progress-bar -o "$dir/sholto-setup" "$url"
chmod +x "$dir/sholto-setup"
# Under curl | bash, stdin is this script, so sudo could not read a password: hand over the terminal when there is one.
if (exec </dev/tty) 2>/dev/null; then
  exec "$dir/sholto-setup" install "$@" </dev/tty
else
  exec "$dir/sholto-setup" install --yes "$@"
fi
