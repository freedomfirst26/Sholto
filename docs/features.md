# What Sholto does

The full feature list. For what each part of the screen means, see
[the guide](README.md).

## The tour

- **A tour at first start.** The first time Sholto starts, once your folders and sound output are set, it offers a short tour of the essentials (about five minutes). An amber ring and pointer show each part of the real screen; where a move is safe, you try it and the tour moves on by itself. **Not now** means it is never offered by itself again.
- **F1, or Settings ▸ Tour…** opens the tour's menu at any time. On a card, **Enter** goes on, **Backspace** goes back and **Esc** (or the ×) pauses where you are; F1 brings it back.
- **Eleven chapters, replay any of them.** The menu lists every chapter (the screen, your library, search, crates and tags, load and play, the waveform, the tempo tuner, stems, mixing, settings, your controller) with a mark for the essential ones and for which you have done. Resume where you stopped, or play any chapter again. The controller chapter opens the controller guide and lights each real button as you press it.

![The tour pointing at the Track List's column headings, with its card below explaining how to sort](../pictures/tour-library.webp)

## Your library
- Finds every track in your music folder — **mp3, FLAC, WAV, AIFF, and M4A/AAC** — and reads the artist, title, and other tags automatically.
- Shows everything in a sortable list: **Artist · Track · BPM · Key · Time**.
- Analyses each track once and remembers the result, so it's instant every time after.
- **Your library is backed up before every upgrade** — when a new version of Sholto needs to upgrade your library, it first saves a full copy beside the original (`library.db.bak-…`), keeping the last three.
- **Analyse your whole library in one go** — Settings ▸ Analyse whole library… works out the beats and key of every song not analysed yet, a couple at a time in the background, with a running count and a summary at the end. Settings ▸ Cancel library analysis stops it. Stems are still made when you load a track.
- **Choose where the stems go** — Settings ▸ Folders… shows two rows, **Music folder** and **Analysis folder**, each with its own **Change…** button. The stems (about 175 MB per track) go in the analysis folder, so you can put them on a bigger drive; a new install suggests a **Sholto Analysis** folder next to your music. Change it later and Sholto moves the stems already made, with progress, so nothing is analysed again. If a drive isn't connected at start, Sholto asks instead of writing somewhere else.

  ![The Folders panel: the Music folder and Analysis folder rows, each with a Change… button](../pictures/folders-panel.webp)

More: [library.md](library.md).

## Finding and organising
- **Search that fits your mix** — press the spacebar and type. Search ranks your tracks by how well they fit the deck you're *not* loading into: the header shows that deck's key, BPM and title. Each track is marked green (a good fit), amber (usable) or grey (a clash) from its key and tempo, with no bar until it is analysed, and half- and double-time count. Tracks you haven't loaded yet come first. With nothing loaded on the other deck (or its key and BPM not known yet), the list is simply A to Z by artist.
  - Type a few letters of a title or artist, or just the initials (`iltwykm` finds "I Like The Way You Kiss Me", `bsn` finds "Born Slippy .NUXX"). Add `bpm:128` (or `bpm:124-128`), `key:8a` or `#vocal` to narrow it down; every word you type has to match. Every rule is in [search.md](search.md).
  - The highlighted or hovered row shows three keys: **↓1** and **↓2** load it onto Deck 1 or Deck 2 (the deck a load goes to is the filled one), and **≡+** adds it to the Track List (**≡✓** once it's in; click it to take it out). The violet list mark at the end of the row does the same, and **Ctrl + L** adds the highlighted song.

    ![The first rows of the search list: the highlighted row shows a Deck 1, a Deck 2 and a Track List key](../pictures/glance-row-actions.webp)
 A side list holds your Track List (pinned at the top, with its song count; click it to search only those songs), your crates and your tags.
  - Search always covers your whole library. To narrow search itself, use a chip (below). It shows the best 250 matches.
- **Narrow search to a crate or tag** — click a crate or tag in the side list (or press **Enter** on it) and it becomes a chip in the search box; the list narrows to it, still ranked by fit. A click replaces: clicking another crate or tag swaps the chip, and clicking the one in use takes it off. The side list marks the one in use and shows how many tracks each would leave, and typed words filter on top. Click a chip's **×**, or press **Backspace** in an empty box, to take it off; the **×** at the right end of the box clears the typed text and every chip at once. Chips only narrow search; they don't filter the main list. If a re-rank takes a moment, the old list dims and a light runs down the fit bars; with reduced motion it just dims.

  ![The search box holding a crate chip and a tag chip, with those two marked in the side list](../pictures/glance-chips.webp)

- **Load straight from search** — **Enter** loads onto the deck shown, **← / →** switches deck, and **Shift + 1** / **Shift + 2** load onto Deck 1 / Deck 2 directly.
- **The Track List** — the main view's list. **Ctrl + L** in search, the **≡+** key on a song's row, or the list-plus that shows on a crate or tag when you hover it, adds that song, crate or tag to it and leaves search open so you can add more; the Track List at the top of the side list washes violet and shows **+** and how many songs landed. Once it's in, the key shows a tick; click it again to take it back out. Loads add and never replace, and a song is never listed twice. The strip above the list shows what you've loaded; **×** removes the songs that source brought in, and **Save as crate** copies the whole list, in order, into a new crate named for today's date (you can change the name first; the list stays as it is). Click a column heading (Artist, Track, Genre, BPM, Key, Time, Rating) to sort the list by it, and again to flip the direction; the choice is kept when you restart. Drag the grip to reorder (that returns the list to your own order), press **Delete** to remove the highlighted song, or press **Ctrl + Del** twice in search to clear it. It is kept when you restart Sholto, and holds **All Tracks** on first launch. When it is empty it shows ghost rows (an add row above two faded rows) and says how to fill it.

  ![The empty Track List: an outlined add row above two faded rows, and the line saying to click the add row to open search, then click the list button on a song](../pictures/tracklist-empty.webp)
- **See both decks while you search** — the two deck slots in the header each show a spinning platter (one turn per bar, stopped if your desktop asks for reduced motion) with a ring of the time left (red in the last 45 seconds), the title, key, BPM and time left. Click a slot to load the highlighted song onto it. An empty slot is dark and faint; a loaded one is filled in its deck colour and shows a play or pause mark with its time (green while it plays). The deck a load goes to has a bright edge and a notch on top, and if it is empty it says "empty · loads here" with a down arrow; the platter reads **⇧1** / **⇧2**, the key that loads there; if it is playing the slot turns amber, and after the first press it turns red and reads "again to replace".

  ![The deck slots in the search header: one deck playing with the other left as an empty slot and chosen as the target, then that deck loaded and paused](../pictures/glance-slots.webp)
- **Asks before replacing a playing deck** — loading onto a deck that is playing shows "Press again to confirm load"; load again within 3 seconds to confirm. This applies to the keyboard, the screen and the controller's LOAD buttons.
- **Undo a load** — **Ctrl + Z** within 10 seconds of a load puts the previous track back on that deck, paused at the spot where you replaced it. (EQ, filter and loop settings are not restored.)
- **Star ratings** — each song can have 0 to 5 stars, shown in a Rating column in both the Track List and the search results. Click a star to rate the song, click the same star again to clear it, or press **Alt + 0** to **Alt + 5** on the highlighted song (in the Track List or in search; 0 clears). A song's actions menu has **Rate…**, then press 0 to 5. Click the RATING heading to sort by it (unrated songs go last). Ratings live in Sholto's library and are never written to your music files; when a file already carries a rating (an MP3's popularity tag) Sholto takes it on the next scan, but only for songs you haven't rated.
- **Genres from your files** — Sholto reads each song's genre tag when it scans, so search finds songs by genre, shows it in its own column in the results (click a column heading, Artist, Track, Genre, BPM, Key or Time, to sort them, and again to flip; a new search goes back to best match first), and lists your genres (with counts) under TAGS in the side list. Click one to narrow search to it, or hover it and add all its songs to the Track List. Genres come from the files and can't be edited in Sholto.
- **Tags** — label any track with words that matter to you ("peak time", "vocal", "drum & bass"), then filter the whole library down to a tag in one click.
- **Crates** — group tracks into crates (like playlists or record boxes) and jump to a crate's contents instantly. An **All Tracks** crate always holds everything; **Ctrl + L** in search adds a crate's songs to the Track List.

## Reading your tracks
- **Automatic beat and tempo detection** — Sholto finds the BPM and marks the downbeats so your beatgrid lines up.
- **Key detection** — every track gets its musical key (with the Camelot code) so you can mix in harmony.
- **Beats found inside Sholto** — no extra program to install: the beat and bar finder (the Beat This! model, MIT-licensed) is built in.
- **Stem separation** — splits a track into its parts (vocals, drums, bass, and the rest) so you can drop out the vocal or bring back the beat, live. It is built in: the first time, Sholto downloads Meta's separation weights (84 MB); on a PC with an NVIDIA card and the optional GPU pack it takes seconds, otherwise a minute or two. Control the stems two ways: press the **SAMPLER** pads to switch each stem on and off (or solo one), or hold **SHIFT** and turn the EQ knobs to fade them.
- A small progress bar shows a track being analysed, and a check mark when it's ready.
- **A system report when something is missing** — if a helper Sholto uses for beats, stems or M4A/AAC playback isn't installed, a small amber dot appears at the top right. Click it for a report: a headline says at a glance whether everything is fine, and each feature shows an icon and **Ready**, **Fallback** or **Not available**. Each fix comes with the exact command and a **Copy** button; restart Sholto after installing.

  ![The system report: an amber "Running with gaps" headline, beats, BPM and key ready, stem separation not available with "To fix: run this in the Sholto folder." and ./sholto-setup, and M4A / AAC playback ready](../pictures/system-report.webp)

## Playing and mixing
- **Two decks** you can play, scrub, and mix independently.
- **3-band EQ** on each deck (highs, mids, lows) — cut a band all the way to silence, like a hardware isolator.
- **Filter knob** per deck — sweep from a low-pass to a high-pass for that classic build-up-and-drop feel.
- **Headphone cue** — pre-listen a track in your headphones while the crowd still hears the other deck.
- **Beat loops** — set a loop on the beat and halve or double its length on the fly.
- **Magnalock** (magnetic beat-snap) — when both decks are playing and the beats drift close together, the jog wheel gently "holds" on the beat and both waveforms glow green; let go and the deck locks to the other one's grid. No button to arm — it just happens. More: [deck.md](deck.md#magnalock).
- **Phase meter** — a strip between the decks with a beat counter per deck and a gauge of how far apart their beats are, in milliseconds, so you can see whether two tracks are really in time. The chain icon beside it closes on a green disc when the decks are locked. More: [deck.md](deck.md#phase-meter).
- Pick which speakers or headphones Sholto plays to (it asks on first start, or **Settings ▸ Output device…**), and it remembers your choice. Your connected controller is listed first, as "Controller (<card name>)", so you can send the master mix back to it after picking speakers.
- Sholto shows its icon in the system tray; click it to bring the window back.
- **Resources dot** — next to the setup dot at the top right, a chip icon and dot show how hard your computer is working. Green is fine; amber when the CPU has been above 70% for a few seconds or free memory is under 20%; red above 90% or under 10%. Hover it for the numbers. Click it to open the system report, which also shows CPU and memory and, on a PC with an NVIDIA card, the card's name, how busy it is, its video memory and whether stems run on the GPU or the CPU. It also shows how close the audio came to dropping out since the sound card opened: how long the audio took to fill each buffer (typical, 99th percentile and worst) against the 20 ms it has, how many buffers took longer, and how often the audio woke up late. Close and reopen the report to refresh the numbers. On Linux and Windows.
- **Dropout light** — beside the resources dot, a small bolt that is grey while the sound is clean and flashes red whenever the audio tears (a crackle or dropout). A number beside it counts the tears in the last minute, and hover gives the time of the last one. On Linux it also reads PipeWire's missed-cycle counter, which catches dropouts Sholto itself cannot see.
- **Record your mix** — click the round record button at the top right, left of the controller dot, and Sholto records everything you play to a WAV file in your computer's Music folder (not your library folder), named by the date and time. The dot turns red and the time recorded so far counts up beside it; click again to stop, and a message names the saved file (or says what went wrong).

  ![The top bar while recording: the red record dot and 1:02:03 recorded, left of the controller dot](../pictures/record-mix.webp)

More: [deck.md](deck.md).

## Seeing your tracks
- **Waveforms coloured by frequency** — deep bass, mids, and highs each get their own colour, and the height shows how intense each moment is, so you can spot the intro, the build-up, the drop, and the breakdown at a glance.
- **Two waveform styles**, chosen in **Settings ▸ Layout Wizard…**: **3-BAND** (the default: Rekordbox's 3Band look, bass blue, mids amber, highs white) or **RGB** (Rekordbox-style, coming later: greyed out for now). See [waveforms.md](waveforms.md).
- **Beat-grid markers** along the top, with the downbeats highlighted.
- **A spinning vinyl disc** per deck that turns in time with the track, its ring shading from green to red as the track plays out and flashing near the end. Behind the BPM in the middle, soft bass, mid and high glows in your theme's waveform colours swell and fade with the music.
- **Vocal clash warning** — when both decks' vocals will sing over each other, the stretch is hatched in red on both waveforms and a badge between the decks counts the bars down to it ("VOCAL CLASH IN 8 BARS"); a pulsing red frame shows while it is happening. A muted vocal shows a dashed outline instead, and a deck whose stems aren't ready shows a grey "no vocal map" chip. Needs the stem analysis to have finished on both tracks.
- **Stem chips** under each disc (vocals / instrumental / drums) — lit when you can hear that part, hollow when it's muted.
- The deck dims red when its volume is all the way down.
- **Eleven colour themes**, plus your own. The Layout Wizard's first step lets you try every theme on the whole app before you apply it; **Settings → Theme** switches straight away. See [themes.md](themes.md).

## Your DDJ-FLX4

Plug it in and it works. Click the controller icon in the top bar for a picture of
your DDJ-FLX4 with every knob, pad and button explained, including the Shift
combinations. Press anything on the real controller and the guide lights up the
matching control, without touching your decks. Controls Sholto doesn't use are
left uncoloured, so you can see at a glance what's live.

Close the guide (Esc, or its × button) and it shrinks into the controller icon, which pulses so you know where to reopen it; with your desktop's animations off it just fades.

**The CUE button.** The big CUE next to PLAY works like Rekordbox. Paused away from the deck's cue point, press it to set the cue point right there (snapped to the nearest beat). Paused on the cue point, hold it to play from there; let go and the deck jumps back and pauses (press **PLAY** while holding to keep playing). While playing, press it to jump back to the cue point and pause. Until you set one, the cue point is the track's first downbeat. It is saved with the track, shows as an orange marker on the waveform and the overview, and the button blinks when the deck is paused away from the cue point and lights when it is on it. **SHIFT** + CUE still restarts the track from the beginning. The HOT CUE pads are separate and untouched.

**The pad pages.** The HOT CUE, PAD FX1, BEAT JUMP and SAMPLER buttons switch a deck's eight pads between four jobs. Hold **SHIFT** while you press one of those buttons to reach its second page: BEAT LOOP behind BEAT JUMP, and three pages Sholto leaves dark. The pads on the real controller are simply lit or unlit; any colours show on screen only.

- **HOT CUE** saves up to eight cue points per track. Press an empty pad to save a cue at the playhead (snapped to the nearest beat); the pad stays lit while it holds a cue. Press a saved pad to jump to it: a playing deck keeps playing, and a paused deck plays only while you hold the pad (a preview), then comes back to the cue when you let go. Press **PLAY** while you hold the pad and the deck keeps playing after you let go. **SHIFT** + pad deletes that pad's cue. Cues are saved with the track and come back when you load it.
- **PAD FX1** — hold pad 1 to echo the deck in time with the beat (lit while the echo is on); let go and the echo tail rings out. Hold pad 2 to roll a short slice of the beat over and over; let go and the track carries on where it would have been. Hold pad 3 to crush the deck into gritty lo-fi, like the CRUSH effect on Pioneer gear: it lowers the bit depth and the sample rate together (about 5 bits and an eighth of the sample rate, clearly audible on any track); let go and the track comes back clean. Hold pad 4 for **Trans**, a beat gate: the deck is chopped on and off in time with the beat grid for as long as you hold it, then plays on unbroken (a small icon shows on the deck while it is on). Pads 5–8 do nothing, and **SHIFT** does nothing here.
- **BEAT JUMP** — the eight pads move the playhead in back and forward pairs: 4 bars back (pad 1) and forward (pad 2), 8 bars back (pad 3) and forward (pad 4), 16 bars back (pad 5) and forward (pad 6), 32 bars back (pad 7) and forward (pad 8), counted in beats of the track's own tempo (a bar is 4 beats, so 32 bars is 128 beats); a jump past the start or end of the track stops there; all eight stay lit. **SHIFT** + pad 7 halves how far every pad jumps and **SHIFT** + pad 8 doubles it, from an eighth up to eight times the printed jumps (so pad 8 can jump anything from 4 to 256 bars, and pad 2 from half a bar to 32 bars); the size goes back to normal each time Sholto starts. **SHIFT** + the other pads does nothing.
- **SAMPLER** — pads 1–3 mute and bring back the vocals, instrumental and drums stems (lit while you can hear that part); pads 5–7 solo them (lit while that part is the only one you hear), and pressing the soloed pad again brings all three back. Pads 4 and 8 do nothing, and **SHIFT** does nothing here. The stems need the track's stem analysis to have finished.
- **BEAT LOOP** (**SHIFT** + **BEAT JUMP**) — the eight pads start a loop of 1/4, 1/2, 1, 2, 4, 8, 16 or 32 beats, snapped to the beat; while a loop is running, a pad of another length changes the loop to that length from the same start, and the pad of the loop's own length ends it. All eight stay lit.
- **KEYBOARD** (**SHIFT** + **HOT CUE**), **PAD FX2** (**SHIFT** + **PAD FX1**) and **KEY SHIFT** (**SHIFT** + **SAMPLER**) are dark: Sholto gives their pads no job yet, so pressing them does nothing.

**The BEAT ◀ / ▶ buttons.** They set how long the beat effect you used last is: ◀ halves it and ▶ doubles it, for Roll from 1/16 and Echo from 1/8 up to 4 beats, and for Trans from 1/16 up to 1 beat. The effect and its length show next to the effect icons on the deck, for example "Roll 1/4". They steer the effect you last held on a pad, on the deck you held it on. Hold **SHIFT** and press them to nudge that deck's beat grid one beat earlier or later instead (the old job of these buttons).

**Browsing with the controller.** Turning the browse knob scrolls the Track List, and **LOAD 1** / **LOAD 2** loads the highlighted track (or the search pick while search is open). If the deck is playing, press **LOAD** a second time within 3 seconds to replace it. Hold the knob for about a second to re-analyse the highlighted track.

![The controller guide — the DDJ-FLX4 drawn on screen with the jog wheel selected, and a panel explaining every way of using it](../pictures/sholto-faceplate.webp)

**The jog wheel is 1:1.** One turn of the platter is one turn of a 33⅓ rpm record (1.8 seconds of music), with no boost: spin it back and the music rewinds exactly as far as your hand did, and when you let go the deck simply carries on playing from where it is. The old Backspin time and Backspin distance knobs in **Settings ▸ Settings…** no longer do anything.

Adding support for another controller is straightforward — Sholto keeps each
device's button layout in one place.

## Keyboard

- **Search is mouse-only by default.** Its keyboard shortcuts (everything marked "in search" below, plus ↑ / ↓) are off; typing, **Esc** and **Space** still work. Set `GlanceOptions.KeyboardShortcutsEnabled` to turn them on.
- **Space** — open search (ranks tracks by fit against the deck you're not loading into; type to narrow, or search crates and tags).
- **Shift + 1 / Shift + 2** (in search) — load the highlighted track straight onto Deck 1 / Deck 2.
- **← / →** (in search) — choose which deck **Enter** loads onto.
- **Tab** (in search) — switch between the track list and the side list (crates, tags).
- **Enter** (in search, on a crate or tag) — add or remove it as a chip. **Ctrl + L** adds the highlighted song, crate or tag to the Track List. **Ctrl + Del** twice clears it. **Backspace** in an empty search box removes the newest chip.
- **Ctrl + Z** — undo the last load (within 10 seconds).
- **↑ / ↓** — move up and down the track list.
- **1 / 2** — load the highlighted track onto Deck 1 or Deck 2.
- **Enter** — open the actions menu for the highlighted track (add it to a crate, or tag it).
- **P** — play / pause Deck 1; hold **Shift** for Deck 2.
- **G** — open the beatgrid / tempo tuner on the playing deck; then **↑ / ↓** change the tempo and **← / →** nudge the grid.
- **M** — drop a marker on the playing deck.
- **C** — send Deck 1 to your headphones (cue), or take it off again; hold **Shift** for Deck 2. Same as the controller's headphone buttons.
- **Esc** — close the tuner.
- **F11** — toggle fullscreen.
- **F1** — open the tour's menu, or pause the tour while it plays.

The full table, with the Shift variants, is in [the guide](README.md#keyboard-at-a-glance).
