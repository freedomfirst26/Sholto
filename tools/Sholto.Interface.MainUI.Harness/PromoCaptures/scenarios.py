"""Writes the harness scenarios behind the promo video's screen captures (C1-C12).

Usage: scenarios.py WORKDIR. Expects WORKDIR/library (made by capture.sh from ../DocScreenshots/tracks.tsv: the
made-up demo library, never the real one); writes WORKDIR/sc/cNN-name.json, whose frames land in
WORKDIR/raw/cNN-name/NNNN.png (encode.py turns them into cNN-name.mp4).

One session look for every capture: window 1920x1080, theme The Birthday Massacre (3-BAND waveforms),
deck 1 = Aurelia Vance - Midnight Circuit (Extended Mix), deck 2 = Lumen Society - Signal Fire, both given the
made-up analysis at 175 BPM (the promo music's tempo; the "bpm" field of the "analyse" step), so the beats on
screen land on the music's beats. Deck time is stepped 1/30 s per frame ("wait" moves the decks exactly), and the
"deckTime" step ties the performance clock (magnet hold and dwell, jog release) to it, so the magnet behaves the
same frame by frame however long a 4K frame takes to render.
Frames are 2x (3840x2160) through the sticky "scale" step, which keeps the window at 2x between shots: switching
the scale per screenshot is what made back-to-back 2x captures alternate between 2x and 1x. C10 (themes) is 1x.
Every clip has one bar of handle at each end on top of the length the edit uses."""
import json, os, sys

S = os.path.abspath(sys.argv[1]); LIB = f"{S}/library"
HERE = os.path.dirname(os.path.abspath(__file__))
ROWS = [l.rstrip('\n').split('\t') for l in open(f"{HERE}/../DocScreenshots/tracks.tsv")]
THEMES = ["Classic", "Serato", "Front Line Assembly", "Silence Groove", "Jeremy Soule", "Type O Negative",
          "The Birthday Massacre", "Pantera", "Dimmu Borgir", "Aphex Twin", "The Prodigy"]
HERO = "The Birthday Massacre"
BPM = 175.0
BEAT = 60.0 / BPM
BAR = 4 * BEAT
FPS = 30
FRAME = 1.0 / FPS
DECK1 = ("Aurelia Vance", "Midnight Circuit (Extended Mix)", "8A")
DECK2 = ("Lumen Society", "Signal Fire", "8B")
# the list sorts by artist, so the rows sit in tracks.tsv order
ROW1 = [r[0] for r in ROWS].index(DECK1[0])
ROW2 = [r[0] for r in ROWS].index(DECK2[0])
SECONDS = {r[0]: float(r[2]) for r in ROWS}

def apply_theme(name):
    return [{"action": "click", "target": "LayoutWizard"}, {"action": "key", "key": "Home"}] + \
        [{"action": "key", "key": "Right"}] * THEMES.index(name) + \
        [{"action": "key", "key": "Enter"}, {"action": "key", "key": "D2"}, {"action": "key", "key": "Enter"}]

def g(event, deck=None, **kw):
    d = {"action": "gesture", "event": event, **kw}
    if deck is not None: d["deck"] = deck
    return d

def base(head_start, deck2_run, vocals=False, theme=HERO):
    """The shared setup: library, theme, deck 1 playing for head_start s, then deck 2 started and both run for
    deck2_run s. A head start of whole bars keeps the two grids (both from 0 s) on the same downbeat."""
    a = [{"action": "deckTime", "on": True}, {"action": "click", "target": "WindowSize:1920x1080"},
         {"action": "scan", "dir": LIB}, {"action": "controller", "on": True}] + apply_theme(theme)
    for ar, t, _d, b, k in ROWS:
        a.append({"action": "row", "track": f"{LIB}/{ar} - {t}.mp3",
                  "bpm": BPM if ar in (DECK1[0], DECK2[0]) else float(b), "camelot": k})
    for n, (row, (artist, _t, key), wait) in enumerate(((ROW1, DECK1, head_start), (ROW2, DECK2, deck2_run)), 1):
        a += [{"action": "click", "target": "TrackList", "index": row}, {"action": "key", "key": f"D{n}"},
              {"action": "analyse", "deck": n, "seconds": SECONDS[artist], "camelot": key, "bpm": BPM, "vocals": vocals},
              {"action": "play", "deck": n}]
        if wait > 0: a.append({"action": "wait", "seconds": wait})
    # Half a second in frame-sized steps: a long "wait" is one jump of the deck-time clock, and the magnet's centre
    # snap needs its dwell to pass over several ticks, so this lets it lock before the first frame.
    return a + [{"action": "wait", "seconds": FRAME}] * 15

