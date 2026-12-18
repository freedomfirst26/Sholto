"""Writes the harness scenarios behind the marketing-site animations and stills.

Usage: scenarios.py WORKDIR. Expects WORKDIR/library (made by capture.sh from ../DocScreenshots/tracks.tsv);
writes WORKDIR/sc/*.json, whose screenshots land in WORKDIR/raw/<scenario>-NN.png (and encode.py reads them).
Sequences are shot at 1x: back-to-back 2x screenshots alternate (every other frame renders at 1x in a 2x canvas).
Single 2x/3x stills are fine. The tracks are REAL: symlinks to files in the user's library, with their real stored analysis (waveform, 3-BAND detail, grid)
read from a snapshot of his library database (the "analyse" step's db + track fields), so nothing on screen is made up."""
import json, os, sys
HERE=os.path.dirname(os.path.abspath(__file__))
S=os.path.abspath(sys.argv[1]); LIB=f"{S}/library"
import re, shutil, sqlite3, struct
REAL_DB=os.path.expanduser("~/.local/share/sholto/library.db")
MUSIC_DIR=os.path.expanduser("~/.config/sholto")
# Real tracks only: the ones whose stored analysis the current app can read (blob version >= 7, with the fine 3-BAND waveform).
STORM="/media/s/Data/Music/Library/other/Seba - Storm.mp3"
TIME="/media/s/Data/Music/Library/other/Seba - Time will Tell.mp3"
def snapshot(work):
    db=f"{work}/library.db"
    for e in ("","-wal","-shm"):
        if os.path.exists(REAL_DB+e): shutil.copy(REAL_DB+e,db+e)
    return db
DB=snapshot(S)
def blob_grid(path):
    c=sqlite3.connect(DB); r=c.execute("select b.Data from BasicAnalyses b join Tracks t on t.Id=b.TrackId where t.Path=?",(path,)).fetchone()[0]
    ver,=struct.unpack_from("<I",r,0); bpm,=struct.unpack_from("<d",r,4); o=16
    for _ in range(5):
        n,=struct.unpack_from("<i",r,o); o+=4+4*n
    n,=struct.unpack_from("<i",r,o); beats=struct.unpack_from(f"<{n}d",r,o+4); o+=4+8*n
    n,=struct.unpack_from("<i",r,o); downs=struct.unpack_from(f"<{n}d",r,o+4)
    return ver,bpm,beats,downs
def db_rows():
    """Real tracks for the library list: DnB, electronica and house with a stored analysis, plus the Seba tracks."""
    c=sqlite3.connect(DB); out=[]
    for p,ar,ti,g,b,k in c.execute("select t.Path,t.Artist,t.Title,t.Genre,b.Data,k.Data from BasicAnalyses b join Tracks t on t.Id=b.TrackId left join KeyAnalyses k on k.TrackId=t.Id where t.Path like '%/Library/%'"):
        if not os.path.exists(p): continue
        if not (p==STORM or p==TIME or g in ("Drum & Bass","Electronica","House")) or "Seba - It Aint" in p: continue
        bpm,=struct.unpack_from("<d",b,4); m=re.search(rb"(\d{1,2}[AB])$",k or b""); out.append((p,ar,ti,bpm,m.group(1).decode() if m else None))
    return out
ROWS=db_rows()
CAMELOT={p:k for p,_,_,_,k in ROWS}
BPM={p:b for p,_,_,b,_ in ROWS}
os.makedirs(LIB,exist_ok=True)
for f in os.listdir(LIB): os.remove(f"{LIB}/{f}")
for p,*_ in ROWS: os.symlink(p,f"{LIB}/{os.path.basename(p)}")
def idx(path):
    """Row index of a track in the list (the library lists by artist, then title)."""
    order=sorted(ROWS,key=lambda r:(r[1].lower(),r[2].lower())); return [r[0] for r in order].index(path)
