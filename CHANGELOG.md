# Changelog

Release notes for Sholto. The **Unreleased** section collects everything since
the last tag; when we cut a release it becomes that version's notes and is
pasted into the GitHub Release. Written for DJs, not developers — say what
changed at the decks, not which class moved.

## Unreleased

### New

- **A guided tour.** The first time Sholto starts it offers a short tour: an amber pointer shows each part of the screen, you try the moves, and the controller chapter lights the real buttons as you press them. Press F1, or pick Settings ▸ Tour…, to pause, resume or replay any chapter.
- **The system report now shows how close the audio came to dropping out.** Click the status dot after a set: it lists how long the audio callbacks took (typical, 99th percentile, worst) against the 20 ms deadline, how many went over it, and how often the audio woke up late.

### Improved

- **Phrase markers no longer land 4 bars late after an odd-length breakdown.** A drop or breakdown now stays on the bar where the music changes (at most 2 bars of nudging to the beat of the phrase), including changes that fall half a phrase off the usual 8-bar lines.
- **Every popup now closes the same way: Esc, a click outside it, or its close button.** The track actions menu, the tag editor and the audio output picker now share the look of the other popups, with a visible close button. When Sholto itself asks for an output device (first start, or your device is unplugged), a click outside does nothing: pick one or press Cancel.
- **The installer retries a dropped download and leaves your old GPU pack alone if one fails.** It checks every GPU pack file before using it, so a broken download never leaves a half-installed pack behind.
- On Windows, the audio thread now gets the system's pro-audio priority, so the decks hold up better when the PC is busy.
- On Windows, track analysis runs at low priority and pauses while a deck plays, as it already did on Linux.
- On Windows, the CPU and memory dot in the top bar now shows.
- On Windows, Sholto now follows the system's Animation effects switch.

### Housekeeping

- **Windows builds return as a preview.** Each release again ships a Windows download, and one installer, `sholto-setup`, now installs Sholto on Linux and Windows alike (on Windows, one PowerShell line; see the install guide); the DDJ-FLX4 works over Windows MIDI, stems separate on Windows too, and your library lives in your Windows app-data folder. Still being checked on real decks: that the headphone cue stays off the master speakers on Windows.
  - When the DDJ-FLX4 opens, Sholto checks how Windows has set up its four output channels and writes to its log whether the headphone cue might leak into the master. If it does, start Sholto with SHOLTO_AUDIO_SHARE_MODE=exclusive to take the controller for Sholto alone. If Windows refuses, Sholto carries on in normal mode, never silence.
- A developer test tool can play a tone on one output channel at a time, to check which socket each channel reaches.

## v1.4.2 — 2026-12-18

### Added

- **The installer puts Sholto in your app menu.**

### Changed

- **The website, README and install guide say how to run Sholto after installing.**

### Fixed

- **The one-line installer no longer fails when run without a terminal.**

## v1.4.1 — 2026-12-18

### Fixed

- **The window could stay blank on start with some NVIDIA drivers.** Sholto no longer uses Vulkan by default. Set SHOLTO_RENDERER=vulkan to opt back in.

## v1.4.0 — 2026-12-18

### Licence

- **Sholto is now GPL-3.0-or-later**, with a commercial licence available for those who want to ship it on other terms. This applies from v1.4.0; v1.1.0 to v1.3.0 were released under PolyForm Shield 1.0.0 (earlier releases under the licences listed in docs/license.md). Using Sholto is still free for everyone, paid gigs included.

## v1.3.0 — 2026-12-17

### New

