
import zipfile, json, torch, onnx, numpy as np, hashlib
import os
TH = os.path.expanduser('~/.cache/torch/hub/checkpoints/955717e8-8726e21a.th')
st = torch.load(TH, map_location='cpu', weights_only=False)['state']
g = onnx.load('native-stems/ext3/htdemucs_core.onnx', load_external_data=False)
ents = []
for i in g.graph.initializer:
    kv = {e.key: e.value for e in i.external_data}
    t = st[i.name[2:]]
    assert t.is_contiguous(), i.name
    key = t.untyped_storage()._cdata  # not stable; find storage key via zip below
    ents.append({'name': i.name, 'stateKey': i.name[2:], 'shape': list(t.shape), 'numel': t.numel(), 'weightsOffset': int(kv.get('offset', 0)), 'length': int(kv['length'])})
# map storages: torch.serialization records storage keys; reload with a persistent_load hook to capture key/offset per tensor
import pickle
z = zipfile.ZipFile(TH)
class U(pickle.Unpickler):
    def find_class(self, mod, name):
        if mod == 'torch._utils' and name == '_rebuild_tensor_v2':
            return lambda storage, offset, size, stride, *a: ('T', storage, offset, tuple(size), tuple(stride))
        if mod == 'torch' and name.endswith('Storage'): return name
        if mod == 'demucs.htdemucs': return name
        return super().find_class(mod, name)
    def persistent_load(self, pid):
        return ('S', pid[1], pid[2], pid[4])  # dtype, key, numel
obj = U(z.open('archive/data.pkl')).load()
m = {}
for k, v in obj['state'].items():
    _, (_, dtype, skey, snumel), off, size, stride = v
    m[k] = (dtype, skey, off, size, stride, snumel)
for e in ents:
    dtype, skey, off, size, stride, snumel = m[e['stateKey']]
    assert dtype == 'HalfStorage' and list(size) == e['shape']
    e['storage'] = 'archive/data/' + skey; e['storageOffsetElems'] = off
# verify numpy-only rebuild equals the exported weights file
buf = bytearray(max(e['weightsOffset'] + e['length'] for e in ents))
for e in ents:
    raw = np.frombuffer(z.read(e['storage']), dtype='<f2')[e['storageOffsetElems']: e['storageOffsetElems'] + e['numel']]
    b = raw.astype('<f4').tobytes(); assert len(b) == e['length']; buf[e['weightsOffset']: e['weightsOffset'] + e['length']] = b
print('numpy-only rebuild identical:', bytes(buf) == open('native-stems/ext3/htdemucs_core.weights','rb').read())
print('shared storages:', len(ents) - len({e['storage'] for e in ents}))
man = {'source': 'https://dl.fbaipublicfiles.com/demucs/hybrid_transformer/955717e8-8726e21a.th', 'sourceSha256': hashlib.sha256(open(TH,'rb').read()).hexdigest(), 'sourceBytes': 84141911, 'weightsBytes': len(buf), 'weightsSha256': hashlib.sha256(bytes(buf)).hexdigest(), 'graphSha256': hashlib.sha256(open('native-stems/ext3/htdemucs_core.onnx','rb').read()).hexdigest(), 'tensors': ents}
json.dump(man, open('native-stems/ext3/htdemucs_manifest.json', 'w'), indent=1)
print('weightsSha256', man['weightsSha256'], 'graphSha256', man['graphSha256'], 'tensors', len(ents))
