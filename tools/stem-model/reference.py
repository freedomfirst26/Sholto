#!/usr/bin/env python3
"""Dev-only: separate one track with demucs 4.1.0's htdemucs exactly as the demucs CLI does (shifts=1, split, overlap 0.25,
rescale clipping, 16-bit WAV), but with the random shift fixed, so the result is reproducible and comparable with
sholto-stems --shift-offset N. Writes <out>/htdemucs/{drums,bass,other,vocals}.wav.

Needs demucs and torch (the very dependency sholto-stems replaces); run it with demucs's own interpreter:
  python reference.py TRACK OUT_DIR [--shift-offset 11025] [--device cuda|cpu]
"""
import argparse
import types
from pathlib import Path

import demucs.apply as apply
from demucs.api import Separator
from demucs.audio import save_audio

parser = argparse.ArgumentParser()
parser.add_argument("track")
parser.add_argument("out")
parser.add_argument("--shift-offset", type=int, default=11025)
parser.add_argument("--device", default="cuda")
args = parser.parse_args()

# demucs draws the shift with random.randint(0, max_shift) in apply_model; pin it.
apply.random = types.SimpleNamespace(randint=lambda low, high: args.shift_offset)

separator = Separator(model="htdemucs", device=args.device, shifts=1, overlap=0.25, split=True, progress=False)
_, stems = separator.separate_audio_file(Path(args.track))
folder = Path(args.out) / "htdemucs"
folder.mkdir(parents=True, exist_ok=True)
for name, wav in stems.items():
    save_audio(wav, folder / f"{name}.wav", samplerate=separator.samplerate, clip="rescale", bits_per_sample=16, as_float=False)