- **Stem separation is built in.** There is no separate program to install any more: the first time you split a track, Sholto downloads Meta's separation weights (84 MB) and prepares them on your computer. On a PC with an NVIDIA card and the optional GPU pack (about 2 GB, offered by the installer) a song takes about ten seconds; without it, a minute or two on the processor.
- **Stems status on the deck.** Under the disc, a small chip shows where stem separation is (queued, separating with a percentage, loading, failed, or not installed) until the stem buttons appear. The track list's progress bar also keeps running while the stems load, instead of stopping early.
- **Vocal clash warning.** When both decks' vocals will overlap, that stretch is hatched in red on both waveforms and a badge between the decks counts down to it; a pulsing red frame shows while it is happening. A muted vocal shows as a dashed outline, and a deck without its stems analysed shows a grey "no vocal map" chip.
- **Star ratings.** Every song can have 0 to 5 stars, in a Rating column in both the Track List and the search results. Click a star to rate it, click the same star again to clear it; Alt 0 to Alt 5 rates the highlighted song, and "Rate…" in a song's actions menu waits for a number 0 to 5. Click the RATING heading to sort (unrated songs go last). Ratings are kept in Sholto's library, not written to your files; a rating already in a file (MP3 POPM) is picked up on scan when the song has none yet.
- **Search has columns.** Artist, Track, Genre, BPM, Key and Time each get their own column; click a heading to sort (again to flip), drag the dividers to resize (double-click a divider to reset; widths are remembered). Typing a new search returns to best match first.
- **Send all search results to the Track List.** A list button beside the result count (or Ctrl Shift L, or "Add all results to Track List" in a song's actions menu) adds every result in the order shown, skipping songs already there, and says how many it added. A big "Add all N to Track List" button also sits at the bottom right of the panel.
- **Make crates and tags from search.** A "+" beside CRATES and TAGS in the side list makes an empty one (type a name, Enter to create, Esc to cancel). A song's new "..." key (or Ctrl Enter) opens its actions menu, which now has "New crate…" and "New tag…" that make one and put that song in it.
- **The search grows with the window.** On a big or full-screen window the search panel fills about 90% of the width and 85% of the height, and Artist and Track take the extra room.
- **The Track List has a Genre column** and sorts by any column heading: Artist, Track, Genre, BPM, Key or Time. Click again to flip the direction; an arrow shows the active column. The sort is kept when you restart, and dragging a song goes back to your own order.
- **The system report shows your graphics card.** On a PC with an NVIDIA card, click the resources dot to see the card's name, how busy it is, its video memory, and whether stems are running on the graphics card or the processor. CPU and memory figures sit beside it.

### Improved

- **Beat detection uses your NVIDIA graphics card when the GPU pack is installed:** a track's beats in about a second.
- **A much smaller install.** The Python tools that used to be needed for stems (several gigabytes) are gone. Stems you already made are still used.
- **Crush is much easier to hear.** It now starts at about 5 bits and an eighth of the sample rate, fully wet, so it is obvious on any track the moment you hold the pad.
- **Bolder section strip.** The coloured bar over each song's overview is twice as thick, and every section kind (intro, verse, chorus, drop, breakdown, build, bridge, outro) has its own clearly different colour in every bundled theme.

### Fixed

- **Holding CUE starts a track that has not played yet.** On a freshly loaded song, holding CUE plays from the first beat while you hold it and returns and pauses when you let go (press PLAY while holding to keep it playing), instead of only setting a cue point.
- **Changing the tempo range no longer changes the tempo.** Shift + BEAT SYNC steps the range (6, 10, 16, wide) and the deck keeps its exact BPM, a Magnalock included. The fader is ignored until you move it across the current tempo, then it takes over again.
- **The magnet lock comes back.** If a jog touch or a tempo-fader move broke the lock while the decks were still in time, it stayed off; it now re-locks once you let go. A single-step wobble of the tempo fader no longer breaks it, and the green "in time" light agrees with the phase meter.
- **BEAT SYNC no longer rewinds when pressed repeatedly.** It moves the shortest way to the other deck's bar, does nothing when already in time, and only matches tempo when the other deck is paused.
- **BEAT arrows retime a held Roll at once,** without letting go and pressing again.
- **Pressing CUE no longer plays the cued deck out of the speakers on the DDJ-FLX4.** The headphone channels were wired to the wrong outputs on Linux.
- **Cueing no longer makes the speakers louder.** With the DDJ-FLX4 on Linux, headphone CUE used to leak into the master output; the headphone channels now stay on the headphones.
- The Continue button in the folder picker (and every other main modal button) now has white text on its colour instead of black, in every theme.

## v1.2.0

### New

- **The audio output picker recommends your controller.** Its row gets a green tick and "RECOMMENDED", and an amber warning shows when you highlight another sound card while the controller is connected, because playing master and headphones from two cards makes them crackle.
- **Only the 3-BAND waveform can be chosen for now.** The RGB style is still listed in the Layout Wizard but greyed out ("Coming later"), and a saved choice of RGB loads as 3-BAND. The RGB card says its colours are Rekordbox's red, green and blue rather than your theme's.
- **The controller's lights and meters work.** Each channel's level meter follows that deck's sound (green, orange, red as it gets louder), the PLAY light and the BEAT SYNC light are both on while a deck plays, the IN and OUT lights are on while a loop is running, and the track-loaded light shows which decks hold a track.
- **The TRIM knob works.** Turning it sets the deck's input level before the EQ: centre is no change, all the way left is silence and all the way right boosts by 12 dB. The on-screen controller guide describes it.
- **A phase meter shows whether the decks are really in time.** A strip between the two decks has a four-block beat counter for each deck and a marker in the middle that shows how far apart their beats are: a green circle when in time, a triangle pointing at the deck that is ahead when off, with the offset in milliseconds beside it. The chain icon now has two looks: open when the tempos match, and closed on a green disc once the decks are locked. Touching a jog wheel or the tempo slider, or the beats drifting apart, opens it again.
- **BEAT SYNC now works.** Press SYNC on a deck and it matches its tempo to the other deck and slides itself so the beats land together. The tempo slider then leaves the matched tempo alone until you move it back to the position where the tempo was matched, so a touch of the slider no longer knocks the decks out of sync. Tiny tempo differences (under a hundredth of a BPM) are matched too.
- **A dropout light shows when the sound tears.** Next to the resources dot at the top right there is now a small bolt. It is grey while the sound is clean, flashes red for a moment whenever the audio rips or crackles, and shows how many tears there were in the last minute; hover it for the count and the time of the last one. On Linux it also listens to PipeWire, which is where most dropouts are caught. It only counts tears you can plausibly hear: a hiccup that the sound system's own buffering hides is written to the log but not shown, and one tear is never counted twice.
- **The installer sets up real-time audio on Linux.** PipeWire only runs the sound at real-time priority if you are in the group your distro's PipeWire settings name (`pipewire` on Ubuntu and Debian), and without it the music can drop out whenever the computer is busy. `install-deps.sh` now checks, explains in one line and asks before adding you (`sudo usermod -aG`, then log out and back in); `--yes` or a script run only prints the command. `--verify` reports it, and Sholto's system report has a new **Real-time audio** line that shows whether it is working and, if not, the exact command to run.
- **The controller guide names PAD FX1 pads 3 and 4 Crush and Trans.** The PAD FX1 button's card still said pads 3-8 do nothing; it now reads pad 1 Echo, pad 2 Roll, pad 3 Crush, pad 4 Trans, and the pad cards use the same names.
- **The CUE button sets and uses a cue point, like Rekordbox.** Paused away from the cue point, CUE sets it where you are (snapped to the beat); paused on it, hold CUE to play from it and let go to jump back and pause (press PLAY while holding to keep playing); while playing, CUE jumps back to the cue point and pauses. Until you set one it is the track's first downbeat. It is remembered per track, shows as an orange marker on the waveform and the overview, and the CUE light blinks when the deck is paused away from the cue point and lights when it is on it. Shift + CUE still restarts the track; hot cues are unchanged.
- **BEAT JUMP pads jump in bars, in back and forward pairs.** On the BEAT JUMP page, pads 1 and 2 jump 4 bars back and forward, pads 3 and 4 jump 8 bars, pads 5 and 6 jump 16 bars and pads 7 and 8 jump 32 bars. A jump past the start or end of the track stops there. Shift + pad 7 or 8 still halves or doubles every pad's jump. The on-screen controller guide matches.
- **Trans, a beat gate, on PAD FX1 pad 4.** Hold the pad and the deck is chopped on and off in time with the beat grid, a quarter of a beat at a time; let go and the track plays on. The chops stay locked to the beat wherever you press, and a small icon shows on the deck while it is on.
- **An icon shows on the deck while an effect is on.** Hold echo (PAD FX1 pad 1) and a little three-dots echo icon appears at the top right of that deck's waveform; hold roll (pad 2) and a loop-arrow icon appears. Each goes the moment you press and leaves the moment you let go; hover it for the name.
- **A Crush effect on PAD FX1.** Hold pad 3 on the PAD FX1 page to crush a deck into gritty lo-fi, a bitcrusher that drops the bit depth and sample rate together, like CRUSH on Pioneer and Rekordbox. Let go and the track comes back clean. The pad is always lit.
- **Search knows your genres.** Sholto reads each song's genre from the file (the same one Rekordbox shows). Type a genre to find it, see it on every result, and pick one from the new GENRES list in search's side list to show only that genre, with counts, or add all its songs to the Track List.
- **A second dot at the top shows how hard your computer is working.** Next to the setup dot (now with a little sliders icon), a chip icon and dot turn amber when the CPU has been above 70% for a few seconds or free memory drops under 20%, and red above 90% or under 10%. Hover it for the numbers. Linux only for now.
- **Clicking a crate, tag or the Track List in search replaces the filter.** Clicking a different item swaps the current chip for it instead of stacking, and clicking the one already in the box takes it off. Text you typed stays.
- **An X in the search box clears the search.** Click the × at the right end of the box to empty what you typed and take off every crate and tag chip in one go. Search stays open with the cursor in the box. It only shows when there is something to clear.
- **Search shows your Track List, and you can save it as a crate.** The Track List is now pinned at the top of search's side list, above the crates, with its song count; click it to search only the songs in it. A new **Save as crate** button on the strip above the main list copies the list, in order, into a new crate (named for today's date, which you can change first). The list itself stays as it is.
- **The pads on your DDJ-FLX4 do their real jobs.** HOT CUE saves up to eight cues per track, snapped to the beat: press a saved pad to jump there, hold it on a paused deck to preview (press PLAY while holding to keep going), and Shift + pad deletes it; cues come back when you load the track. PAD FX1 echoes while you hold pad 1 and rolls while you hold pad 2. BEAT JUMP jumps 1, 2, 4 or 8 beats back or forward, and Shift + pad 7 or 8 halves or doubles how far. SAMPLER mutes the vocals, instrumental or drums on pads 1–3 (they no longer do that on the HOT CUE page) and solos them on pads 5–7. Shift + BEAT JUMP opens BEAT LOOP, whose pads loop 1/4 to 32 beats; Shift + HOT CUE, PAD FX1 or SAMPLER open pages that stay dark for now. The pads light to show what is on, and the on-screen controller guide explains every page.
- **Sholto runs on Windows.** 64-bit Windows 10 and 11 are supported alongside Linux. Install with one line in PowerShell (`irm https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.ps1 | iex`): it fetches the new Windows zip from the release (`sholto-windows-x64.zip`), installs ffmpeg, Beat This! and demucs for you, and adds Sholto to the Start menu, no admin rights needed. Your DDJ-FLX4 works over USB through Windows' own MIDI (WinMM). Your library lives in `%LOCALAPPDATA%\sholto` and your own themes in `%APPDATA%\sholto\themes`. Sending the master to separate speakers is still Linux only. See [docs/install.md](docs/install.md#windows).
- **Cue a deck in your headphones from the keyboard.** Press C to turn headphone cue on or off for Deck 1, Shift + C for Deck 2, just like the controller's headphone buttons.
- **Choose where Sholto keeps its analysis files.** Settings ▸ Folders… (it replaces Settings ▸ Music folder…) has two rows: your **Music folder** and an **Analysis folder** for the separated stems (about 175 MB per track). A new install suggests a "Sholto Analysis" folder next to your music; if you are updating, you see the panel once and can keep the current folder or pick another. Pick a bigger drive and Sholto moves your existing stems there, with progress, and your tracks stay analysed. If the drive isn't connected at start, Sholto asks again and leaves stems off instead of filling your main drive. The Folders panel and the output device picker never open at the same time. See [docs/library.md](docs/library.md#folders).
- **Add to the Track List, or load a deck, right on the row.** In search, the highlighted or hovered song shows a key for each deck (an arrow and the deck number; the deck a load goes to is filled in) and one for the Track List. A crate or tag shows an add box on hover, and the Track List at the top of the side list washes violet and shows how many songs just landed.
- **Record your mix.** A round record button at the top right records everything you play to a WAV file in your computer's Music folder (not your library folder); while it records the dot turns red and the time recorded counts up beside it, and when you stop, a message names the saved file.
- **Analyse the whole library.** Settings ▸ Analyse whole library… works out beats and key for every song not analysed yet, in the background, showing how far it has got and a summary when done. Settings ▸ Cancel library analysis stops it.

