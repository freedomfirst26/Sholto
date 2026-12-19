# Sholto - install ONLY the runtime tools the app needs on Windows, for people
# running the prebuilt Windows release. No .NET SDK, no build, no admin rights.
# The Windows twin of install-deps.sh. Safe to re-run: each step is skipped when
# its tool already works.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File install-deps.ps1
#   powershell -NoProfile -ExecutionPolicy Bypass -File install-deps.ps1 -Verify
#
#   -Verify   only run the checks; exit 1 if stem separation (unless
#             -NoStems) is broken
#   -NoStems  do not fail -Verify when stem separation is broken
#   -NoGpu    skip the optional GPU pack (stems then run on the CPU)
#
# Windows PowerShell 5.1, ASCII only - see the header of sholto-deps.ps1.
param(
    [switch]$Verify,
    [switch]$NoStems,
    [switch]$NoGpu
)

[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$ProgressPreference = "SilentlyContinue"

# -- Shared tool definitions --------------------------------------------------
# Pins and health checks live in sholto-deps.ps1, which ships next to this file.
$depsFile = Join-Path $PSScriptRoot "sholto-deps.ps1"
if (-not (Test-Path -LiteralPath $depsFile)) {
    Write-Host "  [x] sholto-deps.ps1 is missing from $PSScriptRoot - extract the release zip again." -ForegroundColor Yellow
    exit 1
}
. $depsFile

$rerun = "powershell -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $PSScriptRoot 'install-deps.ps1')`""

# Tools installed since this window opened are only in the registry: start from it.
Update-SholtoSessionPath

if ($Verify) {
    Write-Host ""
    Write-Host "Sholto" -ForegroundColor Blue -NoNewline
    Write-Host " - verify" -ForegroundColor DarkGray
    exit (Invoke-SholtoDepsVerify -NoStems:$NoStems)
}

Write-Host ""
Write-Host "Sholto" -ForegroundColor Blue -NoNewline
Write-Host " - runtime dependencies" -ForegroundColor DarkGray

# 1. ffmpeg - the shared build, from winget, only when there is none on PATH.
if (-not (Find-SholtoOnPath "ffmpeg")) {
    if (-not (Get-Command "winget.exe" -CommandType Application -ErrorAction SilentlyContinue)) {
        Write-SholtoWarn "ffmpeg is not installed, and winget (which installs it) is missing."
        Write-SholtoWarn "Install 'App Installer' from the Microsoft Store, then run this again:"
        Write-SholtoWarn "  $rerun"
        Write-SholtoWarn "Or install a shared ffmpeg build yourself: https://ffmpeg.org/download.html"
        exit 1
    }
    Write-SholtoInfo "Installing ffmpeg (shared build) with winget..."
    & winget install --id $SholtoFfmpegWingetId -e --accept-source-agreements --accept-package-agreements
    # winget's exit codes include "already installed"; whether ffmpeg is now
    # findable is the real test, just below.
    Update-SholtoSessionPath
}
$ffmpeg = Find-SholtoFfmpeg
if (-not $ffmpeg) {
    Write-SholtoWarn "ffmpeg could not be installed. Install a shared ffmpeg build (https://ffmpeg.org/download.html),"
    Write-SholtoWarn "put its bin folder on your PATH, then run this again:"
    Write-SholtoWarn "  $rerun"
    exit 1
}
# The worker finds ffmpeg on PATH, so its real bin folder has to be on PATH.
$ffmpegBin = Split-Path -Parent $ffmpeg
Add-SholtoUserPath $ffmpegBin
Add-SholtoSessionPath $ffmpegBin
Write-SholtoOk "ffmpeg  ($ffmpeg)"

# 2. GPU pack - OPTIONAL. The CUDA libraries that let stem separation use an NVIDIA GPU. Stems are
#    built in and work on the CPU without it. Skipped with -NoGpu.
if ($NoGpu) {
    Write-SholtoInfo "GPU pack skipped (-NoGpu)"
}
else {
    Install-SholtoGpuPack
}

Write-Host ""
Write-SholtoOk "Done."
exit 0
