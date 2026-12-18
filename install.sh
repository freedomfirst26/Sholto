#!/bin/bash
# Sholto — one-shot install script for Linux (Ubuntu / Mint / Pop! / Debian).
# Idempotent: safe to re-run.
set -e

# Run from the repo root no matter where the script was invoked from, so the
# dotnet restore step finds Sholto.slnx.
cd "$(dirname "$(readlink -f "$0")")"

# ANSI colours — auto-disabled when stdout isn't a TTY (e.g. piped to a file).
if [ -t 1 ]; then
    BOLD=$'\033[1m'; DIM=$'\033[2m'
    GREEN=$'\033[1;32m'; CYAN=$'\033[1;36m'; YELLOW=$'\033[1;33m'
    MAGENTA=$'\033[1;35m'; BLUE=$'\033[1;34m'; RESET=$'\033[0m'
else
    BOLD=''; DIM=''; GREEN=''; CYAN=''; YELLOW=''; MAGENTA=''; BLUE=''; RESET=''
fi

ok()      { echo "  ${GREEN}✓${RESET} $*"; }
info()    { echo "  ${CYAN}·${RESET} ${DIM}$*${RESET}"; }
warn()    { echo "  ${YELLOW}✗${RESET} $*" >&2; }
section() { echo ""; echo "${MAGENTA}── $* ──────────────────────────────────────────────────${RESET}"; }

# ── Shared tool definitions ───────────────────────────────────────────────────
# Pins and health checks live in sholto-deps.sh so this script and
# install-deps.sh cannot drift apart. We have already cd'd to the repo root.
if [ ! -r ./sholto-deps.sh ]; then
    warn "sholto-deps.sh is missing from $(pwd) — check out the full repo (this script must run from a Sholto git checkout, not a standalone copy)."
    exit 1
fi
# shellcheck source=sholto-deps.sh
. ./sholto-deps.sh

VERIFY=0
for arg in "$@"; do
    case "$arg" in
        --verify) VERIFY=1 ;;
        --yes|-y) SHOLTO_ASSUME_YES=1 ;;
    esac
done

if [ "$VERIFY" = "1" ]; then
    section "verify"
    if deps_verify; then exit 0; else exit 1; fi
fi

echo ""
echo "${BOLD}${BLUE}Sholto${RESET} — ${DIM}install${RESET}"
echo "${DIM}=====================${RESET}"

# ── 1. System packages ────────────────────────────────────────────────────────
section "system packages"
sudo apt-get update -q

# .NET 10 sometimes isn't in the default repos. Add the Microsoft feed first.
if ! apt-cache show dotnet-sdk-10.0 >/dev/null 2>&1; then
    info "Adding Microsoft package feed for .NET 10..."
    UBUNTU_VERSION=$(grep VERSION_ID /etc/os-release | cut -d'"' -f2 | head -1)
    wget -q "https://packages.microsoft.com/config/ubuntu/${UBUNTU_VERSION}/packages-microsoft-prod.deb" -O /tmp/ms.deb
    sudo dpkg -i /tmp/ms.deb && rm /tmp/ms.deb
    sudo apt-get update -q
fi

sudo apt-get install -y \
    dotnet-sdk-10.0 \
    ffmpeg \
    unzip \
    libpulse0 \
    libfontconfig1 \
    libglib2.0-0 \
    curl wget
ok ".NET $(dotnet --version)"
ok "ffmpeg $(ffmpeg -version | head -1 | awk '{print $3}')"

# ── 2. libpulse.so symlink ────────────────────────────────────────────────────
# miniaudio (under SoundFlow) dlopens "libpulse.so" first. Most distros ship
# only the versioned libpulse.so.0, so we add the unversioned symlink.
section "libpulse.so symlink"
LIB="/usr/lib/x86_64-linux-gnu"
if [ -f "$LIB/libpulse.so" ]; then
    ok "$LIB/libpulse.so already present"
else
    sudo ln -sf libpulse.so.0 "$LIB/libpulse.so"
    ok "linked $LIB/libpulse.so → libpulse.so.0"
fi

# Stem separation is built in (the sholto-stems worker, published below). The optional GPU pack,
# its pins and the health check are in sholto-deps.sh — sourced above.

# ── 3. GPU pack (optional) ───────────────────────────────────────────────────
section "GPU pack (optional)"
install_gpu_pack || true

# ── Real-time audio (see sholto-deps.sh) ───────────────────────────────────────
section "real-time audio"
deps_offer_realtime || true

# ── 4. NuGet restore ──────────────────────────────────────────────────────────
section "NuGet packages"
dotnet restore Sholto.slnx
ok "restored"

# ── 5. Build release binary ───────────────────────────────────────────────────
# Self-contained single-file publish: bundles the .NET runtime so end users
# don't need the SDK on PATH. Output goes to ./dist/linux-x64/Sholto.
section "release build"
DIST="$PWD/dist/linux-x64"
dotnet publish src/Sholto.Host/Sholto.Host.csproj \
    -c Release -r linux-x64 --self-contained \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$DIST" >/dev/null
ok "published → $DIST/Sholto"

# The stem worker: single-file, but its ONNX Runtime library stays a separate file (the GPU pack can stand in for it).
dotnet publish src/Sholto.StemWorker/Sholto.StemWorker.csproj \
    -c Release -r linux-x64 --self-contained \
    -p:PublishSingleFile=true \
    -o "$DIST" >/dev/null
ok "published → $DIST/sholto-stems"

echo ""
echo "${BOLD}${GREEN}Done.${RESET}"
echo "  ${DIM}Binary:${RESET} ${CYAN}$DIST/Sholto${RESET}"
echo ""
