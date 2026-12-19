"""Writes the harness scenarios behind the promo video's screen captures (C1-C12).

Usage: scenarios.py WORKDIR [SCALE]. Expects WORKDIR/library (made by capture.sh from ../DocScreenshots/tracks.tsv,
the made-up demo library: never the real one); writes WORKDIR/sc/cNN-name.json, whose frames land in
WORKDIR/raw/cNN-name/NNNN.png (encode.py turns them into cNN-name.mp4).

Every capture is the same session, so the whole ad looks like one: window 1920x1080, theme The Birthday Massacre,
deck 1 = Aurelia Vance - Midnight Circuit (Extended Mix), deck 2 = Lumen Society - Signal Fire, both given a made-up
analysis at 175 BPM (the promo music's tempo: the "analyse" step's "bpm"), so the decks read 175.0 and the beats on
screen land on the music's beats. Deck time is stepped exactly 1/30 s per frame ("wait" advances the decks exactly),
so a clip plays in real time at 30 fps. Each clip carries one bar of handle at each end, so its length is the plan's
length plus two bars.

SCALE is the render scale of the frames (default 2: 3840x2160, for the edit to zoom into). C10 (themes) is always
shot at 1x. About one 2x frame in 18 draws at 1x inside the 2x canvas (its top-left quarter, the rest black), so
every 2x frame is shot twice at the same deck time and encode.py keeps the take that fills the canvas."""
import json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
S = os.path.abspath(sys.argv[1]); LIB = f"{S}/library"
SCALE = float(sys.argv[2]) if len(sys.argv) > 2 else 2
ROWS = [l.rstrip('\n').split('\t') for l in open(f"{HERE}/../DocScreenshots/tracks.tsv")]
THEMES = ["Classic", "Serato", "Front Line Assembly", "Silence Groove", "Jeremy Soule", "Type O Negative",
          "The Birthday Massacre", "Pantera", "Dimmu Borgir", "Aphex Twin", "The Prodigy"]
HERO = "The Birthday Massacre"
BPM = 175.0
BEAT = 60 / BPM; BAR = 4 * BEAT
FPS = 30; FRAME = 1 / FPS
DECK1 = ("Aurelia Vance", "Midnight Circuit (Extended Mix)")
DECK2 = ("Lumen Society", "Signal Fire")
# The demo rows keep their own tempo, lifted into the drum & bass range (+47: 120-130 becomes 167-177) so the
# search's fit lights read sensibly against 175; the two deck tracks show 175 like their decks.
LIFT = 47

def idx(artist):
    return [r[0] for r in ROWS].index(artist)

def apply_theme(name):
    i = THEMES.index(name)
    return ([{"action": "click", "target": "LayoutWizard"}, {"action": "key", "key": "Home"}]
            + [{"action": "key", "key": "Right"}] * i
            + [{"action": "key", "key": "Enter"}, {"action": "key", "key": "D2"}, {"action": "key", "key": "Enter"}])

def library(theme=HERO):
    a = [{"action": "click", "target": "WindowSize:1920x1080"}, {"action": "scan", "dir": LIB},
         {"action": "controller", "on": True}] + apply_theme(theme)
    for ar, t, d, b, k in ROWS:
        bpm = BPM if (ar, t) in (DECK1, DECK2) else float(b) + LIFT
        a.append({"action": "row", "track": f"{LIB}/{ar} - {t}.mp3", "bpm": bpm, "camelot": k})
    return a

def load(deck, artist, vocals=False):
    ar, t, d, b, k = ROWS[idx(artist)]
    step = {"action": "analyse", "deck": deck, "seconds": float(d), "camelot": k, "bpm": BPM}
    if vocals: step["vocals"] = True
    return [{"action": "click", "target": "TrackList", "index": idx(artist)}, {"action": "key", "key": f"D{deck}"},
            step, {"action": "play", "deck": deck}]

def session(x=16 * BAR, y=16 * BAR, vocals=False, theme=HERO):
    """Both decks playing: deck 1 has run x + y seconds, deck 2 y seconds. x a whole number of bars (+ under 40 ms)
    puts the downbeats together and the magnet locks; anything else leaves them that far apart."""
    a = library(theme) + load(1, DECK1[0], vocals) + [{"action": "wait", "seconds": x}]
    a += load(2, DECK2[0], vocals) + [{"action": "wait", "seconds": y}]
    # Park the library highlight on a row away from the two deck tracks, as the doc scenarios do.
    a += [{"action": "click", "target": "TrackList", "index": 7}]
    return a

