<img src="pictures/sholto-icon.svg" width="120" align="right" alt="Sholto"/>

# Sholto

DJ software for mixing your own music — a free alternative to Rekordbox and Serato.

[![Download the latest release](https://img.shields.io/github/v/release/freedomfirst26/sholto?label=Download&style=for-the-badge)](https://github.com/freedomfirst26/sholto/releases/latest) [![Website](https://img.shields.io/badge/Website-freedomfirst26.github.io%2Fsholto-1f6feb?style=for-the-badge)](https://freedomfirst26.github.io/sholto/)

**▶ [See Sholto in action on its website](https://freedomfirst26.github.io/sholto/)**

[![Sholto in The Birthday Massacre theme — two real tracks loaded on two decks, with section maps, 3-BAND waveforms and spinning discs](pictures/sholto-hero.webp)](https://freedomfirst26.github.io/sholto/)

## Features

| Feature | What it does |
|---|---|
| **3-BAND waveform** | Bass blue, mids amber, highs white, so every kick and drop stands out. |
| **Section map** | The whole song as coloured blocks (intro, build, drop, breakdown) with phrase lines every 8, 16 and 32 bars. |
| **Beat, tempo and key** | Finds the BPM, downbeats and key (with Camelot code) of every track, on your own computer. |
| **Magnalock and BEAT SYNC** | Bring two tracks close and the beats snap together, or press BEAT SYNC to lock them. |
| **Stems, built in** | Splits each track into vocals, instrumental and drums. Two ways to play them: press the SAMPLER pads to switch each stem on and off, or hold SHIFT and turn the EQ knobs to fade them. |
| **DDJ-FLX4, drawn on screen** | Plug in a Pioneer DDJ-FLX4 and it works; the on-screen guide explains every control. |
| **Search, crates and tags** | Find a track by name, initials, BPM, key, tag or crate; group tracks into crates and label them with tags. |
| **Mixing** | Beat loops, 3-band EQ, a filter knob and headphone cue on each deck. |
| **Themes** | Eleven colour themes, tried on the whole app in the Layout Wizard before you keep one. |
| **Your files** | Plays mp3, FLAC, WAV, AIFF and M4A. |

**[Everything Sholto does →](docs/features.md)**

## Install

**You need:** 64-bit Linux (Ubuntu, Mint, Pop!_OS or Debian).
The Pioneer DDJ-FLX4 is the only controller supported today, and it is optional; everything works from the mouse and keyboard.

### Linux

#### Step 1: Install

**One command** — downloads the latest release into `~/sholto`, installs the tools it
needs (asks for your password once), adds Sholto to your app menu and starts it.
Run it again to update.

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
```

**Or by hand** — download `sholto-vX.Y.Z-linux-x64.tar.gz` from the
[latest release](https://github.com/freedomfirst26/sholto/releases/latest), then:

```bash
mkdir -p ~/sholto
tar -xzf ~/Downloads/sholto-*-linux-x64.tar.gz -C ~/sholto
cd ~/sholto
./sholto-setup
./Sholto
```

`./sholto-setup` installs the tools Sholto needs; run it again any time to re-check them.

#### Step 2: Run it

Open **Sholto** from your app menu, or run it in a terminal:

```bash
~/sholto/Sholto
```

(Installed by hand? The app-menu entry is only added by the one-command install.)

No .NET needed — the download is self-contained. If the music drops out when your
computer is busy, the installer will offer to add you to the PipeWire real-time group
(then log out and back in); see [docs/install.md](docs/install.md).

**GPU pack (optional, NVIDIA only):** the installer offers a download of about 2.1 GB (CUDA and cuDNN) that makes stem separation and beat finding much faster. Without it everything still works on the processor. Stems run natively (htdemucs through ONNX Runtime); Meta's weights are downloaded the first time you split a track.

**Or build from source:**

```bash
git clone https://github.com/freedomfirst26/sholto.git
cd Sholto
bash install.sh
dotnet run -c Release --project src/Sholto.Host
```

More options, what gets installed, and how to check it all works: [docs/install.md](docs/install.md).

## Make it yours

![The same two decks in four themes: The Birthday Massacre, Classic, Aphex Twin and Type O Negative](pictures/themes-montage.webp)

Eleven themes recolour the library, key chips, section names and decks; the waveform keeps its colours. Or [write your own](docs/themes.md).

![The Layout Wizard trying themes on, one after another, while the app behind it changes colour](pictures/theme-tryon.webp)

Try every theme on the whole app before you keep it: **Settings ▸ Layout Wizard…**

## The 3-BAND waveform

![A real track in the 3-BAND waveform: blue kicks with hard fronts, amber mids, white highs](pictures/waveform-3band.webp)

Rekordbox's 3-BAND: bass blue, mids amber, highs white, every kick a blue block with a hard front. [More](docs/waveforms.md).

## Magnalock: beats that snap together

![Two real tracks on the same downbeat: green marks on the beat and a chain-link icon between the decks](pictures/magnet-snap.webp)

Bring two tracks close and the jog wheel holds on the beat; let go and they lock. Nothing to arm. That is **Magnalock**. [How it works](docs/deck.md#magnalock).

**Known limitation.** Sholto's beat grids assume a constant tempo: each track gets one BPM, fitted as a straight line through its beats. Sync (Magnalock and BEAT SYNC) matches tempo and beat phase once. Once locked, the decks stay together until you take one back, but the grid itself is one tempo, so electronic tracks produced to a fixed grid stay locked. Tracks with a live drummer (disco, funk, rock) wander in tempo and will drift, and need nudging by hand. Rekordbox handles these with a "dynamic" beat grid; Sholto has no equivalent yet.

## Stems on the EQ knobs

![Deck 1 with SHIFT held: turning HI fades the vocals out and back, turning LOW fades the drums out and back, and the chips under the disc follow](pictures/stem-eq.webp)

Every track is split into vocals, instrumental and drums. Hold **SHIFT** and the deck's EQ knobs become stem faders: HI rides the vocals, MID the instrumental, LOW the drums. Centre is full level, all the way left is silent. [Stems](docs/deck.md#stems).

## Your controller, drawn on screen

![The controller guide — the DDJ-FLX4 drawn on screen with the jog wheel selected, and a panel explaining every way of using it](pictures/sholto-faceplate.webp)

Plug in a **Pioneer DDJ-FLX4** (the only controller supported today) and it just works. Click any control, or press it on the real thing, to see what it does.

## And the rest

Beat, tempo and key detection · stem separation, built in (drop the vocal, keep the drums) ·
[search](docs/search.md) by name, initials, BPM, key, tag or crate · loops, EQ, filter, headphone cue · mp3, FLAC,
WAV, AIFF and M4A. **[Everything Sholto does →](docs/features.md)**

Runs on **Linux** (64-bit) with the **DDJ-FLX4** today. Other controllers are not supported yet; more controllers are planned.

## Documentation

[The guide](docs/README.md) — every part of the screen and every key ·
[Features](docs/features.md) · [Install](docs/install.md) · [Themes](docs/themes.md) ·
[Waveforms](docs/waveforms.md) · [Decks](docs/deck.md) · [Library](docs/library.md) ·
[What's new](CHANGELOG.md)

## Licence

From v1.4.0 Sholto is free and open source under the
[GNU GPL, version 3 or later](LICENSE) (GPL-3.0-or-later), and **free for everyone**,
including paid gigs, streaming, teaching, and clubs or bars running it for their DJs.
If you want to ship it, or something built from it, without following the GPL, a
commercial licence is available: open a GitHub issue or discussion titled "Commercial licence" at
<https://github.com/freedomfirst26/sholto/issues>. Earlier releases keep the licence they
shipped with (v1.1.0 to v1.3.0: PolyForm Shield 1.0.0; v0.1.0 and v0.2.0: PolyForm Noncommercial 1.0.0 with a free grant for
individuals; v0.3.0 and v1.0.0: Business Source License 1.1). Copyright notice: [NOTICE](NOTICE). In plain words:
[docs/license.md](docs/license.md). Name and logo: [TRADEMARKS.md](TRADEMARKS.md). Beats are found by [Beat This!](https://github.com/CPJKU/beat_this) (Foscarin, Schlüter and Widmer, ISMIR 2024), whose code and
model weights are MIT, so paid gigs are fine. Sholto runs it inside the app with its own C# code and the MIT-licensed weights. Third-party components and their licences:
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

---

For developers: [code layout, building and contributing](docs/developers.md).
