"""Encodes one promo clip's raw harness frames into cNN-name.mp4 and a contact sheet.

Usage: encode.py RAW_DIR OUT_DIR. RAW_DIR holds NNNN.png frames (from scenarios.py); writes OUT_DIR/<name>.mp4
(H.264 CRF 14, yuv420p, 30 fps, +faststart, no audio: the harness plays none) and OUT_DIR/<name>-sheet.jpg
(12 frames, evenly spaced), and prints one line: name, size, frames, seconds, and any frames it replaced.

Guards, each fails the run (exit 1):
- 2x alternation: a frame drawn at 1x inside a 2x canvas is soft. Each frame's fine detail (its difference from a
  half-size round trip) is compared with the clip's median; a frame under half the median is replaced by the frame
  before it, and more than 5 % replaced fails.
- No motion: the first and last frames must differ, or the clip shows nothing happening.
Needs ffmpeg and python3 with Pillow."""
import os, statistics, subprocess, sys
from PIL import Image, ImageChops, ImageStat

RAW = os.path.abspath(sys.argv[1]); OUT = os.path.abspath(sys.argv[2]); NAME = os.path.basename(RAW)
FPS = 30
frames = sorted(f for f in os.listdir(RAW) if f.endswith(".png"))
if not frames: sys.exit(f"{NAME}: no frames in {RAW}")

def detail(path):
    im = Image.open(path).convert("L")
    w, h = im.size
    # A strip across the library list (static text): sharp at 2x, soft when drawn at 1x and stretched.
    band = im.crop((0, h // 20, w, h // 3))
    rt = band.resize((band.width // 2, band.height // 2), Image.BILINEAR).resize(band.size, Image.BILINEAR)
    return ImageStat.Stat(ImageChops.difference(band, rt)).mean[0]

scores = [detail(f"{RAW}/{f}") for f in frames]
med = statistics.median(scores)
soft = [i for i, s in enumerate(scores) if s < 0.5 * med]
for i in soft:
    src = next((j for j in range(i - 1, -1, -1) if j not in soft), None)
    if src is None: src = next(j for j in range(i + 1, len(frames)) if j not in soft)
    Image.open(f"{RAW}/{frames[src]}").save(f"{RAW}/{frames[i]}")
failed = []
if len(soft) > 0.05 * len(frames): failed.append(f"{len(soft)} of {len(frames)} frames soft (2x alternation)")

first = Image.open(f"{RAW}/{frames[0]}").convert("L"); last = Image.open(f"{RAW}/{frames[-1]}").convert("L")
moved = ImageChops.difference(first, last).point(lambda v: 255 if v > 24 else 0).histogram()[255] / (first.width * first.height)
if moved < 0.0005: failed.append(f"first and last frames are the same ({100 * moved:.3f} % differ)")

os.makedirs(OUT, exist_ok=True)
mp4 = f"{OUT}/{NAME}.mp4"
subprocess.run(["ffmpeg", "-nostdin", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", f"{RAW}/%04d.png",
                "-c:v", "libx264", "-preset", "slow", "-crf", "14", "-pix_fmt", "yuv420p", "-r", str(FPS),
                "-movflags", "+faststart", "-an", mp4], check=True)

# Contact sheet: 12 frames in a 4x3 grid, 480 px wide each.
pick = [round(k * (len(frames) - 1) / 11) for k in range(12)]
thumbs = [Image.open(f"{RAW}/{frames[i]}").convert("RGB") for i in pick]
tw = 480; th = round(tw * thumbs[0].height / thumbs[0].width)
sheet = Image.new("RGB", (4 * tw, 3 * th))
for k, t in enumerate(thumbs): sheet.paste(t.resize((tw, th), Image.LANCZOS), ((k % 4) * tw, (k // 4) * th))
sheet.save(f"{OUT}/{NAME}-sheet.jpg", quality=85)

w, h = first.size
print(f"{NAME}\t{w}x{h}\t{len(frames)} frames\t{len(frames) / FPS:.2f} s\t{os.path.getsize(mp4) / 1e6:.1f} MB"
      f"\treplaced {len(soft)}\tmotion {100 * moved:.2f} %")
if failed:
    print(f"{NAME} FAILED: " + "; ".join(failed)); sys.exit(1)
