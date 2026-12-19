# Sholto - shared definition of the optional GPU pack and the install health checks, Windows edition.
#
# DOT-SOURCED, never run. install-deps.ps1 dot-sources this file, so the pins and
# the health checks exist in one place on Windows. It is the Windows twin of
# sholto-deps.sh: the shared pins below (SHOLTO_GPU_MIN_DRIVER, SHOLTO_GPU_PACK_ID) MUST equal the
# ones there, and WindowsInstallerScriptsTests fails if they drift. The Windows-only artefacts
# (the nupkg and the wheels) have their own pins here. To bump, edit sholto-deps.sh first (the
# reasoning behind every version lives there), copy the value here, then run install-deps.ps1
# and install-deps.ps1 -Verify.
#
# Stem separation is built in (the bundled sholto-stems.exe runs Meta's htdemucs through ONNX
# Runtime: on the CPU everywhere, on an NVIDIA GPU with the optional GPU pack below). Nothing
# here installs Python, uv or torch. Meta's weights (84 MB) are downloaded by the worker on
# first use, on this machine; the NVIDIA libraries are fetched on this machine, never shipped.
#
# NOT TESTED ON WINDOWS: the GPU pack was only run on Linux (2026-12-17); the Windows paths follow
# the same layout (onnxruntime.dll beside onnxruntime_providers_cuda.dll in the pack folder).
#
# Written for Windows PowerShell 5.1 (the one every Windows 10/11 has): no
# PowerShell 7 syntax, ASCII only (5.1 reads a BOM-less UTF-8 file as ANSI), and
# native commands are judged by $LASTEXITCODE, never by ErrorActionPreference Stop
# (5.1 turns a native program's stderr into error records).

$SHOLTO_GPU_MIN_DRIVER = "580"
$SHOLTO_GPU_PACK_ID = "ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40"
$SHOLTO_GPU_WINDOWS_NUPKG_URL = "https://api.nuget.org/v3-flatcontainer/microsoft.ml.onnxruntime.gpu.windows/1.32.0/microsoft.ml.onnxruntime.gpu.windows.1.32.0.nupkg"
$SHOLTO_GPU_WINDOWS_NUPKG_SHA256 = "485c1af4e5719d7336c2f1cdf6d3342a3fcec88d3bad9621e33a283fff77c4c7"
# name|url|sha256
$SHOLTO_GPU_WINDOWS_WHEELS = @(
    "nvidia-cuda-runtime|https://files.pythonhosted.org/packages/37/8c/a1a67a5279c74ee8c81645b7525f20fe9a7470015d5af6c6a0146a9b6977/nvidia_cuda_runtime-13.5.76-py3-none-win_amd64.whl|424d690b162ede9cfca058fb9f48a195d34cd67a424040a75fceb467b5caf9c8",
    "nvidia-nvjitlink|https://files.pythonhosted.org/packages/8c/e0/386cbba6ed9cf24475c44c4e85275c5e3c07fdc7a398c5dc6468cacadb39/nvidia_nvjitlink-13.5.79-py3-none-win_amd64.whl|999db16f69b485ca0ce1c81fbdd28a308137662d8f6585790ab75b49510c83b8",
    "nvidia-cublas|https://files.pythonhosted.org/packages/a9/c8/1cffcc871945b15f841dc38b0667cc9c47581e355765f6a334e5718bdf5f/nvidia_cublas-13.11.0.59-py3-none-win_amd64.whl|d588500dea1bbb55139862456cfb9d869c984ffd408a28f04351a47f19eec3b0",
    "nvidia-cufft|https://files.pythonhosted.org/packages/29/cc/bcf51cdb1086e551c63af58ec0cd2d2bdf97c1e7319f7f751ef7cd028375/nvidia_cufft-12.5.0.65-py3-none-win_amd64.whl|4c14de5c90208d5d50c1e2edaa2be6777d9bc7938974a55add94606c0ce20ef7",
    "nvidia-curand|https://files.pythonhosted.org/packages/49/96/71bef818c70455998976d4d45e1d270e1d231e65fa849c681564600ec2fd/nvidia_curand-10.4.5.76-py3-none-win_amd64.whl|8f74e097b9e3670f5caebf6fe244e89966bbbfb8c1b622da87f0be1b5e9adf1a",
    "nvidia-cudnn-cu13|https://files.pythonhosted.org/packages/72/1f/be49a32a69014d8fb1d11542928deb9bb23c187c8164a3b4d091d33986a4/nvidia_cudnn_cu13-9.29.0.40-py3-none-win_amd64.whl|62d58751d449331dd064c94935a8c89b39c8812b27c10b793e1c457f7a87b0c5"
)