def lnk(p): return f"{LIB}/{os.path.basename(p)}"
THEMES=["Classic","Serato","Front Line Assembly","Silence Groove","Jeremy Soule","Type O Negative",
        "The Birthday Massacre","Pantera","Dimmu Borgir","Aphex Twin","The Prodigy"]
SITE_THEMES=["The Birthday Massacre","Classic","Aphex Twin","Type O Negative","The Prodigy","Serato"]
HERO="The Birthday Massacre"
def apply_theme(n):
    i=THEMES.index(n)
    return [{"action":"click","target":"LayoutWizard"},{"action":"key","key":"Home"}]+[{"action":"key","key":"Right"}]*i+[
        {"action":"key","key":"Enter"},{"action":"key","key":"D1"},{"action":"key","key":"Enter"}]
def shot(name,scale=1,sec=None):
    d={"action":"screenshot","out":f"{S}/raw/{name}.png","scale":scale}
    if sec is not None: d["seconds"]=sec
    return d
def lib(theme=HERO):
    NAV["cur"]=None
    a=[{"action":"scan","dir":LIB},{"action":"controller","on":True}]+apply_theme(theme)
    for p,_,_,b,k in ROWS: a.append({"action":"row","track":lnk(p),"bpm":round(b,1),"camelot":k})
    return a
NAV={"cur":None}
def goto(path):
    """Selects a row: a click on row 0 first (only the visible rows exist), then Down/Up presses, since the list scrolls with them."""
    i=idx(path); s=[]
    if NAV["cur"] is None: s=[{"action":"click","target":"TrackList","index":0}]; NAV["cur"]=0
    d=i-NAV["cur"]; NAV["cur"]=i
    return s+[{"action":"key","key":"Down" if d>0 else "Up"}]*abs(d)
def deck(a,n,path,wait):
    secs=blob_grid(path) and sqlite3.connect(DB).execute("select DurationSecs from Tracks where Path=?",(path,)).fetchone()[0]
    return a+[]+goto(path)+[{"action":"key","key":f"D{n}"},
        {"action":"analyse","deck":n,"seconds":secs,"camelot":CAMELOT.get(path),"db":DB,"track":path},{"action":"play","deck":n},{"action":"wait","seconds":wait}]
def load1(a,wait): return deck(a,1,STORM,wait)
def lock_x(): # deck 1 head start (s) that lines the two downbeat grids up: whole bars + the grids' first-downbeat difference
    _,bpm,_,d1=blob_grid(STORM); _,_,_,d2=blob_grid(TIME); bar=240.0/bpm; return (d1[0]-d2[0])%bar
def decks(a,x=None,y=50):
    if x is None: x=lock_x()+bar_count()*(240.0/175.0)
    return deck(deck(a,1,STORM,x),2,TIME,y)
def bar_count(): return 40
LOCKED30=lock_x()+30*(240.0/175.0)  # a locked head start of 30 bars
def search_open(a): return load1(a,5)+[{"action":"database"},{"action":"key","key":"Space"},{"action":"wait","seconds":1.0}]
def write(n,a):
    os.makedirs(f"{S}/sc",exist_ok=True); os.makedirs(f"{S}/raw",exist_ok=True)
    json.dump({"actions":a},open(f"{S}/sc/{n}.json","w"),indent=1)

# decks: one bar of both decks playing, waveforms scrolling
a=decks(lib())
for i in range(24): a+=[{"action":"wait","seconds":0.08},shot(f"decks-{i:02d}",1,0.05)]
write("decks",a)
# search: initials typed letter by letter
a=search_open(lib())+[shot("search-00",1,0.6)]
for i,ch in enumerate("upom"): a+=[{"action":"type","text":ch},shot(f"search-{i+1:02d}",1,0.6)]
write("search",a)
# searchrow: the highlighted search row with its three keys, one 2x still
write("searchrow",search_open(lib())+[shot("searchrow",2,0.6)])
# stems: deck 1 playing; pad mutes VOX, then DRMS, then both come back (two settled shots per state)
a=decks(lib(),x=LOCKED30,y=20); n=0; s=[]
def SS():
    global n; r=shot(f"stems-{n:02d}",1,0.15); n+=1; return r
