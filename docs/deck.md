# The decks

The bottom half: two decks, each with a section map, a waveform, a spinning
disc, and its BPM and key. Everything that moves the music is on the
controller — the screen shows you what's happening. For what each control
does, click the controller icon in the top bar.

## Stems

Sholto splits every track into four parts and groups them into three you can
play with: **vocals**, **instrumental** (bass and everything else), and
**drums**. Drop the vocal out, bring the beat back, all live.

**On screen:** the three chips under the disc — **VOX** (green), **INST**
(red), **DRMS** (blue), in that order. Filled in means you can hear that part; hollow with
coloured text means it's muted. The chips appear only once the stems are ready,
and they show state — they aren't buttons.

Mute stems with pads 1–3 on the SAMPLER page, or solo one with pads 5–7 (press the soloed pad again to bring all three back); ride their levels by holding a deck's **SHIFT** and turning **HI / MID / LOW** (vocals / instrumental / drums). Knob centre is full level; turning left fades the stem to silence. The controller guide in the top bar shows both.

Stems are built in. The first time, Sholto downloads Meta's htdemucs weights (84 MB). The first
analysis of a track takes a few seconds on an NVIDIA graphics card (with the optional GPU pack)
or a minute or two on the processor; after that it's instant. The four files are
cached under `~/.local/share/sholto/stems/` and are uncompressed — budget around
250 MB a track. Beat loops need them too, so a very fresh track won't loop for
the first few seconds.

## Play, pause and the brake

**Keyboard:** **P** for Deck 1, **Shift + P** for Deck 2.

Pausing doesn't cut the sound dead — the deck spins down like a turntable whose
motor was switched off, about half a second, then stops. Press again while it's
still slowing and it changes its mind and comes back up to speed. A deck won't
start until its beat detection has finished.

While a loop is running the platter is ignored, so a scrub can't drag the
playhead out of the loop.

The jog wheels, CUE buttons, and headphone/master blend are all on the
controller — see the controller guide (top bar) for what each one does.

## Loops

A loop of four bars — one phrase — snaps to the beat you're on, started and
exited from the controller (see the controller guide). **On screen:** the loop
shows on the waveform as a translucent band with bright edges at the loop in
and out points.

## Tempo

The tempo fader speeds the deck up or down — see the controller guide for the
fader and its range switch. **On screen:** while the fader is off centre, two
small chips pop out above and below the BPM in the disc — the original tempo on
top, the current range underneath.

## Beatgrid

Sholto's beat detection is good but not perfect. Two things fix it.

**Correcting a doubled or halved tempo** — click the BPM in the middle of the
disc to open the tuner, then press **½**. That's the one-tap fix for a slow
track read at twice its speed. The correction sticks to that track.

**Sliding the grid onto the kicks** — from the tuner, or from the keyboard:

| Control | What it does |
|---|---|
| **G** | Open the tuner on the deck you're working on |
| **↑ / ↓** | BPM ±0.1 (**Shift** for ±1) |
| **← / →** | Slide the grid ±10 ms (**Shift** for ±1 beat) |
| **⟲** in the tuner | Back to what the analysis found |
| **×** or **Esc** | Close |

The controller has its own coarse nudge for the quick fix when the downbeat
landed on the wrong beat of the bar — hold **Shift** and press **BEAT ◀ / ▶**; see the controller guide. If a loop is
running it moves with the grid, so you can tap until the loop sits right by
ear.

Once you've nudged a grid, the loop band on that deck's waveform turns **red**
— a reminder that this loop is on your grid, not the detected one.

Fix the spacing with **↑ / ↓** first, then line it up with **← / →**.

## EQ, filter and faders

These all live on the controller — see the controller guide (top bar) for what
each knob and fader does.

**On screen:** the waveform draws a thin horizontal line at the channel fader's
height, so you can see the level without looking down. And when a deck ends up
completely silent — fader down, or the crossfader all the way to the other side
— the whole deck panel washes red.

## Echo

A half-beat echo locked to the track's tempo, triggered from the controller —
see the controller guide. Switching it off stops feeding it but lets the tail
ring out — the classic echo-out, rather than a dead cut.

## Trans

A beat gate on the controller's PAD FX1 page: hold pad 4 and the deck is cut on
and off in time with the beat grid — the sound plays for the first half of each
chop and is cut for the second half — so the chops land on the beat however late
you press. Chops are a quarter of a beat long to start; the controller's **BEAT ◀ / ▶** buttons halve or double that, from 1/16 of a beat to 1 beat. Let go and the track
plays on, unbroken. Each cut fades in a few thousandths of a second, so there are
no clicks.

## Markers

