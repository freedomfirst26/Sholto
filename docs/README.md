# Sholto — the guide

Every part of the screen, what you click, and what you press on the DDJ-FLX4.

**Other pages:** [Install](install.md) · [Features](features.md) · [Decks](deck.md) ·
[Library](library.md) · [Search](search.md) · [Themes](themes.md) · [Waveforms](waveforms.md) ·
[Licence](license.md) · [For developers](developers.md) · [Architecture](architecture/README.md)

![Sholto's main window: the library on top and two decks below, each with a section map and waveform](../pictures/sholto-hero.webp)

## What's on screen

1. **Top bar** — the **Settings** menu, the controller guide icon, and the controller dot. → [below](#top-bar)
2. **Library column headers** — ANALYZED · TAGS · ARTIST · TRACK · BPM · KEY · TIME. → [library.md](library.md#the-columns)
3. **Track list** — every track in your music folder, one row each. → [library.md](library.md)
4. **Section map** — the whole song as coloured blocks: intro, build, drop, breakdown. → [deck.md](deck.md#section-map)
5. **Disc, BPM and stem chips** — the spinning platter, its progress ring, the BPM, and VOX / INST / DRMS. → [deck.md](deck.md#stems)
6. **Track title and key chip** — what's loaded, and its Camelot key. → [deck.md](deck.md#key-chip-and-camelot)
7. **Waveform** — the scrolling track: frequency bands, beatgrid, vocals, loops, markers. → [deck.md](deck.md#waveform)

There are two decks. Deck 1 is the upper pair (4–7), Deck 2 the lower one.

## Top bar

- **Settings → Tour…** (**F1**) — the guided tour: an amber pointer shows each part of the screen and you try the moves. Start it, resume it or replay any chapter. See [features.md](features.md#the-tour).
- **Settings → Theme** — pick a colour theme; each entry shows its own colour swatches. See [themes.md](themes.md).
- **Settings → Layout Wizard…** — try every theme on the whole app, then choose the waveform style (3-BAND or RGB). See [themes.md](themes.md) and [waveforms.md](waveforms.md).
- **Settings → Folders…** — choose the folder Sholto scans for music (**Music folder**) and the folder it keeps the separated stems in (**Analysis folder**). See [library.md](library.md#folders).
- **Settings → Output device…** — choose which sound card or headphones Sholto plays to. Your choice is remembered.
- **Controller icon** — opens the controller guide, a picture of your DDJ-FLX4 with every knob, pad and button explained. See [below](#your-controller).
- **Controller dot** (far right) — green means your DDJ-FLX4 is connected. It turns red and reads **Reconnect USB** when the controller drops off; Sholto keeps trying to reconnect on its own, so if it stays red, unplug and replug the USB cable.

## Your controller

Every knob, pad and button on the DDJ-FLX4 — including the Shift combinations — is
documented in the controller guide: click the controller icon in the top bar for a
picture of your controller with each control explained. With it plugged in, press
anything and the guide lights up the matching control and tells you what it does.

Transport is controller-only: nothing on screen starts, stops, or jumps the music.

## Keyboard at a glance

| Key | What it does |
|---|---|
| *Search's keys* | Everything marked "(search open)" below, plus Enter, ↑ / ↓ and Backspace-to-remove-a-filter in search, is **off by default**: search is mouse-only apart from typing, Esc and Space. Turn them on with `GlanceOptions.KeyboardShortcutsEnabled` |
| **Space** | Open search — tracks ranked by fit against the deck you're not loading into. What you can type: [search.md](search.md) |
| **Shift + 1** / **Shift + 2** (search open) | Load the highlighted track straight onto Deck 1 / Deck 2 |
| **← / →** (search open) | Choose which deck **Enter** loads onto |
| **Tab** (search open) | Switch between the track list and the side list (crates, tags) |
| **Ctrl + L** (search open) | Add the highlighted song, crate or tag to the Track List; search stays open |
| **Alt + 0** to **Alt + 5** | Rate the highlighted song 0 to 5 stars (Track List or search; 0 clears) |
| **Ctrl + Z** | Undo the last load within 10 s: the previous track returns, paused where you left it |
| **↑ / ↓** | Move up and down the track list |
| **1** / **2** | Load the highlighted track onto Deck 1 / Deck 2 |
| **Enter** | Open the actions menu for the highlighted track |
| **P** / **Shift + P** | Play or pause Deck 1 / Deck 2 |
| **M** / **Shift + M** | Drop a marker on Deck 1 / Deck 2 at the current spot |
| **C** / **Shift + C** | Turn headphone cue on or off for Deck 1 / Deck 2, like the controller's headphone buttons |
| **G** | Open the tempo and beatgrid tuner on the deck you're working on |
| **↑ / ↓** (tuner open) | BPM ±0.1 — hold **Shift** for ±1 |
| **← / →** (tuner open) | Slide the grid ±10 ms — hold **Shift** for ±1 beat |
| **Esc** | Close the tuner |
| **F11** | Toggle fullscreen |
| **F1** | The tour: open its menu, or pause it |

## Themes

Sholto ships with eleven colour themes, picked from **Settings → Theme** or tried on
in the **Layout Wizard**. A theme
recolours the whole app — the library, the section map, and the waveform's bands,
grid, playhead, markers and loop. You can write your own and drop it in a folder;
see [themes.md](themes.md).
