
import sys, time, torch, math
from demucs.pretrained import get_model
out = sys.argv[1]
bag = get_model('htdemucs')
m = bag.models[0].eval()
print('type', type(m).__name__, 'segment', m.segment, 'sr', m.samplerate, 'sources', m.sources, 'nfft', m.nfft, 'hop', m.hop_length, 'cac', m.cac, 'depth', m.depth)
print('params', sum(p.numel() for p in m.parameters()))
print('bag weights', bag.weights, 'bag segment', getattr(bag,'segment',None))
L = int(m.segment * m.samplerate)
print('training_length', L)

class Core(torch.nn.Module):
    def __init__(s, m):
        super().__init__(); s.m = m
    def forward(s, mag, mix):
        self = s.m
        x = mag
        B, C, Fq, T = x.shape
        mean = x.mean(dim=(1, 2, 3), keepdim=True)
        std = x.std(dim=(1, 2, 3), keepdim=True)
        x = (x - mean) / (1e-5 + std)
        xt = mix
        meant = xt.mean(dim=(1, 2), keepdim=True)
        stdt = xt.std(dim=(1, 2), keepdim=True)
        xt = (xt - meant) / (1e-5 + stdt)
        saved = []; saved_t = []; lengths = []; lengths_t = []
        for idx, encode in enumerate(self.encoder):
            lengths.append(x.shape[-1])
            inject = None
            if idx < len(self.tencoder):
                lengths_t.append(xt.shape[-1])
                tenc = self.tencoder[idx]
                xt = tenc(xt)
                if not tenc.empty: saved_t.append(xt)
                else: inject = xt
            x = encode(x, inject)
            if idx == 0 and self.freq_emb is not None:
                frs = torch.arange(x.shape[-2], device=x.device)
                emb = self.freq_emb(frs).t()[None, :, :, None].expand_as(x)
                x = x + self.freq_emb_scale * emb
            saved.append(x)
        if self.crosstransformer:
            if self.bottom_channels:
                b, c, f, t = x.shape
                x = x.reshape(b, c, f * t)
                x = self.channel_upsampler(x)
                x = x.reshape(b, -1, f, t)
                xt = self.channel_upsampler_t(xt)
            x, xt = self.crosstransformer(x, xt)
            if self.bottom_channels:
                x = x.reshape(b, -1, f * t)
                x = self.channel_downsampler(x)
                x = x.reshape(b, -1, f, t)
                xt = self.channel_downsampler_t(xt)
        for idx, decode in enumerate(self.decoder):
            skip = saved.pop(-1)
            x, pre = decode(x, skip, lengths.pop(-1))
            offset = self.depth - len(self.tdecoder)
            if idx >= offset:
                tdec = self.tdecoder[idx - offset]
                length_t = lengths_t.pop(-1)
                if tdec.empty:
                    pre = pre[:, :, 0]
                    xt, _ = tdec(pre, None, length_t)
                else:
                    skip = saved_t.pop(-1)
                    xt, _ = tdec(xt, skip, length_t)
        S = len(self.sources)
        x = x.view(B, S, -1, Fq, T)
        x = x * std[:, None] + mean[:, None]
        xt = xt.view(B, S, -1, mix.shape[-1])
        xt = xt * stdt[:, None] + meant[:, None]
        return x, xt

core = Core(m).eval()
mix = torch.randn(1, 2, L) * 0.1
z = m._spec(mix); mag = m._magnitude(z)
print('mag shape', tuple(mag.shape))
with torch.no_grad():
    ref = m(mix)
    x, xt = core(mag, mix)
    zout = m._mask(z, x); y = m._ispec(zout, L) + xt
    print('core reproduces forward, max abs diff', (y - ref).abs().max().item())
    from torch.utils.flop_counter import FlopCounterMode
    fc = FlopCounterMode(display=False)
    with fc: core(mag, mix)
    print('GFLOP per segment (core)', fc.get_total_flops() / 1e9)
torch.save({'mix': mix, 'mag': mag, 'x': x, 'xt': xt}, out + '.io.pt')
t0 = time.time()
torch.onnx.export(core, (mag, mix), out, input_names=['mag', 'mix'], output_names=['spec_out', 'wave_out'],
                  opset_version=17, dynamo=False, dynamic_axes={'mag': {0: 'b'}, 'mix': {0: 'b'}, 'spec_out': {0: 'b'}, 'wave_out': {0: 'b'}})
print('exported in', time.time() - t0)
