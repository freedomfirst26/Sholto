build:
    dotnet build

# Fetch the converted Beat This! weights (81 MB) that beat detection needs, and check their SHA-256.
# Saved where Sholto looks for them: ~/.local/share/sholto/models (Windows: %LOCALAPPDATA%\sholto\models).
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

run:
    dotnet run --project src/Sholto.Host/Sholto.Host.csproj

watch:
    dotnet watch --project src/Sholto.Host/Sholto.Host.csproj run