class Clip:
    """Frames of one clip: each frame = the steps due on it, then 1/30 s of deck time, then a screenshot."""
    def __init__(self, name, scale=2):
        self.name = name; self.steps = []; self.n = 0
        if scale != 1: self.steps.append({"action": "scale", "scale": scale})
    def frame(self, *steps, settle=0.05):
        self.steps += list(steps)
        self.steps += [{"action": "wait", "seconds": FRAME},
                       {"action": "screenshot", "out": f"{S}/raw/{self.name}/{self.n:04d}.png", "seconds": settle}]
        self.n += 1
    def run(self, bars):
        for _ in range(frames(bars)): self.frame()

def frames(bars): return round(bars * BAR * FPS)

def write(name, setup, clip):
    os.makedirs(f"{S}/sc", exist_ok=True); os.makedirs(f"{S}/raw/{name}", exist_ok=True)
    json.dump({"actions": setup + clip.steps}, open(f"{S}/sc/{name}.json", "w"), indent=1)

def beat_frames(beat):
    """Frame index at which beat `beat` (0-based, counted from the first frame) starts."""
    return round(beat * BEAT * FPS)

def timeline(name, bars, events, setup, scale=2):
    """A clip `bars` long, with events = {beat: [steps]} fired on the frame each beat starts."""
    c = Clip(name, scale)
    due = {}
    for beat, steps in events.items(): due.setdefault(beat_frames(beat), []).extend(steps)
    for f in range(frames(bars)): c.frame(*due.get(f, []))
    write(name, setup, c)

LOCKED = 32 * BAR  # deck 1 is 32 bars in when deck 2 starts: grids on the same downbeat

# C1 hook: both decks playing, phase locked. 4 bars + handles.
timeline("c01-hook", 6, {}, base(LOCKED, 16 * BAR))

# C2 stems: Shift held, the HI knob (vocal stem level) rides 0.5 -> 0 across the four beats of bar 2; the VOX chip fades.
# eight steps of 1/16 across the bar (two per beat), so the fade reads as a ride, not a switch
events = {2: [g("DeckShift", 1, on=True)]}
for i in range(8): events.setdefault(4 + i * 0.5, []).append(g("EqMoved", 1, band="High", value=round(0.5 - 0.0625 * (i + 1), 4)))
timeline("c02-stems", 6, events, base(LOCKED, 16 * BAR))

# C3 Magnalock: deck 2 starts 150 ms behind the grid; one bar of drift, then small side-ring nudges each frame
# pull it in until the magnet engages and snaps (green glow, chain locked, offset +0 ms), then it holds.
c = Clip("c03-magnalock")
for _ in range(frames(1)): c.frame()
for _ in range(16): c.frame(g("JogRotated", 2, delta=3, jogSource="ring"))
c.run(6 - 1 - 16 / (BAR * FPS))
write("c03-magnalock", base(LOCKED + 0.150, 16 * BAR), c)

# C4 search: database attached, Space opens search, m c e m typed one per beat; ranked rows and fit lights.
setup = base(LOCKED, 16 * BAR) + [{"action": "database"}]
events = {2: [{"action": "key", "key": "Space"}]}
for i, ch in enumerate("mcem"): events[4 + i] = [{"action": "type", "text": ch}]
timeline("c04-search", 5, events, setup)

# C5 faceplate: the on-screen controller guide; JogTouch, CUE, EQ and crossfader one per beat, each lights its control.
setup = base(LOCKED, 16 * BAR) + [{"action": "click", "target": "FaceplateButton"}, {"action": "wait", "seconds": 1.0}]
events = {4: [g("JogTouch", 1, on=True)], 5: [g("JogTouch", 1, on=False), g("CueToggle", 2)],
          6: [g("EqMoved", 1, band="Low", value=0.3)], 7: [g("CrossfaderMoved", value=0.3)],
          8: [g("EqMoved", 1, band="Low", value=0.5)], 9: [g("CrossfaderMoved", value=0.5), g("CueToggle", 2)]}
