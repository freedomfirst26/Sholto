# BLOCKED: promo captures (branch claude/sholto-promo-captures-wxes37)

## 1. The clips are not in git and not in a release

The twelve clips total about 102 MB (largest 25.6 MB), over the ~20 MB limit for git. Creating a GitHub release to
hold them was refused for this cloud session (`gh api repos/freedomfirst26/sholto/releases -X POST` ->
HTTP 403 "Creating, editing, or deleting releases is not permitted for this session type"). The clips were made and
checked in the cloud session's scratch folder, which is not kept.

They are deterministic, so re-make them anywhere with the .NET 10 SDK, ffmpeg and python3-pil (no GPU, no X server,
~35 minutes on 4 cores):

```bash
bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh /tmp/promo
# then copy /tmp/promo/out/c*.mp4 to sholto-promo assets/capture/ (branch edit/v2), or attach them to a draft release
```

What the cloud run produced (all H.264 CRF 14, yuv420p, 30 fps, +faststart, silent):

| clip | size | frames | seconds | MB |
|---|---|---|---|---|
| c01-hook | 3840x2160 | 247 | 8.23 | 8.9 |
| c02-stems | 3840x2160 | 247 | 8.23 | 8.9 |
| c03-magnalock | 3840x2160 | 247 | 8.23 | 8.8 |
| c04-search | 3840x2160 | 206 | 6.87 | 3.7 |
| c05-faceplate | 3840x2160 | 206 | 6.87 | 2.2 |
| c06-sections | 3840x2160 | 206 | 6.87 | 7.0 |
| c07-vocal-clash | 3840x2160 | 247 | 8.23 | 25.6 |
| c08-pad-fx | 3840x2160 | 206 | 6.87 | 7.6 |
| c09-backspin | 3840x2160 | 206 | 6.87 | 8.5 |
| c10-themes | 1920x1080 | 247 | 8.23 | 4.5 |
| c11-track-list | 3840x2160 | 206 | 6.87 | 1.8 |
| c12-record | 3840x2160 | 206 | 6.87 | 7.5 |

## 2. C12 shows no hot cues and no loop

In the harness, HOT CUE pad presses (FLX4 notes, channel 8) reach the App as `HotCuePad` but set no cue: the deck's
hot-cue store is never ready for a harness-loaded track (`DeckHotCues.Press` returns early; attaching the demo
database before the load did not change it; not investigated further). A loop is refused with
"loop: stems not loaded — ignored" because the harness's stems are a placeholder. C12 is therefore the record dot and
its time over both decks playing. Shot 13's cue/loop chips need a desktop capture or a harness fix.

## 3. Not merged into develop

The task text asked both to merge the branch into develop myself and (in its unattended-run rules, and CLAUDE.md
"Where work runs") never to open or merge PRs from a cloud session. I followed the second: the branch is pushed, with
origin/develop merged in and the full suite green (3389 passed, 0 failed, 11 skipped). The desktop agent opens and
merges the PR into develop.

## Not done here (out of this repo)

Plan steps 0 and B (the sholto-promo remote, tools/build.mjs rewrite and the v2 render) belong to the sholto-promo
repo, which this session cannot reach.