### Improved

- The held magnet lock between the decks is now called **Magnalock** in the tooltips, the controller guide and the docs.
- The 3-BAND waveform has smooth, anti-aliased tops while the kick fronts stay sharp and vertical.
- **Beat detection is built in.** No Python install is needed for beats any more, and analysis is faster on computers without an NVIDIA card. The beat model (81 MB) comes with the download, or is fetched the first time it is needed.
- **The jog wheel is now 1:1.** A full turn of the platter moves the music by one turn of a 33⅓ rpm record (1.8 seconds), where before it moved about 4.5 times as far, and letting go of a spin no longer adds a boosted fling: the deck just carries on from where your hand left it. The Backspin time and distance knobs no longer do anything.
- Holding Shift on either deck now lets the EQ knobs fade the stem volumes (vocals, instrumental, drums) on whichever deck you turn.
- The strip between the decks (chain, bar counters and timing gauge) now shows only while both tracks are playing, so it no longer distracts when they are not.
- Magnalock now holds its lock: once the decks snap, the follower stays slaved to the other deck's tempo and gently stays in phase, and the phase meter stays green until you grab the jog, move its tempo fader, pause, loop, or beat-jump only one deck.
- **Magnalock snaps by itself in the middle.** When the phase meter's centre dot stays within about 40 ms of the downbeat for a moment, the decks snap bar to bar with no jog release needed.
- **Magnalock snaps more easily.** Tempos within 4% (was 1%) now count as close enough, the chain icon opens at the same 4%, the beats may be up to half a beat apart, and the snap fires 150 ms after you let go of the jog (was 180 ms).
- The 3-BAND waveform has smooth, anti-aliased tops while the kick fronts stay sharp and vertical.
- **The jog wheel is now 1:1.** A full turn of the platter moves the music by one turn of a 33⅓ rpm record (1.8 seconds), where before it moved about 4.5 times as far, and letting go of a spin no longer adds a boosted fling: the deck just carries on from where your hand left it. The Backspin time and distance knobs no longer do anything.
- Holding Shift on either deck now lets the EQ knobs fade the stem volumes (vocals, instrumental, drums) on whichever deck you turn.
- The strip between the decks (chain, bar counters and timing gauge) now shows only while both tracks are playing, so it no longer distracts when they are not.
- Magnalock now holds its lock: once the decks snap, the follower stays slaved to the other deck's tempo and gently stays in phase, and the phase meter stays green until you grab the jog, move its tempo fader, pause, loop, or beat-jump only one deck.
- **Magnalock snaps by itself in the middle.** When the phase meter's centre dot stays within about 40 ms of the downbeat for a moment, the decks snap bar to bar with no jog release needed.
- **Magnalock snaps more easily.** Tempos within 4% (was 1%) now count as close enough, the chain icon opens at the same 4%, the beats may be up to half a beat apart, and the snap fires 150 ms after you let go of the jog (was 180 ms).
- The 3-BAND deck waveform is drawn pixel-sharp and zoomed in to Rekordbox's scale (one slice per screen pixel), so each kick is a solid blue block with a hard front to line the grid up to.
- **The deck waveform now looks like Rekordbox's 3Band: bass blue, mids amber, highs white, and every kick a blue triangle with a sharp front, so you can line the beat grid up by eye.** This is the 3-BAND style, the only one you can pick for now.
- **Beat grids line up with the kicks.** Tempo is now measured from every beat in the track, not an average that stray detections pulled up by 0.2 to 0.3 BPM, so the grid no longer slides off the music. Tracks are re-analysed the next time you load them. Grid shifts you made by hand were made against the old grids and are no longer applied: re-check those tracks.
- **No more red ticks on the waveforms.** The dropout counter at the top stays; the thin red lines that appeared on a deck's waveform where the sound tore are gone.
- **The top-bar dots open the system report.** Click the green controller dot or the resources dot (CPU and memory) to see how the system is doing, whatever colour they are. The two dots now sit side by side, with the dropout bolt next to them.
- **Beat loops now start on the big bar line.** A beat loop snaps to the nearest downbeat (beat 1 of a bar) instead of the nearest beat, and keeps the length you picked. If that bar line is just ahead of the playhead, the loop kicks in as you reach it.
- **Audio holds up better while your computer is busy.** On Linux the sound now runs at real-time priority, and track analysis (beats, key, stems, and the whole-library analysis) runs at the lowest priority, so a busy computer no longer fights the music for the CPU. "Analyse library" pauses while either deck plays and carries on when you stop; the track you just loaded is still analysed. Once a minute the log shows how many sound buffers arrived late and how long garbage collection paused.
- **The Track List strip no longer repeats the song count.** With a single source chip (like "♪ 5 songs" or one crate) the purple total beside it is gone, since the chip already says it; with several chips, the total stays. "Save as crate" is unchanged.
- **The effect icons on the deck are bigger and easier to see.** The echo, roll, crush and trans icons, and the effect length beside them (like "Roll 1/4"), are about twice the size and sit on a solid black chip, so they stand out over any waveform colour.
- **Stems now run vocals, instrumental, drums.** The chips under the disc read VOX, INST, DRMS, SAMPLER pads 1–3 mute them (5–7 solo them) in that order, and Shift + HI / MID / LOW sets their levels in that order too. The on-screen controller guide matches.
- **The BEAT ◀ / ▶ buttons on your DDJ-FLX4 now set the length of Roll, Echo and Trans.** ◀ halves the length of the effect you used last and ▶ doubles it (Roll and Echo up to 4 beats, Trans up to 1 beat), and the deck shows the effect and its length, like "Roll 1/4". They used to move the beat grid by a whole beat; that is now Shift + BEAT ◀ / ▶.
- **Song analysis uses your graphics card and no longer swamps the computer.** Finding the beats now runs on an NVIDIA GPU when one is set up (the installer does this for you), and only a few songs are analysed at once instead of a pile that slowed everything down.
- **Search shows what is already in your Track List.** A song in the list has its add key greyed out ("Already in Track List") and a Track List mark at the far right of its row; a song not in the list shows nothing there. Both update as you add and remove songs.
- **Deck slots in search show at a glance which decks are loaded.** An empty deck is dark and faint, a loaded one is filled in its deck colour with a play or pause mark and its time, and the deck a load goes to has a bright edge and a notch; an empty one says "empty · loads here".
- **A clearer empty Track List.** When the list is empty it shows an add row above two faded rows and says how to fill it: click the add row to open search, then click the list button on a song. It sits centred in the Track List at any window size and shrinks in a small window instead of crowding the decks.
- **Search is mouse-only by default.** Inside search, only typing, Esc to close and Space to open work from the keyboard; Enter, Shift + 1 / 2, the arrow keys, Tab, Ctrl + L, Ctrl + Del, Ctrl + Z and Backspace-to-remove-a-filter do nothing, and the key hints are hidden. Switch the keys back on with `KeyboardShortcutsEnabled` in the search options.
- **The warning when loading over a playing deck is now one short line.** It reads: Press again to confirm load.
- **The system report is easier to read.** A headline at the top says at a glance whether everything is fine; each feature shows an icon and Ready, Fallback or Not available in one even list, a feature running on its fallback no longer looks broken, and install commands have a Copy button.
- **Backspins and fast scratches sound cleaner.** Playback speed now tops out at 8x, changes smoothly across each buffer instead of in steps, and is filtered beyond normal speed, so fast spins no longer buzz or alias.
- **A BEAT LOOP pad resizes the loop that is running.** On your DDJ-FLX4's BEAT LOOP page, a pad of another length now changes the running loop to that length from the same start instead of ending it; the pad of the loop's own length still ends it, and the 4 BEAT button still turns its loop on and off.
- **The audio output picker lists your controller first, so you can send the master mix back to it after picking speakers.**
- **Before upgrading your library to a new version, Sholto now saves a full copy of it beside the original (`library.db.bak-…`), keeping the last three.**

