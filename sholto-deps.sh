# Sholto — shared definition of the optional GPU pack and the install health checks.
#
# SOURCED, not executed. Both install.sh (build from source) and install-deps.sh
# (prebuilt binary from the Releases page) source this file, so the pins and the
# health checks exist in exactly one place. It is shipped inside the release
# tarball alongside install-deps.sh — see .github/workflows/release.yml.
#
# Stem separation is built in: the bundled `sholto-stems` worker runs Meta's htdemucs
# through ONNX Runtime, on the CPU everywhere and on an NVIDIA GPU when the optional
# GPU pack below is installed. Nothing here installs Python, uv or torch any more.
# Meta's weights (84 MB) are NOT installed here either: the worker downloads them from
# Meta on first use, on this machine (their licence does not allow Sholto to host them).
#
# ─────────────────────────────────────────────────────────────────────────────
# THE GPU PACK. Pinned 2026-12-17 (versions resolved that day from PyPI and NuGet;
# every file is checked against its SHA-256 before it is unpacked).
#
#   ONNX Runtime 1.32.0 GPU build, from the Microsoft.ML.OnnxRuntime.Gpu.Linux nupkg:
#     libonnxruntime.so, libonnxruntime_providers_cuda.so, libonnxruntime_providers_shared.so
#   CUDA 13 runtime libraries, from the NVIDIA wheels on PyPI:
#     nvidia-cuda-runtime 13.5.76 · nvidia-cublas 13.11.0.59 · nvidia-cufft 12.5.0.65
#     nvidia-curand 10.4.5.76 · nvidia-nvjitlink 13.5.79 · nvidia-cudnn-cu13 9.29.0.40
#
# They go flat into ~/.local/share/sholto/gpu/ (override: SHOLTO_GPU_DIR). The worker finds
# them there, loads the pack's ONNX Runtime (the CUDA provider is loaded from the folder
# of the core library, so the two must sit together) and falls back to the CPU when
# anything is missing or fails to load. About 2 GB. CUDA 13 needs NVIDIA driver 580 or newer.
# The NVIDIA libraries are fetched on the user's machine, never shipped by Sholto.
#
# To bump: edit the pins here, run the installer, then --verify: keep the bump only if the
# self-test reports "cuda".
# ─────────────────────────────────────────────────────────────────────────────

SHOLTO_GPU_DIR="${SHOLTO_GPU_DIR:-${XDG_DATA_HOME:-$HOME/.local/share}/sholto/gpu}"
SHOLTO_GPU_MIN_DRIVER=580
SHOLTO_GPU_PACK_ID="ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40"
SHOLTO_GPU_LINUX_NUPKG_URL="https://api.nuget.org/v3-flatcontainer/microsoft.ml.onnxruntime.gpu.linux/1.32.0/microsoft.ml.onnxruntime.gpu.linux.1.32.0.nupkg"
SHOLTO_GPU_LINUX_NUPKG_SHA256="3d01949bc846d41961b37988d1e63d782a6effcb93b650a6e0577fef982d38b5"
# name|url|sha256
SHOLTO_GPU_LINUX_WHEELS=(
    "nvidia-cuda-runtime|https://files.pythonhosted.org/packages/88/50/3e587a53bc63b696945a9d40b61c30d4bf96d811883fd84f0b745a3981ce/nvidia_cuda_runtime-13.5.76-py3-none-manylinux2014_x86_64.manylinux_2_17_x86_64.whl|9b23c3a1cfd00e47ab730c5f74c5ae75521feb803bf4e65b7870e8b6bbff5f13"
    "nvidia-nvjitlink|https://files.pythonhosted.org/packages/b6/09/fe593f429d7ebd80c48f62c2f15b8d73020dff8323e7894aa6daec09653a/nvidia_nvjitlink-13.5.79-py3-none-manylinux2010_x86_64.manylinux_2_12_x86_64.whl|a5921ccc7a3b110952e60bfac6b4886d296f526d51c07beeef7e51113651dcf0"
    "nvidia-cublas|https://files.pythonhosted.org/packages/04/00/2e4c5fea10635a4c722f5d6e6b854ab6846ece521c0f78c6fe873a84e937/nvidia_cublas-13.11.0.59-py3-none-manylinux1_x86_64.manylinux_2_5_x86_64.whl|f174229685d908a1c98313d1ac6c9acb7e5072d6c8c3830c237deb8ea3789ad8"
    "nvidia-cufft|https://files.pythonhosted.org/packages/ed/fc/8a5998eb1f67f170f761589ae9b353edc0ae4ebb7ff5270d8a25db4c23f5/nvidia_cufft-12.5.0.65-py3-none-manylinux2014_x86_64.manylinux_2_17_x86_64.whl|f56d38bf5c3bd3cb31328384f4070700fd145cce6e62efc3e39f587855cae4bc"
    "nvidia-curand|https://files.pythonhosted.org/packages/ba/87/2019ee052c035e2e7d41bfd2c9eee424972b547113d6f2583d5ffb52dd95/nvidia_curand-10.4.5.76-py3-none-manylinux_2_27_x86_64.whl|7a1dc0a6779b2a2f16822b420f36b2c6b1e67efb9f498af913cd21a8acfda16b"
    "nvidia-cudnn-cu13|https://files.pythonhosted.org/packages/b7/93/026d80a7faa58a6df3e2fbefb68f8951362d62d91ef9a7f2cea3d586612f/nvidia_cudnn_cu13-9.29.0.40-py3-none-manylinux_2_27_x86_64.whl|281e8733cf5fa4b43c062d39b4286a053567ac21f786de87a7c1794bd5e92c82"
)

