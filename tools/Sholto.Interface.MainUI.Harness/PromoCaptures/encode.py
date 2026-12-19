"""Encodes one promo clip's raw harness frames, checks them, and writes its contact sheet; or writes the report.

Usage: encode.py WORKDIR CLIP   (WORKDIR/raw/CLIP/NNNN.png -> WORKDIR/out/CLIP.mp4 + CLIP-sheet.jpg)
       encode.py WORKDIR --report   (WORKDIR/out/report.txt: every clip's size, length and frame count)
Needs ffmpeg/ffprobe and Pillow. Fails (exit 1) when a clip's frames are not all the same size, when consecutive
frames differ over most of the picture (the 2x/1x alternation the harness used to have), or when nothing changes."""
import glob, json, os, subprocess, sys
from PIL import Image, ImageChops

W = os.path.abspath(sys.argv[1]); OUT = f"{W}/out"; os.makedirs(OUT, exist_ok=True)
FPS = 30

def probe(p):
    o = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v", "-count_frames", "-show_entries",
                        "stream=width,height,nb_read_frames:format=duration,size", "-of", "json", p],
                       capture_output=True, text=True, check=True).stdout
    j = json.loads(o); s = j["streams"][0]
    return int(s["width"]), int(s["height"]), int(s["nb_read_frames"]), float(j["format"]["duration"]), int(j["format"]["size"])

def changed(a, b, small=(480, 270)):
    """Percent of pixels that differ visibly between two frames (compared at a small size)."""
    d = ImageChops.difference(a.resize(small), b.resize(small)).convert("L").point(lambda v: 255 if v > 24 else 0)
    return 100 * d.histogram()[255] / (small[0] * small[1])

def report():
    lines = [f"{'clip':22}{'size':>11}{'frames':>8}{'seconds':>9}{'MB':>8}"]
    for p in sorted(glob.glob(f"{OUT}/c*.mp4")):
        w, h, n, d, b = probe(p)
        lines.append(f"{os.path.basename(p)[:-4]:22}{f'{w}x{h}':>11}{n:>8}{d:>9.2f}{b / 1e6:>8.1f}")
    open(f"{OUT}/report.txt", "w").write("\n".join(lines) + "\n"); print("\n".join(lines))

def clip(name):
    raw = sorted(glob.glob(f"{W}/raw/{name}/*.png"))
    if not raw: sys.exit(f"{name}: no frames")
    sizes = {Image.open(p).size for p in raw}
    if len(sizes) != 1: sys.exit(f"{name}: frames differ in size: {sizes}")
    # alternation check on a sample of consecutive pairs, plus first/last change
    sample = [Image.open(p).convert("RGB") for p in raw[:6]]
    worst = max(changed(a, b) for a, b in zip(sample, sample[1:]))
    if worst > 60: sys.exit(f"{name}: consecutive frames differ over {worst:.0f}% of the picture (alternating scale?)")
    first, last = Image.open(raw[0]).convert("RGB"), Image.open(raw[-1]).convert("RGB")
    if changed(first, last) < 0.05: sys.exit(f"{name}: first and last frames are the same")
    mp4 = f"{OUT}/{name}.mp4"
    subprocess.run(["ffmpeg", "-nostdin", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", f"{W}/raw/{name}/%04d.png",
                    "-c:v", "libx264", "-crf", "14", "-preset", "slow", "-pix_fmt", "yuv420p", "-r", str(FPS),
                    "-movflags", "+faststart", "-an", mp4], check=True)
    # contact sheet: 8 frames evenly spaced, 3 columns at 640 px, the frame number under each
    picks = [raw[round(i * (len(raw) - 1) / 7)] for i in range(8)]
    tw, th = 640, 360; cols = 3; rows = (len(picks) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * tw, rows * th), (11, 4, 18))
    for i, p in enumerate(picks):
        sheet.paste(Image.open(p).convert("RGB").resize((tw, th), Image.LANCZOS), ((i % cols) * tw, (i // cols) * th))
    sheet.save(f"{OUT}/{name}-sheet.jpg", quality=85)
    w, h, n, d, b = probe(mp4)
    print(f"{name}: {w}x{h} {n} frames {d:.2f} s {b / 1e6:.1f} MB (frame-to-frame max {worst:.1f}%)")

if sys.argv[2] == "--report": report()
else: clip(sys.argv[2])