### Fixed

- **The beat grid no longer drifts away from the kicks on tracks with breaks and fills.** The tempo was being misread on some drum and bass tracks (a steady 175 read as 175.7, so the grid slipped a beat every minute and a half). The tempo is now fitted across the whole track, and tracks analysed before this are re-analysed the next time you load them. The analysis also keeps the beat detections and writes one log line per track saying how well the grid sits on them.
- **The beat grid no longer drifts away from the kicks on tracks with breaks and fills.** The tempo was being misread on some drum and bass tracks (a steady 175 read as 175.7, so the grid slipped a beat every minute and a half). The tempo is now fitted across the whole track, and tracks analysed before this are re-analysed the next time you load them. The analysis also keeps the beat detections and writes one log line per track saying how well the grid sits on them.
- **Effect chips on the deck clear when you let go of the pad.** The "Echo 1/2" length chip now shows only while echo, roll or trans is held (and for a moment after you change the length with BEAT), and an effect pad released while Shift is down no longer sticks.
- **Search counts match what a click shows.** Crates and tags whose tracks are missing from your library now show 0 instead of a stale number, and clicking a tag no longer jumps the side list to the top or moves that tag up.
- **The main list shows your Track List songs right at start.** The strip already said "4 songs" while the list stayed empty until the music folder scan finished; the rows now come straight from the library database (title, artist, BPM, key, time) and the scan only refreshes them.
- **Sholto opens in your saved theme.** The window used to show the green default for a second or two and then flip to your theme; the very first frame now already wears it.
- **In search, All Tracks no longer shows 0 when a crate or tag is picked.**
- **A crash now leaves a log behind.** If Sholto ever closes because of an error, it first writes what went wrong to a crash log file, and the next time you start it, it prints where that file is so you can send it in with a bug report.
- **The controller's LOAD buttons load the track highlighted in the library, even while search is open.** Loading from the keyboard or the search box still loads the search result.
- **Search filters read the way you typed them.** A BPM range typed high to low (bpm:128-124) now shows as 124–128, a key that isn't on the Camelot wheel (key:13A) is searched as plain text instead of becoming a key filter, and the other deck's track says "on the other deck" instead of "playing now", since it may be paused.
- **A song added to the Track List while Sholto is still starting up is remembered.** Before, it showed in the list but could be missing next time you opened Sholto.