class Clip:
    """A run of frames: each frame is its gestures/keys, one exact 1/30 s step of deck time, then a screenshot."""
    def __init__(self, name, scale=None):
        self.name = name; self.scale = scale or SCALE; self.n = 0; self.actions = []
        os.makedirs(f"{S}/raw/{name}", exist_ok=True)

    def frame(self, *steps):
        self.actions += list(steps)
        self.actions += [{"action": "wait", "seconds": FRAME},
                         {"action": "screenshot", "out": f"{S}/raw/{self.name}/{self.n:04d}.png",
                          "scale": self.scale, "seconds": 0.05}]
        if self.scale != 1:
            # A second take of the same deck time: about one 2x frame in 18 draws at 1x in the canvas's top-left
            # quarter; encode.py keeps whichever take filled the canvas.
            self.actions.append({"action": "screenshot", "out": f"{S}/raw/{self.name}/{self.n:04d}-b.png",
                                 "scale": self.scale, "seconds": 0.02})
        self.n += 1

    def bars(self, count, at=None):
        """count bars of frames; at(i) gives the steps before frame i of this run (i from 0)."""
        for i in range(round(count * BAR * FPS)):
            self.frame(*(at(i) if at else []))

def write(name, setup, clip):
    os.makedirs(f"{S}/sc", exist_ok=True)
    # deckClock: the magnet's and the jog's clock moves with the decks (1/30 s a frame), not with the wall clock;
    # a 2x frame takes about half a second to render, which otherwise reads as a jump and drops the magnet's lock.
    json.dump({"deckClock": True, "actions": setup + clip.actions}, open(f"{S}/sc/{name}.json", "w"), indent=1)

def beat_frame(b):
    """Frame index (from the start of a run) of beat b."""
    return round(b * BEAT * FPS)

def gesture(event, deck=1, **kw):
    return {"action": "gesture", "event": event, "deck": deck, **kw}

# C1 hook: both decks playing, phase locked (deck 1 a whole number of bars + 30 ms ahead: the centre snap locks it).
c = Clip("c01-hook"); c.bars(6)
write("c01-hook", session(x=16 * BAR + 0.03), c)

# C2 stems: Shift held, HI (vocals) turned 0.5 -> 0.0 across beats 1-4 of the bar after the handle; the VOX chip fades.
c = Clip("c02-stems")
ramp0, ramp1 = beat_frame(4), beat_frame(8)
def c2(i):
    s = [gesture("DeckShift", on=True)] if i == 0 else []
    if ramp0 <= i <= ramp1:
        s.append(gesture("EqMoved", band="High", value=round(0.5 * (1 - (i - ramp0) / (ramp1 - ramp0)), 4)))
    return s
c.bars(6, c2)
write("c02-stems", session(x=16 * BAR + 0.03), c)

# C3 Magnalock: deck 2 starts 200 ms behind deck 1's downbeats. After the handle bar, a small forward nudge on deck 2's
# jog ring every frame closes the gap (the phase meter's arrow shrinks); when the hand lets go with the beats close,
# Magnalock snaps deck 2 onto deck 1's downbeat and the link turns green.
NUDGES = int(os.environ.get("PROMO_C3_NUDGES", "50"))
c = Clip("c03-magnalock")
def c3(i):
    if beat_frame(4) <= i < beat_frame(4) + NUDGES:
        return [gesture("JogRotated", deck=2, delta=3, jogSource="ring")]
    return []
c.bars(6, c3)
write("c03-magnalock", session(x=16 * BAR + 0.20), c)

# C4 search: search open, then the initials m, c, e, m typed one per beat (Midnight Circuit (Extended Mix)).
c = Clip("c04-search")
def c4(i):
    for n, ch in enumerate("mcem"):
        if i == beat_frame(4 + n): return [{"action": "type", "text": ch}]
    return []
c.bars(5, c4)
write("c04-search", session(x=16 * BAR + 0.03) + [{"action": "database"}, {"action": "key", "key": "Space"},
                                                   {"action": "wait", "seconds": FRAME}], c)

# C5 faceplate: the on-screen controller guide; a hand on deck 1's platter, an EQ turn, the crossfader, then PLAY on
# deck 2 (pause) and PLAY again on the next downbeat.
c = Clip("c05-faceplate")
def c5(i):
    s = []
    if i == beat_frame(4): s.append(gesture("JogTouch", on=True))
    if i == beat_frame(5): s.append(gesture("JogTouch", on=False))
    if beat_frame(5) <= i < beat_frame(6):
        s.append(gesture("EqMoved", band="Low", value=round(0.5 - 0.3 * (i - beat_frame(5)) / (beat_frame(6) - beat_frame(5)), 4)))
    if i == beat_frame(6.5): s.append(gesture("EqMoved", band="Low", value=0.5))
    if beat_frame(6) <= i < beat_frame(7):
        s.append({"action": "gesture", "event": "CrossfaderMoved",
                  "value": round(0.5 - 0.3 * (i - beat_frame(6)) / (beat_frame(7) - beat_frame(6)), 4)})
    if i == beat_frame(7.5): s.append({"action": "gesture", "event": "CrossfaderMoved", "value": 0.5})
    if i in (beat_frame(7), beat_frame(8)): s.append(gesture("PlayPressed", deck=2))
    return s