# ── Binary resolution ────────────────────────────────────────────────────────
# Resolve each tool exactly the way the app resolves it, so a check can never
# pass for a binary the app will not run.
#   sholto-stems     — beside the Sholto executable (the release tarball, or dist/linux-x64).
#   (others)         — ExternalToolFinder.Locate tries
#                      ~/.local/bin, /usr/local/bin, /usr/bin, then PATH.

SHOLTO_DEPS_DIR="$(dirname "$(readlink -f "${BASH_SOURCE[0]}")")"

# Print the path the app would run for a tool resolved via PATH, or fail.
deps_which() { command -v "$1" 2>/dev/null; }

# Print the path the app's FindBinary() would pick, or fail.
deps_find_binary() {
    local name=$1 c
    for c in "$HOME/.local/bin/$name" "/usr/local/bin/$name" "/usr/bin/$name"; do
        [ -f "$c" ] && { printf '%s\n' "$c"; return 0; }
    done
    deps_which "$name"
}

# Print the stem worker: beside this script, then in dist/linux-x64 (a source checkout), then PATH.
deps_find_stems() {
    local c
    for c in "$SHOLTO_DEPS_DIR/sholto-stems" "$SHOLTO_DEPS_DIR/dist/linux-x64/sholto-stems"; do
        [ -x "$c" ] && { printf '%s\n' "$c"; return 0; }
    done
    deps_which sholto-stems
}

# ── The GPU pack ──────────────────────────────────────────────────────────────

# Print the NVIDIA driver's major version, or fail when there is no working NVIDIA driver.
deps_gpu_driver() {
    command -v nvidia-smi >/dev/null 2>&1 || return 1
    local v
    v=$(nvidia-smi --query-gpu=driver_version --format=csv,noheader 2>/dev/null | head -1 | cut -d. -f1 | tr -d ' ')
    case "$v" in ''|*[!0-9]*) return 1 ;; esac
    printf '%s\n' "$v"
}

deps_gpu_pack_installed() { [ "$(cat "$SHOLTO_GPU_DIR/PACK-ID" 2>/dev/null)" = "$SHOLTO_GPU_PACK_ID" ]; }

# Download one file, check its SHA-256, or fail. Usage: deps_fetch URL SHA256 DEST
deps_fetch() {
    local url=$1 sha=$2 dest=$3 got
    curl -fL --retry 3 --progress-bar -o "$dest" "$url" || return 1
    got=$(sha256sum "$dest" | cut -d' ' -f1)
    if [ "$got" != "$sha" ]; then
        warn "checksum mismatch for $(basename "$url") (got $got, expected $sha)"
        return 1
    fi
}