# The pack folder: the worker looks here (or at SHOLTO_GPU_DIR / SHOLTO_GPU_PACK when set).
$SholtoGpuDir = if ($env:SHOLTO_GPU_DIR) { $env:SHOLTO_GPU_DIR } else { Join-Path $env:LOCALAPPDATA "sholto\gpu" }

# The winget package for ffmpeg. The worker decodes through ffmpeg.exe on PATH.
$SholtoFfmpegWingetId = "Gyan.FFmpeg"

# Where the app looks first for tool binaries on Windows.
$SholtoUserBin = Join-Path $env:USERPROFILE ".local\bin"

# Each check sets this to a short line naming the binary it actually tested (and
# any problem), so the installer can print which one it was.
$SHOLTO_CHECK_DETAIL = ""

# -- Output -------------------------------------------------------------------

function Write-SholtoOk([string]$Text) {
    Write-Host "  [ok] " -ForegroundColor Green -NoNewline
    Write-Host $Text
}

function Write-SholtoInfo([string]$Text) {
    Write-Host "  - " -ForegroundColor Cyan -NoNewline
    Write-Host $Text -ForegroundColor DarkGray
}

function Write-SholtoWarn([string]$Text) {
    Write-Host "  [x] " -ForegroundColor Yellow -NoNewline
    Write-Host $Text
}

# -- PATH ---------------------------------------------------------------------

# Rebuild this session's PATH from the registry (Machine, then User), so tools
# installed since the window opened are visible, then keep the user bin folder.
function Update-SholtoSessionPath {
    $machine = [Environment]::GetEnvironmentVariable("Path", "Machine")
    $user = [Environment]::GetEnvironmentVariable("Path", "User")
    $env:Path = (@($machine, $user) | Where-Object { $_ }) -join ";"
    Add-SholtoSessionPath $SholtoUserBin
}