## v1.1.0

### Licence

- **Sholto moves to the PolyForm Shield License 1.0.0.** Free for everyone, including paid gigs, streaming, teaching, and clubs or bars running it for their DJs. Anything that competes with Sholto (selling copies, rebranding, hosting it, or bundling it with hardware or another product) needs a commercial licence: open an issue at https://github.com/freedomfirst26/sholto/issues. Earlier releases keep the licence they shipped with (v0.1.0 and v0.2.0: PolyForm Noncommercial 1.0.0 with a free grant for individuals; v0.3.0 and v1.0.0: Business Source License 1.1). See [docs/license.md](docs/license.md).

### New

- **Sholto has a system tray icon.** The same tri-colour S as the window. Click it, or choose Show Sholto, to bring the window forward; Quit closes Sholto. Closing the window still quits. On a desktop without a tray, nothing changes.
- **Search ranks tracks by how well they fit your mix.** Press Space and the list is sorted against the deck you're not loading into: green for a good key and tempo match, amber for usable, grey for a clash. Find tracks by initials, `bpm:128`, `key:8a` or `#tag`; click a row's list mark to add it to the Track List or take it out, and see your crates and tags beside the results. Shift+1 / Shift+2 load straight onto a deck; LOAD on the controller loads the pick.
- **Search loads into three places: Deck 1, Deck 2 and the Track List.** Ctrl+L adds the highlighted song, crate or tag to the main view's Track List and keeps search open; loads add and never replace, the strip above the list shows the sources (× removes one), and the list survives a restart. Esc on the main view now only closes the tuner.
- **The violet list mark on a search row adds the song to the Track List, or removes it.** It replaces the shortlist and the Q key: the mark shows a tick (≡✓) while the song is in the list, Ctrl+L does the same on the highlighted row, the row flashes when it is added, the footer counts the list, and any songs you had shortlisted move into the Track List the first time you start.
- **Click a crate or tag in search to narrow the list to it, ranked by what fits the playing track.** Picks become chips in the search box and stack; Backspace or the × takes one off. Chips only narrow search.
- **The search header shows both decks.** The two deck slots now carry a platter that spins with the music, a ring of the time left (red in the last 45 seconds), the title, key, BPM and time. The deck a load goes to is washed in its colour. Click a slot to load onto it. An amber warning shows when the deck you would load onto is playing, and red "again to replace" after the first press.
- **Undo a load.** Ctrl+Z within 10 seconds of loading puts the previous track back on that deck, paused where you replaced it.
- **The section map shows the whole track.** The strip above each waveform is taller: section names over a coloured underline, and below them the entire song drawn in your waveform style (3-BAND or RGB) with the played part dimmed, and your cues and loop marked on it.
- **An empty deck shows a ghost vinyl.** With no track loaded, the platter is drawn as a faint outline of a record, so you can see at a glance which deck is waiting for a load.
- **The deck disc glows with the music.** Behind the BPM, soft bass, mid and high glows in your theme's waveform colours swell and fade with what is playing; the disc goes dark when the deck is empty.
- **Choose how your waveforms look.** Settings ▸ Layout Wizard… lets you pick the deck waveform style:
  **3-BAND** (bass, mids and highs as layers, as before) or the new **RGB** (Rekordbox-style fine stripes, each
  coloured by what is playing at that instant). The decks change as you pick; Esc
  puts them back. Sholto remembers your choice.
