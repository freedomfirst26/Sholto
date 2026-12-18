"""Dev-only: builds tools/beat-model/beat-this-final0.onnx, the ONNX graph the GPU beat path runs.

Needs: torch, beat_this 1.1.0, rotary-embedding-torch, onnx, onnxscript, numpy.
Usage: python export_onnx.py <beat-this-final0.sbm> <out beat-this-final0.onnx>

Reads the .sbm weights, exports the network with dynamo=True, optimize=False (so the initialisers keep the .sbm tensor
names, "m." + name) and dynamic batch and frame axes, then relinks the 124 large initialisers to external data at their
byte offsets inside the .sbm (so the weights are not shipped twice), embeds the one extra buffer (rotary cached_freqs) and
writes the metadata sholto.weights_sha256 that the app checks against BeatTrackerOptions.ModelSha256.
The graph's two outputs, beat and downbeat, are the final logits (sum head included).
"""
import hashlib, inspect, json, os, struct, sys, tempfile

import numpy as np
import onnx
import torch
from beat_this.model.beat_tracker import BeatThis

sbm_path, out_path = sys.argv[1], sys.argv[2]
raw = open(sbm_path, 'rb').read()
sha256 = hashlib.sha256(raw).hexdigest()
version, n = struct.unpack('<II', raw[4:12])
header = json.loads(raw[12:12 + n])
start = (12 + n + 63) // 64 * 64
data = np.frombuffer(raw, dtype='<f4', offset=start)

hp = {k: v for k, v in header['hparams'].items() if k in set(inspect.signature(BeatThis).parameters)}
model = BeatThis(**hp).eval()
state = {t['name']: torch.from_numpy(data[t['offset']:t['offset'] + int(np.prod(t['shape']))].reshape(t['shape']).copy())
         for t in header['tensors']}
print('load', model.load_state_dict(state, strict=False))


class Logits(torch.nn.Module):
    def __init__(self, m):
        super().__init__()
        self.m = m

    def forward(self, x):
        o = self.m(x)
        return o['beat'], o['downbeat']


work = tempfile.mkdtemp()
raw_graph = os.path.join(work, 'bt_dyn.onnx')
torch.onnx.export(
    Logits(model).eval(), (torch.randn(2, 1500, 128),), raw_graph,
    input_names=['spect'], output_names=['beat', 'downbeat'], opset_version=18, dynamo=True, external_data=True, optimize=False,
    dynamic_shapes={'x': {0: torch.export.Dim('batch', min=1, max=64), 1: torch.export.Dim('frames', min=16, max=1500)}})

tensors = {t['name']: t for t in header['tensors']}
graph = onnx.load(raw_graph, load_external_data=False)
exported = np.fromfile(raw_graph + '.data', dtype=np.uint8)
relinked = embedded = 0
for init in graph.graph.initializer:
    if init.data_location != 1:  # not external: small, stays inline
        continue
    ext = {e.key: e.value for e in init.external_data}
    name = init.name[2:]  # strip "m."
    if name in tensors and list(tensors[name]['shape']) == list(init.dims):
        count = int(np.prod(init.dims))
        offset = start + tensors[name]['offset'] * 4
        del init.external_data[:]
        for k, v in (('location', os.path.basename(sbm_path)), ('offset', str(offset)), ('length', str(count * 4))):
            e = init.external_data.add()
            e.key, e.value = k, v
        relinked += 1
    else:  # the rotary cached_freqs buffer: not in the .sbm, embedded in the graph
        o, length = int(ext.get('offset', 0)), int(ext['length'])
        init.raw_data = exported[o:o + length].tobytes()
        del init.external_data[:]
        init.data_location = 0
        embedded += 1

for k, v in (('sholto.weights', os.path.basename(sbm_path)), ('sholto.weights_sha256', sha256),
             ('source', 'Beat This! final0 (c) 2024 Institute of Computational Perception, JKU Linz, MIT')):
    e = graph.metadata_props.add()
    e.key, e.value = k, v
onnx.save(graph, out_path)
print('relinked', relinked, 'embedded', embedded, 'size', os.path.getsize(out_path), 'sha256', sha256)
