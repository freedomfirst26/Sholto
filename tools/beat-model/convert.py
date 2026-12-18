#!/usr/bin/env python3
"""Converts the Beat This! "final0" checkpoint into Sholto's .sbm weight file.

Developer-only: needs Beat This!'s Python environment (torch, beat_this), e.g.
    ~/.local/share/uv/tools/beat-this/bin/python tools/beat-model/convert.py final0.ckpt beat-this-final0.sbm

The weights are Beat This! (c) 2024 Institute of Computational Perception, JKU Linz, MIT licence
(https://github.com/CPJKU/beat_this). The licence travels inside the file header.

Format (all little-endian):
  4 bytes   ASCII "SHBM"
  uint32    version = 1
  uint32    header length N
  N bytes   UTF-8 JSON: {source, sourceSha256, license, hparams, tensors:[{name, shape, dtype:"f32", offset}]}
  padding   zeros up to the next 64-byte boundary
  data      raw float32 tensors; "offset" counts floats from the start of the data
"""
import hashlib
import json
import struct
import sys

import torch
from beat_this.inference import load_model

LICENSE = "MIT, (c) 2024 Institute of Computational Perception, JKU Linz"


def main(checkpoint, out_path):
    sha = hashlib.sha256(open(checkpoint, "rb").read()).hexdigest()
    ckpt = torch.load(checkpoint, map_location="cpu", weights_only=False)
    model = load_model(checkpoint, "cpu")
    state = model.state_dict()
    tensors, chunks, offset = [], [], 0
    for name, value in state.items():
        if name.endswith("num_batches_tracked"):
            continue
        if name.startswith("model."):
            name = name[len("model."):]
        data = value.detach().float().numpy().astype("<f4").ravel()
        tensors.append({"name": name, "shape": list(value.shape), "dtype": "f32", "offset": offset})
        chunks.append(data.tobytes())
        offset += data.size
    header = json.dumps({
        "source": "beat_this final0",
        "sourceSha256": sha,
        "license": LICENSE,
        "hparams": {k: v for k, v in dict(ckpt.get("hyper_parameters", {})).items() if isinstance(v, (int, float, str, bool))},
        "tensors": tensors,
    }).encode("utf-8")
    with open(out_path, "wb") as f:
        f.write(b"SHBM" + struct.pack("<II", 1, len(header)) + header)
        f.write(b"\0" * ((-f.tell()) % 64))
        for chunk in chunks:
            f.write(chunk)
    print(f"{out_path}: {len(tensors)} tensors, {offset} floats")
    print("sha256", hashlib.sha256(open(out_path, "rb").read()).hexdigest())


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit("usage: convert.py <final0.ckpt> <out.sbm>")
    main(sys.argv[1], sys.argv[2])