- **Try themes on in the Layout Wizard.** The wizard now starts with a theme step: every theme is a small preview card
  (your own themes from the themes folder get their own group). Pick one and the whole app changes to it straight
  away; the waveform step then shows both styles in that theme. Nothing is kept until you press Apply, and Cancel
  or Esc puts back what you had.

- **Set how long and how far a backspin goes.** Settings ▸ Settings… has two Platter feel knobs. Backspin time is how long the platter keeps spinning after you let go (0.6 seconds to start). Backspin distance is how far a firm spin rewinds, in beats (2 to start), and harder spins go a little further. Turn either to 0 and the platter stops dead. Forward flings follow both knobs. Changes apply to the next fling and Sholto remembers them. Your old single release setting is replaced by these two, which start at their defaults.

  ![Settings, Platter feel: the Backspin time and Backspin distance knobs](pictures/settings-platter-feel.webp)


### Improved

- **Choosing your audio output now looks like the rest of Sholto.** The picker opens inside the window in your theme. It says whether this is your first start or your saved device is unplugged, and marks the device in use and the system default. Use ↑↓, Enter and Esc, or click.
- **Track List rows catch a soft sheen of light that follows your pointer.** Nothing moves or resizes; with reduced motion the light just rests on the title.

- **Stem levels now use SHIFT + EQ.** Hold a deck's SHIFT and turn its HI, MID or LOW knob to set that deck's drums, vocals or instrumental level. FX ON/OFF no longer does this, and does nothing in Sholto.
- **Empty deck slots in search are clearer.** A deck with no track now shows as an empty slot, so you can see which deck a load will go to and which is waiting.

