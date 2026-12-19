# Third-party notices

Sholto itself is licensed under the [GNU GPL, version 3 or later](LICENSE) from v1.4.0 (v1.1.0 to v1.3.0 are under the PolyForm Shield License 1.0.0; v0.1.0 and v0.2.0 are under PolyForm Noncommercial 1.0.0 with a free grant for individuals; v0.3.0 and v1.0.0 are under the Business Source License 1.1).
It depends on the software below, each under its own license. Nothing here is
redistributed by Sholto unless the "Shipped" column says so — the external
tools, and the optional NVIDIA GPU pack, are fetched and installed separately by
the installer, `sholto-setup`, on Linux and Windows, and invoked as processes.

## Beat detection: Beat This! (built in)

Sholto finds beats and downbeats with the **Beat This!** network (CPJKU, Johannes Kepler University Linz):
Francesco Foscarin, Jan Schlueter and Gerhard Widmer, "Beat This! Accurate beat tracking without DBN
postprocessing", Proceedings of the 25th International Society for Music Information Retrieval Conference
(ISMIR), 2024. Upstream: <https://github.com/CPJKU/beat_this>.

- **What Sholto ships.** The Beat This! "final0" model weights, converted unchanged (float32) to Sholto's own
  file format by `tools/beat-model/convert.py` and distributed as `beat-this-final0.sbm` (bundled in the release
  archives, and offered as the `models-v1` release asset). The upstream source of the weights is
  <https://cloud.cp.jku.at/public.php/dav/files/7ik4RrBKTS273gp/final0.ckpt>.
- **What Sholto wrote.** `src/Sholto.App.BeatTracking` is an independent C# implementation of the published
  architecture. No Beat This! source code is copied. It reproduces Beat This!'s results on our test tracks
  (beat F-measure 0.9999, identical tempo and bar phase on 17 of 17 tracks) and needs no Python or PyTorch.
- **Licence.** Beat This!'s README states: "The code and the published model weights are released under the
  MIT license. Note that some of the training files are fully copyrighted or under limited Creative Commons
  licenses, and it is up to the user to assess whether this may impact their use case." The training files are
  not used or shipped by Sholto. The MIT notice that applies to the weights, reproduced as required:

```
MIT License

Copyright (c) 2024 Institute of Computational Perception, JKU Linz, Austria

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

The same notice ships beside the weights as `LICENSE-beat-this.txt` and inside the `.sbm` header.

## Stem separation: Demucs (htdemucs), built in

Sholto splits a track into drums, bass, vocals and other with the **htdemucs** network from **Demucs** (Meta Platforms, Inc. and
affiliates), run through ONNX Runtime by Sholto's own worker, `sholto-stems`, and the beat tracker in Sholto. Upstream: <https://github.com/adefossez/demucs>.
Papers: Simon Rouard, Francisco Massa and Alexandre Défossez, "Hybrid Transformers for Music Source Separation", ICASSP 2023;
Alexandre Défossez, "Hybrid Spectrogram and Waveform Source Separation", Proceedings of the ISMIR 2021 Workshop on
Music Source Separation (the MDX workshop).

- **What Sholto ships.** The htdemucs *graph* (`tools/stem-model/htdemucs_core.onnx`, 888 KB), exported with `tools/stem-model/export.py` from
  the MIT-licensed Demucs code, with its spectrogram transform moved out of the graph. It contains no weight data: all 533 weight tensors are
  external. Beside it, `htdemucs_manifest.json` lists their names, shapes and offsets and the checksums of the files involved.
- **What Sholto does NOT ship: the weights.** The htdemucs weights are not covered by Demucs's MIT licence, and Sholto does not host, bundle or
  redistribute them. On the first stem separation, `sholto-stems` downloads Meta's original checkpoint (84 MB) from Meta's own server
  (`https://dl.fbaipublicfiles.com/demucs/hybrid_transformer/955717e8-8726e21a.th`) onto the user's machine, checks its SHA-256, converts it
  there to a float32 weights file (`<user data>/models/htdemucs/htdemucs_core.weights`) and deletes the download. This is what Demucs itself does
  on first use. The weights' licence, in the authors' words: the Demucs README ("License") says "Demucs code is released under the MIT license ...
  The license of the weights is not clear: MusDB contains some data that were only usable for research purpose. I sadly cannot help granting a
  license ... Do not write me to ask about it." and the maintainer wrote in facebookresearch/demucs issue #327 (2022-05-23): "The model weights are
  not covered by the MIT license, and are provided only for scientific purposes." Whether the weights may be used in a commercial product is
  therefore an open question that this design neither resolves nor worsens: it is the position of every Demucs user today.
- **What Sholto wrote.** `src/Sholto.StemWorker` is an independent C# implementation of Demucs 4.1.0's inference around that graph: the
  spectrogram transform and its inverse, the segmenting (one shift, split, overlap 0.25), the weighted overlap-add and the 16-bit output. No Demucs
  source code is copied into the worker. On three library tracks its stems match Demucs's, run with the same shift, at 47 to 63 dB SDR. The idea of
  keeping the transform outside the graph is shared with sevagh/demucs.onnx (MIT, Copyright (c) 2023 Sevag H), which solved the same problem in
  C++; nothing was copied from it.
- **Licence of the code.** The Demucs code is MIT, reproduced here as required (also in `tools/stem-model/LICENSE-demucs.txt`):

```
MIT License

Copyright (c) Meta Platforms, Inc. and affiliates.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## External tools (installed separately, invoked as processes)

| Tool | Role | Required? | License |
|---|---|---|---|
| ffmpeg | audio decoding (`FfmpegDecodeStrategy`): the only M4A/AAC decoder and the first choice for MP3 (NLayer is the MP3 backup if ffmpeg is missing or fails) | yes, for M4A/AAC; recommended for MP3 | LGPL-2.1+, or GPL-2.0+ for `--enable-gpl` builds (most distro builds). Invoked as a separate process; not linked, not shipped. |

## Bundled libraries (NuGet, redistributed with Sholto)

| Package | Role | License |
|---|---|---|
| Avalonia (+ Desktop, Skia, Themes.Fluent, Fonts.Inter) | UI toolkit | MIT |
| SoundFlow | audio engine (miniaudio) | MIT |
| NAudio | WAV / MP3 decoding | MIT |
| NAudio.Midi | DDJ-FLX4 MIDI on Windows (WinMM) | MIT |
| NLayer.NAudioSupport | MP3 decoding | MIT |
| z440.atl.core | audio tag reading | MIT |
| Microsoft.Extensions.Options | configuration | MIT |
| Microsoft.Data.Sqlite | storage | MIT |
| Microsoft.EntityFrameworkCore.Sqlite | storage | MIT |
| Microsoft.ML.OnnxRuntime (+ the GPU build) | runs the htdemucs graph in `sholto-stems` | MIT |

All of the above are MIT and are compatible with GPL-3.0-or-later and with Sholto's commercial licence. The optional GPU pack's NVIDIA CUDA and cuDNN libraries are
under NVIDIA's own licences; Sholto never ships them, the installer fetches them from NVIDIA's feed onto the user's machine.

Debug builds from source also reference AvaloniaUI.DiagnosticsSupport (AvaloniaUI OÜ; no licence stated in the package). It is not part of release builds or the release archives.

## Keeping this file honest

Any PR that adds a dependency must add it here with its license — see
[CONTRIBUTING.md](https://github.com/freedomfirst26/sholto/blob/main/CONTRIBUTING.md).
