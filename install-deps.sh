#!/bin/bash
# Sholto — install ONLY the runtime tools the app needs, for people running a
# prebuilt binary from the Releases page. No .NET SDK, no build, no repo clone.
#   (Building from source? Use install.sh instead — it does all of this plus the
#    SDK and the build.)
# Idempotent: safe to re-run.  Ubuntu / Mint / Pop!_OS / Debian.
set -e

if [ -t 1 ]; then
    BOLD=$'\033[1m'; DIM=$'\033[2m'; GREEN=$'\033[1;32m'; CYAN=$'\033[1;36m'; YELLOW=$'\033[1;33m'; BLUE=$'\033[1;34m'; RESET=$'\033[0m'
else
    BOLD=''; DIM=''; GREEN=''; CYAN=''; YELLOW=''; BLUE=''; RESET=''
fi
ok()   { echo "  ${GREEN}✓${RESET} $*"; }
info() { echo "  ${CYAN}·${RESET} ${DIM}$*${RESET}"; }
warn() { echo "  ${YELLOW}✗${RESET} $*" >&2; }

# ── Shared tool definitions ───────────────────────────────────────────────────
# Pins and health checks live in sholto-deps.sh so install.sh and this script
# cannot drift apart. It ships in the release tarball next to this file.
DEPS_DIR="$(dirname "$(readlink -f "$0")")"
if [ ! -r "$DEPS_DIR/sholto-deps.sh" ]; then
    warn "sholto-deps.sh is missing from $DEPS_DIR — re-extract the release tarball."
    exit 1
fi
# shellcheck source=sholto-deps.sh
. "$DEPS_DIR/sholto-deps.sh"

# --yes / -y (or CI set, or no terminal): never prompt and never run sudo for the group step.
VERIFY=0
NO_GPU=0
for arg in "$@"; do
    case "$arg" in
        --verify) VERIFY=1 ;;
        --yes|-y) SHOLTO_ASSUME_YES=1 ;;
        --no-gpu) NO_GPU=1 ;;
    esac
done

if [ "$VERIFY" = "1" ]; then
    echo ""
    echo "${BOLD}${BLUE}Sholto${RESET} — ${DIM}verify${RESET}"
    if deps_verify; then exit 0; else exit 1; fi
fi

echo ""
echo "${BOLD}${BLUE}Sholto${RESET} — ${DIM}runtime dependencies${RESET}"

# 1. System libraries + ffmpeg. NOT the .NET SDK — the release binary is
#    self-contained. libfontconfig1/libglib2.0-0 are needed by Skia/Avalonia,
#    libpulse0 by the audio engine.
sudo apt-get update -q
sudo apt-get install -y ffmpeg unzip libpulse0 libfontconfig1 libglib2.0-0 curl wget
ok "ffmpeg + runtime libraries"

# 2. libpulse.so symlink — miniaudio (under SoundFlow) dlopens the unversioned
#    name, but most distros ship only libpulse.so.0.
LIB="/usr/lib/x86_64-linux-gnu"
if [ ! -f "$LIB/libpulse.so" ]; then sudo ln -sf libpulse.so.0 "$LIB/libpulse.so"; fi
ok "libpulse.so"

# 3. GPU pack — OPTIONAL. The CUDA libraries that let stem separation use an NVIDIA GPU. Stems are
#    built in and work on the CPU without it. Skipped without a recent NVIDIA driver, and with --no-gpu.
if [ "$NO_GPU" = "1" ]; then
    info "GPU pack skipped (--no-gpu)"
else
    install_gpu_pack || true
fi

# 4. Real-time audio — see sholto-deps.sh. Offers the group change; never fatal.
deps_offer_realtime || true

echo ""
ok "Done. Run ./Sholto"