c.bars(5, c5)
write("c05-faceplate", session(x=16 * BAR + 0.03) + [{"action": "click", "target": "FaceplateButton"},
                                                      {"action": "wait", "seconds": FRAME}], c)

# C6 section map: both decks playing; the edit pans across deck 1's overview strip.
c = Clip("c06-sections"); c.bars(5)
write("c06-sections", session(x=16 * BAR + 0.03), c)

# C7 vocal clash: both decks carry the made-up vocal map (24 s of vocal from 20 s, every 40 s). Deck 2 sits at 30 s,
# inside a vocal; deck 1 at 30 s + 17 bars (53.3 s), so its next vocal (60 s) arrives about 4.9 bars in: the badge
# counts down through the clip and turns to a clash near its end.
c = Clip("c07-vocal-clash"); c.bars(6)
write("c07-vocal-clash", session(x=17 * BAR + 0.03, y=30.0, vocals=True), c)

# C8 pad FX: deck 1's pads on PAD FX1; ROLL, ECHO, CRUSH, TRANS held one beat each.
c = Clip("c08-pad-fx")
FX = ["RollHold", "EchoHold", "CrushHold", "TransHold"]
def c8(i):
    s = [gesture("PadPageSelected", page="PadFx1")] if i == 0 else []
    for n, fx in enumerate(FX):
        if i == beat_frame(4 + n): s.append(gesture(fx, on=True))
        if i == beat_frame(5 + n) - 1: s.append(gesture(fx, on=False))
    return s
c.bars(5, c8)
write("c08-pad-fx", session(x=16 * BAR + 0.03), c)

# C9 backspin: a hand on deck 1's platter whips it back for half a second, lets go, and the platter spins down.
c = Clip("c09-backspin")
spin0 = beat_frame(4); spin1 = spin0 + 15
release = [-300, -240, -180, -120, -80, -40, -20]
def c9(i):
    s = []
    if i == spin0: s.append(gesture("JogTouch", on=True))
    if spin0 <= i < spin1: s += [gesture("JogRotated", delta=-120), gesture("JogRotated", delta=-120)]
    if i == spin1: s.append(gesture("JogTouch", on=False))
    if spin1 <= i < spin1 + len(release): s.append(gesture("JogRotated", delta=release[i - spin1]))
    return s
c.bars(5, c9)
write("c09-backspin", session(x=16 * BAR + 0.03), c)

# C10 themes: both decks playing, a new theme each bar (no Classic: its bright flash). Always 1x.
c = Clip("c10-themes", scale=1)
ORDER = ["The Birthday Massacre", "The Prodigy", "Aphex Twin", "Type O Negative", "Dimmu Borgir", "Serato"]
per_bar = round(BAR * FPS)
def c10(i):
    # bar 0 is the handle (The Birthday Massacre, as set up); each later bar switches; the last bar is Serato's handle.
    b, f = divmod(i, per_bar)
    if f == 0 and 1 <= b < len(ORDER): return apply_theme(ORDER[b])
    return []
c.bars(len(ORDER) + 1, c10)
write("c10-themes", session(x=16 * BAR + 0.03), c)

# C11 Track List: search open; the Track List key on two rows clicked, a beat apart; the Track List count rises.
c = Clip("c11-track-list")
def c11(i):
    if i == beat_frame(4): return [{"action": "click", "target": "SearchRowList", "index": 0}]
    if i == beat_frame(6): return [{"action": "click", "target": "SearchRowList", "index": 2}]
    return []
c.bars(5, c11)
write("c11-track-list", session(x=16 * BAR + 0.03) + [{"action": "database"}, {"action": "key", "key": "Space"},
                                                       {"action": "wait", "seconds": FRAME}], c)

# C12 cues/record: four hot cues set on deck 1 (HOT CUE pads 1-4, one per beat), a 1-bar loop, then the mix recording.
c = Clip("c12-cues-record")
def c12(i):
    s = []
    for n in range(4):
        if i == beat_frame(4 + n): s.append({"action": "midi", "midiChannel": 8, "note": n, "isDown": True})
        if i == beat_frame(4 + n) + 2: s.append({"action": "midi", "midiChannel": 8, "note": n, "isDown": False})
    if i == beat_frame(8): s.append(gesture("BeatLoopToggle", bars=1))
    if i == beat_frame(12): s.append({"action": "click", "target": "RecordMix"})
    return s
c.bars(5, c12)
write("c12-cues-record", session(x=16 * BAR + 0.03), c)
