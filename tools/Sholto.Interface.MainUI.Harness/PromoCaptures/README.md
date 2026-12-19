# PromoCaptures

The screen clips for the Sholto promo video, captured by the MainUI harness: the real window, rendered headless
(Avalonia.Headless + Skia, no X server, no GPU), over the made-up demo library in `../DocScreenshots/tracks.tsv`.
Never the real library: no real artist or track name can appear (SiteCaptures reads the real library; do not use it
for the promo).

```bash
bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh /tmp/promo                 # all twelve
bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh /tmp/promo c03-magnalock   # one or more
```

Needs the .NET 10 SDK, ffmpeg and python3 with Pillow. About 2.5 minutes a clip on 4 cores. Output in
`/tmp/promo/out`: `cNN-name.mp4` (H.264 CRF 14, yuv420p, 30 fps, +faststart, silent), `cNN-name-sheet.jpg` (eight
frames) and `report.txt` (size, frames, seconds, MB of every clip). Look at every sheet before using a clip.

## One session look

Every clip: window 1920x1080, theme The Birthday Massacre (3-BAND waveforms), deck 1 = Aurelia Vance - Midnight
Circuit (Extended Mix), deck 2 = Lumen Society - Signal Fire, both at 175.0 BPM and phase-locked, deck time stepped
1/30 s per frame, frames at 2x (3840x2160) except C10. Each clip has one bar of handle at each end (a bar at 175 BPM
is 1.371 s, 41.1 frames), so a "4 bars" shot is a 6-bar clip.

| Clip | Shot | What happens | Bars (with handles) |
|---|---|---|---|
| c01-hook | 1 hook | both decks playing, locked | 6 |
| c02-stems | 2 stems | Shift held, HI knob 0.5 -> 0 in eight steps across bar 2; the VOX chip fades | 6 |
| c03-magnalock | 3 Magnalock | deck 2 starts 150 ms off; one bar of drift, then side-ring nudges each frame to 100 ms; the magnet engages and snaps (+0 ms, chain locked) and holds | 6 |
| c04-search | 4 search | Space opens search, m c e m typed one per beat; ranked rows and fit lights | 5 |
| c05-faceplate | 6 faceplate | the on-screen controller guide; jog touch, CUE, EQ, crossfader one per beat | 5 |
| c06-sections | 7 section map | deck 1 playing 62 bars in, for a pan across deck 1's overview strip | 5 |
| c07-vocal-clash | 8 vocal clash | both decks with a vocal map; deck 2's vocal 8 bars away; the badge counts down (amber, red from 3 bars), hatched clash span | 6 |
| c08-pad-fx | 9 pad FX | PAD FX1 page; Roll, Echo, Crush, Trans held one beat each | 5 |
| c09-backspin | 10 backspin | platter touched, whipped back for 0.8 s, released, free spin runs down, play resumes | 5 |
| c10-themes | 11 themes | a theme per bar: The Birthday Massacre, The Prodigy, Aphex Twin, Type O Negative, Dimmu Borgir, Serato (no Classic) | 6, 1920x1080 |
| c11-track-list | 12 Track List | search open; the highlighted row's Track List key is clicked on three rows in turn; the count rises | 5 |
| c12-record | 13 cues/record | both decks playing, then the record dot fills and its time shows. No hot cues or loop: the harness sets neither (see BLOCKED.md) | 5 |

## Harness steps it relies on

- `analyse` with `bpm`: the made-up analysis at that tempo (the demo arrangement stretched onto the beat length), so
  the decks read 175.0 and the grid lands on the music's beats.
- `scale`: the window stays at that render scale between screenshots. Switching the scale per screenshot (what a
  `screenshot` with its own `scale` does) made back-to-back 2x captures alternate with 1x frames; `encode.py` fails a
  clip whose consecutive frames differ over most of the picture.
- `deckTime` (`on: true`): the performance clock (magnet hold, centre-zone dwell, jog release, platter) moves only
  with `wait`, by the span the decks move. Without it the clock ran on wall time while the decks moved only on
  `wait`, so a slow 4K frame looked like a seek to the magnet and the lock dropped and re-snapped every frame.

## Assumptions

- Shot 6 (C5) presses CUE (headphone cue) on deck 2 instead of PLAY: PLAY would stop a deck mid-clip.
- The beat-snap feature is called Magnalock in the promo; the app's own tooltip text is not changed here.
- Clips are silent; the edit lays the 175 BPM music under them.