# Install the optional GPU pack when an NVIDIA GPU with a new enough driver is present. Never fatal:
# without the pack the worker separates on the CPU. Needs curl, sha256sum and unzip; no Python.
install_gpu_pack() {
    local driver
    if ! driver=$(deps_gpu_driver); then
        info "No NVIDIA GPU driver found — stems will be separated on the CPU (the GPU pack is optional)."
        return 0
    fi
    if [ "$driver" -lt "$SHOLTO_GPU_MIN_DRIVER" ]; then
        info "NVIDIA driver $driver is older than $SHOLTO_GPU_MIN_DRIVER (CUDA 13) — stems will be separated on the CPU."
        return 0
    fi
    if deps_gpu_pack_installed; then ok "GPU pack already installed ($SHOLTO_GPU_DIR)"; return 0; fi
    if ! command -v unzip >/dev/null 2>&1; then
        warn "unzip is missing, so the GPU pack was skipped — install it (sudo apt install unzip) and run this again."
        return 0
    fi

    info "Installing the GPU pack (about 2 GB: ONNX Runtime CUDA provider, CUDA 13 and cuDNN 9, fetched from NVIDIA's and Microsoft's own feeds)..."
    local tmp stage entry name url sha
    tmp=$(mktemp -d) || return 0
    stage="$tmp/stage"; mkdir -p "$stage"

    deps_fetch "$SHOLTO_GPU_LINUX_NUPKG_URL" "$SHOLTO_GPU_LINUX_NUPKG_SHA256" "$tmp/ort.nupkg" \
        && unzip -qj -o "$tmp/ort.nupkg" \
            'runtimes/linux-x64/native/libonnxruntime.so' \
            'runtimes/linux-x64/native/libonnxruntime_providers_cuda.so' \
            'runtimes/linux-x64/native/libonnxruntime_providers_shared.so' -d "$stage" \
        || { warn "GPU pack: ONNX Runtime CUDA provider failed — stems stay on the CPU"; rm -rf "$tmp"; return 0; }
    rm -f "$tmp/ort.nupkg"

    for entry in "${SHOLTO_GPU_LINUX_WHEELS[@]}"; do
        IFS='|' read -r name url sha <<<"$entry"
        info "$name"
        deps_fetch "$url" "$sha" "$tmp/$name.whl" \
            && unzip -qj -o "$tmp/$name.whl" 'nvidia/*/lib/*.so*' -d "$stage" \
            || { warn "GPU pack: $name failed — stems stay on the CPU"; rm -rf "$tmp"; return 0; }
        rm -f "$tmp/$name.whl"
    done

    printf '%s\n' "$SHOLTO_GPU_PACK_ID" > "$stage/PACK-ID"
    rm -rf "$SHOLTO_GPU_DIR"
    mkdir -p "$(dirname "$SHOLTO_GPU_DIR")"
    mv "$stage" "$SHOLTO_GPU_DIR"
    rm -rf "$tmp"
    ok "GPU pack installed at $SHOLTO_GPU_DIR"
}

# ── Functional checks ────────────────────────────────────────────────────────
# A file existing doesn't prove the tool works — that assumption is how a demucs
# breakage once stayed invisible for five days. This runs the worker for real.
# Sets SHOLTO_CHECK_DETAIL to a short line naming the binary it tested (and any problem).

SHOLTO_CHECK_DETAIL=""

# Separate 10 s of generated audio with the built-in worker (--self-test checks that four
# non-empty stem files come out). The first run downloads Meta's htdemucs weights (84 MB).
check_stems() {
    local bin out
    SHOLTO_CHECK_DETAIL=""
    bin=$(deps_find_stems) || { SHOLTO_CHECK_DETAIL="sholto-stems not found beside Sholto"; return 1; }
    SHOLTO_CHECK_DETAIL="$bin"
    info "Verifying stem separation with a real test run (the first run downloads Meta's htdemucs weights, 84 MB)..."
    if out=$("$bin" --self-test 2>&1 | tail -1) && [[ "$out" == self-test\ ok* ]]; then
        SHOLTO_CHECK_DETAIL="$bin — $out"
        return 0
    fi
    SHOLTO_CHECK_DETAIL="$bin (self-test failed: $out)"
    return 1
}

# ── Real-time audio (PipeWire) ───────────────────────────────────────────────
# PipeWire's audio threads only get real-time priority when the user is in the group
# the distro's PipeWire limits file grants it (Ubuntu/Debian: "pipewire", via
# /etc/security/limits.d/25-pw-rlimits.conf; other distros use "audio" or "realtime",
# or rely on rtkit). Without it the sound drops out when the computer is busy.
# The group is read from that file, never assumed.