timeline("c05-faceplate", 5, events, setup)

# C6 section map: both decks playing across a section change on deck 1's overview strip (the edit pans across it).
timeline("c06-sections", 5, {}, base(46 * BAR, 16 * BAR))

# C7 vocal clash: both decks carry a vocal map (24 s of vocal from 20 s, every 40 s). Deck 1 is mid-vocal; deck 2's
# next vocal starts 8 bars after the first frame, so the badge counts down (amber, red from 3 bars) and the
# hatched span shows where they overlap. Deck 2 runs for ~9 s first, so the magnet has locked before frame 0.
d2 = 20.0 - 8 * BAR
d1_head = 10 * BAR  # whole bars: still locked; deck 1 then sits at 10 bars + d2 = ~25 s, inside its 20-44 s vocal
timeline("c07-vocal-clash", 6, {}, base(d1_head, d2, vocals=True))

# C8 pad FX: PAD FX1 page; Roll held one beat, then Echo, Crush, Trans one per beat; the FX label on deck 1.
events = {2: [g("PadPageSelected", 1, page="PadFx1")],
          4: [g("RollHold", 1, on=True)], 5: [g("RollHold", 1, on=False), g("EchoHold", 1, on=True)],
          6: [g("EchoHold", 1, on=False), g("CrushHold", 1, on=True)], 7: [g("CrushHold", 1, on=False), g("TransHold", 1, on=True)],
          8: [g("TransHold", 1, on=False)]}
timeline("c08-pad-fx", 5, events, base(LOCKED, 16 * BAR))

# C9 backspin: deck 1's platter touched and whipped back for a second, released, the free spin runs down, play resumes.
c = Clip("c09-backspin")
for _ in range(frames(1)): c.frame()
c.frame(g("JogTouch", 1, on=True))
half = {"action": "wait", "seconds": FRAME / 2}
for _ in range(24): c.frame(g("JogRotated", 1, delta=-120), half, g("JogRotated", 1, delta=-120))
c.frame(g("JogTouch", 1, on=False))
for d in (-300, -240, -180, -120, -80, -40, -20): c.frame(g("JogRotated", 1, delta=d, jogSource="ring"))
c.run(5 - 1 - (1 + 24 + 1 + 7) / (BAR * FPS))
write("c09-backspin", base(LOCKED, 16 * BAR), c)

# C10 themes: both decks playing, a theme applied on each bar. No Classic (its bright flash). 1x, the whole window.
SHOW = ["The Birthday Massacre", "The Prodigy", "Aphex Twin", "Type O Negative", "Dimmu Borgir", "Serato"]
events = {4 * i: apply_theme(t) for i, t in enumerate(SHOW) if i > 0}
timeline("c10-themes", len(SHOW), events, base(LOCKED, 16 * BAR), scale=1)

# C11 Track List: search open; a row is clicked and its Track List key clicked, then the next row, then the next;
# the Track List count in the rail rises. (Ctrl+L does the same but only with the search keyboard shortcuts on, and
# they are off by default.)
setup = base(LOCKED, 16 * BAR) + [{"action": "database"}, {"action": "key", "key": "Space"}, {"action": "wait", "seconds": 1.0}]
add = [{"action": "click", "target": "SearchRowTrackList"}]
def row(i): return [{"action": "click", "target": "SearchRow", "index": i}]
events = {4: add, 6: row(1), 8: add, 10: row(2), 12: add}
timeline("c11-track-list", 5, events, setup)

# C12 record: both decks playing, then the record dot fills and its time shows (the App's state an hour into a
# recording). Hot cues and a loop are not shown: in the harness the pads set no cue (the deck's hot-cue store is
# never ready for a harness load) and the deck refuses a loop without stems (the harness's stems are a placeholder).
# See BLOCKED.md at the repo root.
timeline("c12-record", 5, {6: [{"action": "click", "target": "RecordMix"}]}, base(LOCKED, 16 * BAR))
