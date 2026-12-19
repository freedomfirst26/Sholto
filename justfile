build:
    dotnet build

# Fetch the converted Beat This! weights (81 MB) that beat detection needs, and check their SHA-256.
# Saved where Sholto looks for them: ~/.local/share/sholto/models.
beat-model:
    #!/usr/bin/env bash
    set -euo pipefail
    dir="${XDG_DATA_HOME:-$HOME/.local/share}/sholto/models"
    mkdir -p "$dir"
    curl -fL --progress-bar -o "$dir/beat-this-final0.sbm.part" https://github.com/freedomfirst26/sholto/releases/download/models-v1/beat-this-final0.sbm
    echo "a26f6d9bf7c1269062eaafc7b37515f6eae7923e09647a0c991696bdd951cf5e  $dir/beat-this-final0.sbm.part" | sha256sum -c -
    mv "$dir/beat-this-final0.sbm.part" "$dir/beat-this-final0.sbm"
    echo "Saved $dir/beat-this-final0.sbm"

test:
    dotnet test

# Run one test project by folder name, e.g. just test-project Sholto.App.Audio.Tests
test-project name:
    dotnet test tests/{{name}}

# Quick run: no wall-clock Timing tests, and none of the slow Golden / BeatTracking assemblies
test-fast:
    #!/usr/bin/env bash
    set -euo pipefail
    for p in tests/*Tests; do
        case "$p" in *Golden*|*BeatTracking*) continue;; esac
        dotnet test "$p" --filter "Category!=Timing"
    done

run:
    dotnet run --project src/Sholto.Host/Sholto.Host.csproj

watch:
    dotnet watch --project src/Sholto.Host/Sholto.Host.csproj run