# Put a folder at the front of this session's PATH, once.
function Add-SholtoSessionPath([string]$Folder) {
    $parts = @($env:Path -split ";" | Where-Object { $_ -and ($_.TrimEnd("\") -ne $Folder.TrimEnd("\")) })
    $env:Path = (@($Folder) + $parts) -join ";"
}

# Add a folder to the User PATH in the registry, once, keeping the value's
# REG_EXPAND_SZ type and any %VARIABLES% in it (Environment.SetEnvironmentVariable
# would flatten both). Then nudge Windows to tell running programs, the same way
# astral's uv installer does: set and clear a dummy user variable, which
# broadcasts WM_SETTINGCHANGE.
function Add-SholtoUserPath([string]$Folder) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey("Environment", $true)
    if ($null -eq $key) { return }
    try {
        $raw = [string]$key.GetValue("Path", "", [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        foreach ($p in ($raw -split ";")) {
            if ($p -and ([Environment]::ExpandEnvironmentVariables($p).TrimEnd("\") -eq $Folder.TrimEnd("\"))) { return }
        }
        $new = (@($raw -split ";" | Where-Object { $_ }) + @($Folder)) -join ";"
        $key.SetValue("Path", $new, [Microsoft.Win32.RegistryValueKind]::ExpandString)
    }
    finally { $key.Close() }
    [Environment]::SetEnvironmentVariable("SHOLTO_PATH_REFRESH", "1", "User")
    [Environment]::SetEnvironmentVariable("SHOLTO_PATH_REFRESH", [NullString]::Value, "User")
}

# -- Binary resolution --------------------------------------------------------
# Resolve each tool the way the app resolves it on Windows
# (ExternalToolOptionsFactory.Windows): %USERPROFILE%\.local\bin\<name>.exe first,
# then PATH. A check can then never pass for a binary the app will not run.

# Print the path PATH resolves <name>.exe to, or nothing.
function Find-SholtoOnPath([string]$Name) {
    $cmd = Get-Command "$Name.exe" -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cmd) { return $cmd.Source }
    return $null
}

# Print the path the app would run for <name>, or nothing.
function Find-SholtoTool([string]$Name) {
    $own = Join-Path $SholtoUserBin "$Name.exe"
    if (Test-Path -LiteralPath $own -PathType Leaf) { return $own }
    return Find-SholtoOnPath $Name
}

# Follow a symbolic link (winget's WinGet\Links entries are symlinks) to the real
# file. A path that is not a link comes back unchanged.
function Resolve-SholtoRealPath([string]$Path) {
    $item = Get-Item -LiteralPath $Path -ErrorAction SilentlyContinue
    if ($null -eq $item -or -not $item.LinkType) { return $Path }
    $target = @($item.Target) | Select-Object -First 1
    if (-not $target) { return $Path }
    if (-not [IO.Path]::IsPathRooted($target)) { $target = Join-Path (Split-Path -Parent $Path) $target }
    return $target
}

# Print the real ffmpeg.exe (behind any WinGet\Links symlink), or nothing. Falls
# back to winget's package folder, for a fresh install whose link or PATH entry
# this session cannot see yet.
function Find-SholtoFfmpeg {
    $onPath = Find-SholtoOnPath "ffmpeg"
    if ($onPath) { return Resolve-SholtoRealPath $onPath }
    $packages = Join-Path $env:LOCALAPPDATA "Microsoft\WinGet\Packages"
    if (Test-Path -LiteralPath $packages) {
        $found = Get-ChildItem -LiteralPath $packages -Directory -Filter "$SholtoFfmpegWingetId*" -ErrorAction SilentlyContinue |
            ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Recurse -Filter "ffmpeg.exe" -ErrorAction SilentlyContinue } |
            Select-Object -First 1
        if ($found) { return $found.FullName }
    }
    return $null
}

# -- The GPU pack ---------------------------------------------------------------

# Print the NVIDIA driver's major version, or nothing when there is no working NVIDIA driver.
function Get-SholtoGpuDriver {
    $smi = Get-Command "nvidia-smi.exe" -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $smi) { return $null }
    $line = (& $smi.Source --query-gpu=driver_version --format=csv,noheader 2>$null | Select-Object -First 1)
    if ($LASTEXITCODE -ne 0 -or -not $line) { return $null }
    $major = ([string]$line).Trim().Split(".")[0]
    if ($major -match '^\d+$') { return [int]$major }
    return $null
}

function Test-SholtoGpuPackInstalled {
    $marker = Join-Path $SholtoGpuDir "PACK-ID"
    if (-not (Test-Path -LiteralPath $marker)) { return $false }
    return ((Get-Content -LiteralPath $marker -Raw).Trim() -eq $SHOLTO_GPU_PACK_ID)
}

# Download one file and check its SHA-256. Returns $true when it matches.
function Get-SholtoVerifiedFile([string]$Url, [string]$Sha256, [string]$Dest) {
    Invoke-WebRequest -Uri $Url -OutFile $Dest -UseBasicParsing -ErrorAction Stop
    $got = (Get-FileHash -LiteralPath $Dest -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($got -ne $Sha256) { Write-SholtoWarn "checksum mismatch for $(Split-Path -Leaf $Url) (got $got, expected $Sha256)"; return $false }
    return $true
}

# Copy the entries of a zip whose full name matches the regex into a folder, flat.
function Expand-SholtoZipFlat([string]$Zip, [string]$Pattern, [string]$Folder) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($Zip)
    try {
        foreach ($entry in $archive.Entries) {
            if ($entry.Name -and ($entry.FullName -match $Pattern)) {
                [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $Folder $entry.Name), $true)
            }
        }
    }
    finally { $archive.Dispose() }
}

# Install the optional GPU pack when an NVIDIA GPU with a new enough driver is present. Never fatal:
# without the pack the worker separates on the CPU.
function Install-SholtoGpuPack {
    $driver = Get-SholtoGpuDriver
    if ($null -eq $driver) { Write-SholtoInfo "No NVIDIA GPU driver found - stems will be separated on the CPU (the GPU pack is optional)."; return }
    if ($driver -lt [int]$SHOLTO_GPU_MIN_DRIVER) { Write-SholtoInfo "NVIDIA driver $driver is older than $SHOLTO_GPU_MIN_DRIVER (CUDA 13) - stems will be separated on the CPU."; return }
    if (Test-SholtoGpuPackInstalled) { Write-SholtoOk "GPU pack already installed ($SholtoGpuDir)"; return }

    Write-SholtoInfo "Installing the GPU pack (about 2 GB: ONNX Runtime CUDA provider, CUDA 13 and cuDNN 9, from NVIDIA's and Microsoft's own feeds)..."
    $tmp = New-SholtoTempFolder
    try {
        $stage = Join-Path $tmp "stage"
        New-Item -ItemType Directory -Path $stage -Force | Out-Null
        $nupkg = Join-Path $tmp "ort.nupkg"
        if (-not (Get-SholtoVerifiedFile $SHOLTO_GPU_WINDOWS_NUPKG_URL $SHOLTO_GPU_WINDOWS_NUPKG_SHA256 $nupkg)) { throw "ONNX Runtime CUDA provider" }
        Expand-SholtoZipFlat $nupkg '^runtimes/win-x64/native/onnxruntime(_providers_cuda|_providers_shared)?\.dll$' $stage
        Remove-Item -LiteralPath $nupkg -Force
        foreach ($entry in $SHOLTO_GPU_WINDOWS_WHEELS) {
            $name, $url, $sha = $entry.Split("|")
            Write-SholtoInfo $name
            $wheel = Join-Path $tmp "$name.whl"
            if (-not (Get-SholtoVerifiedFile $url $sha $wheel)) { throw $name }
            Expand-SholtoZipFlat $wheel '^nvidia/[^/]+/bin/[^/]+\.dll$' $stage
            Remove-Item -LiteralPath $wheel -Force
        }
        Set-Content -LiteralPath (Join-Path $stage "PACK-ID") -Value $SHOLTO_GPU_PACK_ID -Encoding Ascii
        if (Test-Path -LiteralPath $SholtoGpuDir) { Remove-Item -LiteralPath $SholtoGpuDir -Recurse -Force }
        New-Item -ItemType Directory -Path (Split-Path -Parent $SholtoGpuDir) -Force | Out-Null
        Move-Item -LiteralPath $stage -Destination $SholtoGpuDir
        Write-SholtoOk "GPU pack installed at $SholtoGpuDir"
    }
    catch { Write-SholtoWarn "GPU pack: $($_.Exception.Message) failed - stems stay on the CPU" }
    finally { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}

# -- Functional checks --------------------------------------------------------
# A file existing does not prove the tool works. This runs the worker for real.

function New-SholtoTempFolder {
    $dir = Join-Path ([IO.Path]::GetTempPath()) ("sholto-check-" + [guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    return $dir
}

# Separate 10 s of generated audio with the built-in worker (--self-test checks that four non-empty
# stem files come out). The first run downloads Meta's htdemucs weights (84 MB).
function Test-SholtoStems {
    $script:SHOLTO_CHECK_DETAIL = ""
    $bin = Join-Path $PSScriptRoot "sholto-stems.exe"
    if (-not (Test-Path -LiteralPath $bin -PathType Leaf)) { $script:SHOLTO_CHECK_DETAIL = "sholto-stems.exe not found beside Sholto"; return $false }
    $script:SHOLTO_CHECK_DETAIL = $bin
    Write-SholtoInfo "Verifying stem separation with a real test run (the first run downloads Meta's htdemucs weights, 84 MB)..."
    $last = (& $bin --self-test 2>&1 | Select-Object -Last 1)
    if ($LASTEXITCODE -eq 0 -and "$last" -like "self-test ok*") { $script:SHOLTO_CHECK_DETAIL = "$bin - $last"; return $true }
    $script:SHOLTO_CHECK_DETAIL = "$bin (self-test failed: $last)"
    return $false
}

# -- Shared -Verify entry point -----------------------------------------------
# Returns 1 if a tool the app depends on is broken, else 0. Beat detection and stem separation are
# built in. With -NoStems the stem check is reported only.
function Invoke-SholtoDepsVerify([switch]$NoStems) {
    $rc = 0

    if (Test-SholtoStems) { Write-SholtoOk "stems working  ($SHOLTO_CHECK_DETAIL) - test separation produced 4 stems" }
    elseif ($NoStems) { Write-SholtoInfo "stems not working  ($SHOLTO_CHECK_DETAIL) - fine with -NoStems, stems are off" }
    else { Write-SholtoWarn "stems NOT working  ($(if ($SHOLTO_CHECK_DETAIL) { $SHOLTO_CHECK_DETAIL } else { 'unknown' })) - stems will be missing"; $rc = 1 }

    return $rc
}