s+=[SS(),SS()]
for g in (1,0,0,1): s+=[{"action":"gesture","event":"StemToggle","deck":1,"group":g},SS(),SS()]
write("stems",a+s)
# stemeq: Shift + the EQ knobs ride the stem levels. HI = vocals, MID = instrumental, LOW = drums; knob centre (0.5) is full level, fully left is silent.
# Shift is held throughout and the knobs are driven as the controller's EQ turns (the real EqMoved gesture); the chips under the disc fade with the level.
a=decks(lib(),x=LOCKED30,y=20); n=0; s=[{"action":"gesture","event":"DeckShift","deck":1,"on":True}]
def SE():
    global n; r=shot(f"stemeq-{n:02d}",1,0.15); n+=1; return r
def knob(band,v): return {"action":"gesture","event":"EqMoved","deck":1,"band":band,"value":v}
s+=[SE(),SE()]
for v in (0.4,0.3,0.2,0.1,0.0): s+=[knob("High",v),SE()]
s+=[SE()]
for v in (0.1,0.2,0.3,0.4,0.5): s+=[knob("High",v),SE()]
for v in (0.4,0.3,0.2,0.1,0.0): s+=[knob("Low",v),SE()]
s+=[SE()]
for v in (0.1,0.2,0.3,0.4,0.5): s+=[knob("Low",v),SE()]
s+=[SE()]
write("stemeq",a+s)
# backspin: deck 1 platter whipped back, then released
b=decks(lib(),x=LOCKED30,y=20)
for i in range(4): b+=[{"action":"wait","seconds":0.05},shot(f"backspin-{i:02d}",1,0.05)]
b+=[{"action":"gesture","event":"JogTouch","deck":1,"on":True}]
for k in range(120): b+=[{"action":"gesture","event":"JogRotated","deck":1,"delta":-120},{"action":"wait","seconds":0.016}]
b+=[{"action":"gesture","event":"JogTouch","deck":1,"on":False}]
for d in (-300,-240,-180,-120,-80,-40,-20): b+=[{"action":"gesture","event":"JogRotated","deck":1,"delta":d},{"action":"wait","seconds":0.03}]  # free-spinning platter after release
for i in range(4,34): b+=[{"action":"wait","seconds":0.05},shot(f"backspin-{i:02d}",1,0.05)]
write("backspin",b)
# tryon: the Layout Wizard wears each of the 11 themes in turn (frame i = THEMES[i])
a=decks(lib(),x=140,y=50)+[{"action":"click","target":"LayoutWizard"},{"action":"key","key":"Home"}]
for i in range(len(THEMES)): a+=[shot(f"tryon-{i:02d}",1),{"action":"key","key":"Right"}]
write("tryon",a)
# themes: both decks playing, each site theme applied, one 2x still each (single stills, so 2x is safe)
a=decks(lib())
for t in SITE_THEMES: a+=apply_theme(t)+[shot("theme-"+t.replace(' ','_'),2)]
write("themes",a)
# magnet: deck 1 = x+y, deck 2 = y; x = whole bars + 40 ms, so the discs sit on the same downbeat
write("magnet",decks(lib(),x=lock_x()+40*(240.0/175.0)+0.04,y=70)+[shot("magnet",3)])
# waveform: 3-BAND at 3x
write("waveform",decks(lib())+[shot("waveform-3band",3)])
# faceplate: the on-screen controller guide
write("faceplate",decks(lib(),x=LOCKED30,y=20)+[{"action":"click","target":"FaceplateButton"},{"action":"wait","seconds":1.0},{"action":"gesture","event":"JogTouch","deck":1,"on":True},{"action":"wait","seconds":1.5},shot("faceplate",2,1.0)])