- **Loading onto a playing deck now asks for a second press.** The first press shows a warning; press again within 3 seconds to replace the track. This covers the keyboard, the screen and the controller's LOAD buttons, so a stray press can't cut your music.
- **"Birthday Massacre" is now "The Birthday Massacre".** The theme is called by its proper name in the picker, and if you had it selected it stays selected.
- **Song sections now line up with the music's phrases.** Each section on the map shows its length in bars (like DROP 16), builds are no longer mistaken for drops, and loud pop tracks aren't all labelled DROP.
- **Closing the controller guide now shrinks it into its button.** The guide folds into the controller icon in the top bar, which pulses for a moment so you know where to reopen it. If your desktop has animations turned off, it simply fades.

### Fixed

- **The controller-guide hint now stops after its first few showings** instead of coming back every time you launch Sholto.
- **Settings > Output device... no longer marks the speakers in use when master could not be routed there, and picking them again retries.**
- **Key chips are easier to read.** Key chips now have white text and stem chips black text, and a theme can set each one. Dimmu Borgir's key chips are coloured instead of all the same grey.
- **Waveform bands are no longer identical.** Since 1.0 the bass, mid and high bands came out the same, so 3-BAND looked like nested copies and RGB was a single colour. Fixed; each track is re-analysed once the first time you load it.

## v1.0.0

Sholto 1.0 is a rebuild from the inside. The app, the controller and the screen
now talk through one channel instead of three, so at the decks it should feel the
same as before — just steadier. The controller's lights always match what's
actually happening, and a replugged FLX4 comes back the way you left it. It also
means other controllers can be added as nothing more than a new mapping. One
change you'll notice outside the decks: the program is now called `Sholto` — launch
it as `Sholto`, and the installer takes care of the rest.

### New

- **The status light tells you when something's missing.** The little dot in the
  top-right corner turns amber when one of the programs Sholto leans on for
  analysis isn't installed — click it and you get a plain list of what's there,
  what isn't, what you lose without it and the one command to fix it. A
  disconnected controller still wins: the dot stays red and says "Reconnect USB"
  until the unit is back, because that's the one you can fix in seconds.

- **A track that won't load now says so.** If a song can't be decoded when you
  load it onto a deck, a short message at the bottom of the screen names the
  track and the deck; the deck stays usable.

### Improved

- **Replugging the FLX4 puts every light back.** Play, cue, master cue, stems,
  echo and pad mode all light up as you left them the moment the controller
  reconnects, without you pressing anything.

- **Stem and echo pad lights follow the screen.** Change a stem or the echo with
  the mouse and the pad lights on the controller follow, instead of waiting for
  your next press.

- **Themes can colour everything.** Every colour in the app can now come from a
  theme file, down to the stem colours, status dot, tags, controller picture and
  the waveform's vocal lane. Existing themes keep working unchanged — anything a
  theme leaves out falls back to the standard look. `docs/themes.md` lists the
  new optional keys.

### Fixed

- **Waveform bass, mid and high colours now show the real music.** Since 1.0 all three layers were drawn from the same signal, so every track looked alike. Each track re-analyses once the next time you load it.

- **CUE no longer flips its light in the guide.** Pressing CUE while the
  controller guide is open no longer flips the CUE light.

- **Pad mode snaps back after the guide.** If you press a pad-mode button while
  the guide is open, the pad lights go back to the mode you were in when you close it.

- **Search and crate pickers close when you choose.** The search overlay and the
  crate picker now close as soon as you pick a tag or a crate, instead of staying
  open over the library.

- **The audio device picker follows your theme,** instead of staying in the
  default colours.

- **No more purple flash at startup.** The window used to show a purple frame
  before the theme loaded; it now opens in your theme's colours.

- **Key-chip glow on Classic is a touch off-white.**

- **A broken beat tracker no longer earns a "Done" banner.** The installer
  used to warn and carry on if any Python tool failed to install — right for stem
  separation and AI song sections, which are optional, but wrong for the beat
  tracker: without it, no track gets a beatgrid and nothing plays. Now, if the beat
  tracker specifically is broken, the installer says so plainly, tells you nothing
  will play, and exits with an error instead of claiming success. `install.sh`
  still finishes building Sholto first — so you have a binary to retry against —
  but reports failure, not "Done", when it's finished.

- **Analysis that fails now says so.** When one of the background tools dies on a
  track, the library shows an amber **!** where the tick would be instead of leaving
  the row blank — so a track that broke no longer looks like one nobody has got
  round to yet. Hover the **!** and you get the tool's own error, word for word,
  instead of a bare exit code.

- **Stems stop vanishing after a reinstall.** An update to one of the background
  tools Sholto uses for stem separation had quietly broken it: tracks appeared to
  analyse normally but produced no drums, vocals or instrumental. The installer now
  sticks to a set of tool versions that has been tested end to end, and checks the
  separator really produces four stems — with the exact names Sholto looks for — before
  declaring itself done. `./install.sh --verify` re-runs that check any time, names the
  program it actually tested, and says plainly what you lose if one is broken.

- **The installer no longer bails out over an optional tool.** If stem separation or
  AI song sections failed to install, the whole install used to stop dead — even
  before Sholto itself got built — so a machine where one optional tool wouldn't
  build couldn't install Sholto at all. Now a failed optional tool just gets a
  warning and the install carries on; a genuinely required tool failing still warns
  clearly instead of dying with a raw Python error.

- **A re-analysed track that fails no longer keeps its green tick.** If you
  re-analysed a track and the beat detector broke, the track could still show fully
  analysed (green tick) because it remembered BPM and stems from a previous run —
  hiding that the beatgrid you were about to mix on never actually got rebuilt. A
  broken beat detector now shows the failure marker every time, even on a track
  that looks otherwise complete; a failed *optional* step (AI song sections) still
  leaves the tick alone.

