# Installing Sholto

Sholto runs on **64-bit Linux**. The
installers support **Ubuntu, Mint, Pop!_OS and Debian**. Windows is on the way, along with more controllers.

- [Linux](#linux) — three ways to get it. Pick one.
- [Run it](#run-it) — how to start Sholto after it is installed.

## Linux

Install first (pick one option), then see [Run it](#run-it).

### Option 1 — one command (easiest)

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
```

That downloads the latest release into `~/sholto`, installs the runtime tools it
needs (ffmpeg and a couple of system libraries — it will ask for your
password once), adds Sholto to your app menu, and launches it. Run the same command again later to update.
Set `SHOLTO_DIR=/somewhere` to install elsewhere, or add `--no-run` to install
without launching:

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash -s -- --no-run
```

Prefer to see what you're running first? Download the script, read it, then
`bash get-sholto.sh`.

### Option 2 — download the release yourself

The binary is **self-contained — you don't need .NET installed.**

1. Download `sholto-vX.Y.Z-linux-x64.tar.gz` from the
   [**latest release**](https://github.com/freedomfirst26/sholto/releases/latest).
2. Unpack it into a folder of its own — the archive has no top-level folder, so
   make one:

   ```bash
   mkdir -p ~/sholto
   tar -xzf ~/Downloads/sholto-*-linux-x64.tar.gz -C ~/sholto
   ```

3. Install the runtime tools once (asks for your password):

   ```bash
   cd ~/sholto
   bash install-deps.sh
   ```

4. Run it:

   ```bash
   ./Sholto
   ```

**Real-time audio (Linux).** For the music to hold up while the computer is busy, PipeWire's
audio threads need real-time priority, which on Ubuntu and Debian means being in the
`pipewire` group (other distros use `audio` or `realtime`; the installer reads the right
one from PipeWire's limits file). `install-deps.sh` checks this and, if you are not in
the group, explains it and asks before running `sudo usermod -aG <group> $USER`. Log out
and back in afterwards. With `--yes` (or in CI, or with no terminal) it only prints the
command and never runs sudo. `bash install-deps.sh --verify` reports it too, and
Sholto's system report (the status dot) has a **Real-time audio** line with the exact command.

The archive holds the `Sholto` program, `README.md`, `LICENSE`, `NOTICE`, `TRADEMARKS.md`, `THIRD-PARTY-NOTICES.md`, `docs/license.md`, `install-deps.sh`,
`sholto.png` (the app-menu icon), `sholto-deps.sh` (the tool versions and checks `install-deps.sh` uses) and
`get-sholto.sh`.

### Option 3 — build from source

```bash
git clone https://github.com/freedomfirst26/sholto.git
cd Sholto
bash install.sh
dotnet run -c Release --project src/Sholto.Host
```

`install.sh` sets up everything Sholto needs — including .NET and all the tools
below — and is safe to re-run. It works on modern Ubuntu, Mint, Pop!_OS, and
Debian.

## Run it

Open **Sholto** from your app menu (added by the one-command install), or run this in a terminal:

```bash
~/sholto/Sholto
```

If you installed elsewhere, use that folder instead (`$SHOLTO_DIR/Sholto`).

## First run

On startup Sholto scans your music folder (change it in **Settings → Music
folder…**). Highlight a track and press **1** or **2** on the keyboard, or
**LOAD 1** / **LOAD 2** on the controller, to load it onto a deck. See
[the guide](README.md) for everything on screen.

**Your controller** — a **Pioneer DDJ-FLX4** is picked up automatically when you
plug it in; a green dot in the top bar means it's connected (red means reconnect
the USB), and it reconnects on its own if it drops. You don't need one —
everything works from the mouse and keyboard.

## What it needs

`install.sh` (and `install-deps.sh` for the prebuilt binary) installs all of this
for you on Ubuntu / Mint / Pop!_OS / Debian. On another distro, install the equivalents:

**Required**
- **.NET 10** — to build and run Sholto from source. The prebuilt binary does
  not need it.
- **ffmpeg** — decodes your audio for the beat detector, and also decodes
  M4A/AAC files for playback.
- **The beat model** (built in) — Sholto finds beats itself, with no extra program to
  install. It uses the trained Beat This! model, which is MIT-licensed, so it's fine
  at paid gigs. The model file (about 81 MB) comes in the `models/` folder of the
  release download. If it's missing, Sholto downloads it the first time you analyse a
  track and checks it; with no internet the system report says so. To fetch it by hand,
  run `just beat-model` or save `beat-this-final0.sbm` from the `models-v1` release
  into `~/.local/share/sholto/models`.
- On Linux, being in the PipeWire real-time group (see **Real-time audio** above), so
  the sound doesn't drop out under load. Not required to run; the installer offers it.
- A normal **Linux desktop** (X11 or Wayland) and a working **sound system**
  (PipeWire, PulseAudio, or ALSA).

**Optional** — Sholto runs fine without these, you just lose that one feature:
- **The GPU pack** — on a PC with an NVIDIA graphics card (driver 580 or newer), about 2 GB
  of NVIDIA's CUDA libraries that make stem separation several times faster than on the
  processor. It also speeds up beat detection about 15x. Without it Sholto still separates stems
  and finds beats, on the processor.

**Stem separation is built in** — no extra program to install. The first time Sholto separates a
track it downloads Meta's htdemucs weights (84 MB) from Meta's own server and prepares them on
your computer; after that it works offline. Sholto does not host or bundle those weights.

**Checking they actually work.** Run `bash install.sh --verify` (or `bash install-deps.sh --verify`
if you're on the prebuilt binary) and Sholto will run the
stem separator for real on a short test clip, rather than just checking the program is there. It tells
you if it is broken and what you lose without it.

## What Sholto is built on

Sholto doesn't try to invent beat detection or stem separation from scratch —
those are hard research problems, and there are people who have spent careers on
them. It stands on their work and concentrates on being a good instrument to play.

Two very different kinds of borrowing are going on here, and the difference
matters.

**Beat detection and stem separation** are built into Sholto: it runs the Beat This! network (see below) inside the app, and the Demucs network through its own bundled stem separator, so there is no beat or stem program to install.

**Programs Sholto runs** — separate applications that Sholto starts, hands a file
to, and waits for. They are installed alongside Sholto rather than inside it. If
one is missing or broken, Sholto keeps working and you lose only that feature.

| Program | What it does for you | Without it |
|---|---|---|
| **ffmpeg** | The universal audio translator. Converts M4A/AAC files into something Sholto can play, and prepares audio for the beat detector. | M4A/AAC files won't load. |

**Libraries built into Sholto** — code compiled into the app itself. You never
install these separately; they arrive with it.

| Library | What it does for you |
|---|---|
| **Avalonia** | Draws the entire interface — decks, waveforms, library, every control. It's what lets Sholto look the same on any Linux desktop. |
| **SoundFlow** | Pushes audio out to your speakers, and is what makes the pitch and tempo changes sound right rather than chipmunky. |
| **NAudio** + **NLayer** | Read WAV, FLAC and MP3 files and turn them into the samples the decks play. |
| **z440.atl.core** | Reads the artist, title, album and artwork embedded in your files, so the library list isn't just filenames. |
| **SQLite** + **Entity Framework Core** | Remember everything between sessions — your analysed tracks, cue points, crates, tags and ratings. |
| **Demucs (htdemucs)** + **ONNX Runtime** | Splits a finished track back into four separate recordings — drums, bass, vocals, everything else — so you can drop the vocal out of one track while keeping its drums. Sholto's own code runs the network; the weights are Meta's and are downloaded on your computer, never bundled. Credit: Rouard, Massa and Défossez, Hybrid Transformers for Music Source Separation (ICASSP 2023), https://github.com/adefossez/demucs. |
| **Beat This!** (model weights) | Listens to a track and works out where every beat and every bar starts, the foundation sync, looping, the grid on the waveform and quantised cues stand on. Sholto's own C# code runs the network; the trained weights are the authors' (MIT). Credit: Francesco Foscarin, Jan Schlüter and Gerhard Widmer, Beat This! (ISMIR 2024), https://github.com/CPJKU/beat_this. |

**A note for anyone licensing Sholto commercially.** The programs in the first
table are deliberately kept at arm's length — Sholto launches them as separate
processes and talks to them through files and command output. None of their code
is linked into Sholto. See [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).
Beat This!, which finds the beats, is MIT-licensed for both its code and its trained
model; Sholto ships its own C# implementation of the network together with the
converted weights and the MIT licence text.