# Print the group the PipeWire limits file grants rtprio to, or fail when there is none.
deps_rt_group() {
    local g
    g=$(cat /etc/security/limits.d/*pw*rlimits* 2>/dev/null \
        | awk '$1 ~ /^@/ && $3 == "rtprio" { sub(/^@/, "", $1); print $1; exit }')
    [ -n "$g" ] && printf '%s\n' "$g"
}

# Sets SHOLTO_RT_GROUP. Returns 0 = in the group in this session, 1 = not in it,
# 2 = nothing to do here (no limits file or no such group: rtkit does the job),
# 3 = listed in the group but this session predates it (log out and in).
SHOLTO_RT_GROUP=""
deps_rt_status() {
    SHOLTO_RT_GROUP=$(deps_rt_group) || return 2
    getent group "$SHOLTO_RT_GROUP" >/dev/null 2>&1 || return 2
    local me=${USER:-$(id -un)}
    id -nG 2>/dev/null | tr ' ' '\n' | grep -qx "$SHOLTO_RT_GROUP" && return 0
    getent group "$SHOLTO_RT_GROUP" | cut -d: -f4 | tr ',' '\n' | grep -qx "$me" && return 3
    return 1
}

# --verify line. A warning, not a failure: Sholto still plays, it just drops out under load.
deps_check_realtime() {
    deps_rt_status; local rc=$?
    case $rc in
        0) ok "Real-time audio: you are in the '$SHOLTO_RT_GROUP' group, so PipeWire can run real-time" ;;
        1) warn "Real-time audio: you are not in the '$SHOLTO_RT_GROUP' group, so sound can drop out when the computer is busy — fix: sudo usermod -aG $SHOLTO_RT_GROUP \$USER, then log out and back in" ;;
        3) warn "Real-time audio: you were added to the '$SHOLTO_RT_GROUP' group but this session predates it — log out and back in" ;;
        *) info "Real-time audio: no PipeWire real-time group on this system (rtkit is used)" ;;
    esac
    return 0
}

# Installer step: offer to add the user to the group. Asks y/N; with --yes (SHOLTO_ASSUME_YES=1),
# CI, or no terminal it only prints the command and never runs sudo.
deps_offer_realtime() {
    deps_rt_status; local rc=$?
    case $rc in
        0) ok "Real-time audio ready (in the '$SHOLTO_RT_GROUP' group)"; return 0 ;;
        3) info "You are in the '$SHOLTO_RT_GROUP' group already — log out and back in for real-time audio"; return 0 ;;
        2) return 0 ;;
    esac
    local cmd="sudo usermod -aG $SHOLTO_RT_GROUP \$USER"
    info "Music can drop out when the computer is busy unless you are in the '$SHOLTO_RT_GROUP' group (it lets PipeWire run real-time)."
    if [ "${SHOLTO_ASSUME_YES:-0}" = "1" ] || [ -n "${CI:-}" ] || [ ! -t 0 ]; then
        info "Not changing groups automatically. To fix it, run: $cmd"
        return 0
    fi
    local ans=""
    read -r -p "  Add yourself to the '$SHOLTO_RT_GROUP' group now ($cmd)? [y/N] " ans || ans=""
    case "$ans" in
        [yY]|[yY][eE][sS])
            if sudo usermod -aG "$SHOLTO_RT_GROUP" "${USER:-$(id -un)}"; then
                ok "Added to '$SHOLTO_RT_GROUP' — log out and back in for real-time audio to start"
            else
                warn "Could not add you to '$SHOLTO_RT_GROUP'. Run: $cmd"
            fi ;;
        *) info "Skipped. To do it later, run: $cmd" ;;
    esac
    return 0
}

# ── Shared --verify entry point ──────────────────────────────────────────────
# Exits non-zero if a tool the app depends on is broken, so this can be used in
# a health check or CI. Beat detection and stem separation are built in.
#
# Callers must have defined ok/info/warn before sourcing or calling this.
deps_verify() {
    local rc=0

    if check_stems; then ok "stems working  ${DIM}(${SHOLTO_CHECK_DETAIL})${RESET} — test separation produced 4 stems"
    else warn "stems NOT working  (${SHOLTO_CHECK_DETAIL:-unknown}) — stems will be missing"; rc=1; fi

    deps_check_realtime

    return $rc
}