**Keyboard:** **M** drops a marker on Deck 1 at the spot it's playing,
**Shift + M** on Deck 2. A short confirmation appears at the bottom of the
window, and the marker shows on the waveform as a hot-pink line with a flag on
top. Markers are saved with the track.

## MagneticLock

When both decks are playing, both analysed, and their tempos are within 4%, a green chain-link icon appears between the two discs: the
MagneticLock is available (the chain is drawn open). Nudge a deck with the jog wheel and, as the beats come
close, both waveforms glow green on the beat and the wheel gently holds. Let go
and that deck locks to the other one's grid, tempo included. Nothing to arm — it
just happens. It also snaps by itself when the phase meter's centre dot stays on the downbeat for a moment, and once locked it holds: the decks stay together until you grab a jog wheel, move a tempo fader, pause, loop or beat-jump one deck. While you're turning the wheel the glow becomes a full-height
green line on both decks, so you can see the two line up.

Once it has snapped (or you press **BEAT SYNC**), the chain closes on a green disc: the
decks are locked. Touching the jog wheel or the tempo fader, or the beats drifting
more than a few milliseconds apart, opens it again.

**Known limitation.** Sholto's beat grids assume a constant tempo: each track gets one BPM, fitted as a straight line through its beats. Sync (MagneticLock and BEAT SYNC) matches tempo and beat phase once. Once locked, the decks stay together until you take one back, but the grid itself is one tempo, so electronic tracks produced to a fixed grid stay locked. Tracks with a live drummer (disco, funk, rock) wander in tempo and will drift, and need nudging by hand. Rekordbox handles these with a "dynamic" beat grid; Sholto has no equivalent yet.

## Phase meter

The strip between the two decks shows how well they line up. Each deck has a beat
counter of four blocks (the wide one is beat 1; the lit block is the beat you are on).
In the middle a marker shows how far apart the two decks' beats are: a green circle on
the centre tick means in time, a yellow triangle pointing at the deck that is ahead
means a little off, and a red triangle with a bar means well off. The offset in
milliseconds sits to the right. It needs a beat grid on both decks.

## Section map

The strip above each waveform is the whole song at a glance. A row of section
names (**INTRO**, **BUILD**, **DROP**, **BREAK**, **VERSE**, **CHORUS**,
**BRIDGE**, **OUTRO**) sits over a coloured underline per section, each block sized
by its length in bars and labelled with it (for example **DROP 16**). Faint phrase
lines mark every 8, 16 and 32 bars, so you can see where the next phrase starts. Below it
the entire track is drawn in your waveform style (3-BAND or RGB) on a faint tint
of the section's colour. What you have already played is dimmed, a line marks
where you are, small
triangles mark your cues, an orange flag marks the deck's CUE-button cue point and a tinted span marks an active loop. The colours come
from your theme. It is display-only — clicking it does nothing; use the platter
or **SHIFT + CUE** to move.

## Waveform

The big scrolling view. The playhead is the vertical line down the middle; the
track moves under it. The music itself is drawn in one of two styles — **3-BAND**
(bass outermost, mids in the middle, highs and transients in the core) or **RGB**
(fine stripes coloured by the mix playing at each instant) — in your theme's
colours; see [waveforms.md](waveforms.md).

| What you see | What it means |
|---|---|
| Full-height vertical lines | Downbeats — the 1 of each bar |
| Small ticks along the top | The other beats |
| Thin green bars in the middle | Where the vocals are. They grey out when VOX is muted |
| Translucent band with bright edges | The active loop (red if you've nudged the grid) |
| Red hatching with red bars top and bottom | Both decks' vocals will overlap here (a thinner dashed hatch means one vocal is muted). A badge in the strip between the decks counts down to it, and a red frame pulses while it is happening |
| Hot-pink line with a flag | A marker you dropped |
| Thin horizontal line | The channel fader's level |
| Green glow on a beat | MagneticLock |

Height is loudness, so a quiet intro reads short and the drop reads tall. Move
the tempo fader and the waveform squeezes or stretches to match.

## Disc and BPM ring

The disc turns once per bar, in time with the track. Its outer ring is your
progress: **green** at the start, through yellow and orange, to **red** at the
end, flashing over the last tenth — the deck's **BEAT SYNC** light on the
controller flashes with it. Behind the number, three soft glows in your theme's waveform colours (bass bottom-left, mids right, highs on top) brighten with whatever is playing under the playhead. The number in the middle is the live BPM; click it
to open the tempo and beatgrid tuner.

## Key chip and Camelot

Under the title is the track's key as a Camelot code — **8A**, **12B** and so
on. Same number, same key; one step around the wheel, or the same number with
the other letter, and it will mix harmonically. The chip's colour matches that
key in the library list, and the library outlines every chip that mixes with
what's on the decks.
