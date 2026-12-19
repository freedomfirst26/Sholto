#!/usr/bin/env bash
# Rebuild site/assets/social-preview.jpg, the link-preview card (Open Graph / Twitter, and the
# image to upload as the GitHub repo's social preview) from pictures/sholto-hero.webp.
# 1280x640 JPEG, kept under the site's 120 KB still-image budget. Needs ffmpeg and the Inter font.
# Run from the repo root: bash tools/site/make-social-preview.sh
set -euo pipefail
F=${INTER_DIR:-/usr/share/fonts/opentype/inter}
ffmpeg -y -loglevel error -i pictures/sholto-hero.webp -filter_complex "\
color=c=0x0B0412:s=1280x640[bg];\
[0:v]crop=1440:727:0:125,scale=1280:-1[shot];\
[bg][shot]overlay=0:214[c];\
[c]drawbox=x=0:y=212:w=1280:h=2:color=0x401E5A:t=fill,\
drawtext=fontfile=$F/Inter-ExtraBold.otf:text='SHOLTO':fontcolor=0xFF3D9F:fontsize=30:x=56:y=38,\
drawtext=fontfile=$F/Inter-ExtraBold.otf:text='The Linux DJ app with stems built in':fontcolor=0xF4EBF1:fontsize=58:x=56:y=80,\
drawtext=fontfile=$F/Inter-Medium.otf:text='Free and open source  ·  Pioneer DDJ-FLX4 ready  ·  mouse and keyboard work too':fontcolor=0xB9A9C4:fontsize=26:x=58:y=158" \
  -frames:v 1 -q:v 6 site/assets/social-preview.jpg
ls -l site/assets/social-preview.jpg