## v0.3.0

### New

- **A picture of your controller, with every button explained.** Click the controller
  icon in the top bar and your DDJ-FLX4 appears on screen. Click any knob, pad or button
  to see every way Sholto uses it — including the combinations, like holding Shift. The
  small printed labels on the board answer to a click too, so you can aim at the word
  **SHIFT** rather than the button next to it, which on a small screen is the easier
  target.
- **Press it on the real thing and watch it light up.** With the controller plugged in,
  the guide follows your hands: press a pad and it blinks on screen and tells you what it
  does. **Your decks stay silent while the guide is open**, so you can press PLAY to find
  out what PLAY does without starting the track. Close the guide and everything — including
  the lights on the unit and whatever you had cued — goes back exactly as it was.
- **You can see what Sholto doesn't use.** Controls it acts on are tinted; controls it
  ignores are left plain. No legend to read — TRIM and the FX section simply aren't lit,
  and clicking one says so plainly rather than pretending.
- **One-command install.** `curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash`
  downloads the latest release, installs its tools, and launches it. Re-run to update.
- **F11 toggles fullscreen.**

### Improved

- **Shorter actions menu.** The Enter menu on a track no longer repeats "Load to Deck 1 / 2"
  — **1** and **2** in the track list already do that.
- **Recently used tags come first.** The tag box and the search overlay list the tags you
  picked most recently at the top, so a tagging run stops meaning a lot of typing. The list
  resets when you restart Sholto.

### Fixed

- **Stem levels from the EQ knobs work again.** Hold **FX ON/OFF** and the HI, MID and LOW
  knobs set the drums, vocals and instrumental levels instead of the EQ. The button had been
  listening on the wrong channel, so it had never done anything at all.
- **The BEAT SYNC light comes back on.** The controller's play light had stopped following
  the deck, so a playing deck looked stopped on the unit.
- **The tag box takes the keyboard straight away.** Open the tag editor and type — no click
  needed first.

### Housekeeping

- **Sholto is now under the Business Source License 1.1.** Free for individuals, including
  paid gigs. Organisations need a commercial licence. Every released version becomes
  Apache-2.0 on its change date, so nothing is locked away forever. See
  [LICENSE](LICENSE).
- Added contributing guidelines and third-party notices.
- Rewrote the guide under `docs/` to cover what's on screen. The controller is documented
  in the app itself now, so there is one place to look and it cannot drift out of date.

## v0.2.0

### New
- **Three new themes:** Dimmu Borgir, Aphex Twin, and The Prodigy.
- **M4A / AAC playback.** Tracks in `.m4a` (AAC) now show up in the library and
  play. Decoded through ffmpeg, which Sholto already needs.
- **Shift + CUE restarts the track** from the very beginning on either deck,
  keeping it playing if it was playing.
- **Hot Cue / Pad FX pages.** The HOT CUE and PAD FX1 mode buttons switch each
  deck's pads between hot cues and effects.
- **Beat-synced echo** on PAD FX1 pad 1. Switching it off lets the tail ring out
  (the classic echo-out) instead of cutting dead.
- **Whole-song section map** above each waveform: intro, build, drop, breakdown
  at a glance.
- **Master output to a second sound card** with a MASTER CUE monitor in the
  headphones (Linux / PipeWire).
- **Vinyl platter**: scratch, backspin, brake-to-pause, and Shift + platter fast
  search on the DDJ-FLX4.

### Improved
- **Platter feel.** The platter's touch sensor now drives scratching, so a hand
  resting on the top holds the deck and lifting it releases instantly; no more
  elastic bounce mid-scrub. Releasing after a normal scrub resumes from exactly
  where you let go; only a genuine spin coasts on, and a spinback dies out
  twice as fast.
- **Beatgrid** is a least-squares fit through every detected beat, so the grid
  stays locked across the whole track.
- **Waveform** scaling preserves dynamics between decks; bells are flatter with
  a slower fall-off.
- All platter-feel numbers live in one settings file for easy tuning.
- **Transport is controller-only.** Clicking the section map no longer jumps the track; the platter, CUE, and Shift + CUE are the way to move.
- **Section map is slimmer and follows your theme.** The strip above each
  waveform is about half as tall, and its section colours now come from the
  active theme. Themes can set them explicitly with a `minimap` section, or
  leave it out and get colours derived from their accent, primary, and mint.
- **Waveform follows your theme.** Every theme now colours the waveform's
  bands, grid, playhead, markers, loop band, and gain line in its own
  palette. Themes set them in a `waveform` section; anything left out
  derives from the theme's accent and mint. The inner band stays white on
  every theme so the vocal markers always read.
- **Theme picker shows each theme's colours** next to its name.

### Fixed
- **Side-ring nudges and beat-snap no longer jump the deck** to an earlier
  point after a scratch or when the tempo fader is off centre. The seek was
  reading a stale clock.
- Grid-nudge targeted the wrong deck in some cases.

### Housekeeping
- Licence: dual PolyForm Noncommercial + free individual grant, with a credit
  requirement for published forks. Copyright holder is the project handle.
- `install-deps.sh` for prebuilt-binary users; README offers the prebuilt
  download alongside build-from-source.
- Removed the Drab Majesty, Sub Focus, and Boards of Canada themes.

## v0.1.0

First public build.
