# Themes

![The same two decks in four themes: The Birthday Massacre, Classic, Aphex Twin and Type O Negative](../pictures/themes-montage.webp)

## Picking one

**Settings ▸ Layout Wizard…** opens on a gallery of every theme, each drawn as a
small preview card with its own waveform colours. Pick one and the whole app
changes to it straight away, so you can try them all on. Nothing is kept until you
press **Apply** on the next step; **Cancel** or **Esc** puts back what you had.
Your own themes get their own group under the built-in ones.

![The Layout Wizard's theme step: a four-column gallery of theme cards](../pictures/wizard-theme.webp)

| Key | What it does |
|---|---|
| **← → ↑ ↓** | Move around the gallery (each theme is tried on as you land on it) |
| **Home / End** | First / last theme |
| **Enter** | Next — on to the [waveform style](waveforms.md) |
| **Esc** | Cancel |

**Settings → Theme** is the quick way. Each entry shows its name and four little
colour chips — background, primary, accent and mint — so you can tell them apart at
a glance. Click one and the whole app changes immediately. Your choice is
remembered.

Eleven themes ship with Sholto: Classic, Serato, Front Line Assembly, Silence
Groove, Jeremy Soule, Type O Negative, The Birthday Massacre, Pantera, Dimmu
Borgir, Aphex Twin, and The Prodigy.

## What a theme controls

- The app itself — backgrounds, borders, text, the accent used for the analysed
  tick and the BPM column.
- The key chips — the whole Camelot colour wheel is re-toned from the theme, in
  the library and on the decks.
- The section map — the strip above each waveform: its backdrop, its playhead,
  the dividers, and a colour per section type (intro, build, drop, and so on).
- The waveform — the bass and mid bands, the downbeat lines, the beat ticks, the
  playhead, markers, the gain line, and the loop band.

## What a theme does *not* control

The white core of the waveform's inner band is the one thing a theme can only
change through the optional `"waveform"` keys below; everything else — the stem
colours, status dot, tags, controller picture, vocal lane and the rest — can
come from the theme.

## Writing your own

Themes are small JSON files. Drop yours in:

```
~/.config/sholto/themes/
```

(or `$XDG_CONFIG_HOME/sholto/themes/` if you've set that). Sholto picks up every
`.json` file in there at startup and adds it to the menu alongside the built-in
ones — no rebuild. The quickest start is to copy a bundled theme out of
`src/Sholto.Interface.MainUI/Themes/`, rename it, and change the colours.

Every colour is `#RRGGBB`, or `#AARRGGBB` when it needs transparency.

**The required part** — a name, ten app colours, the fade colour used over the
played half of the waveform, a waveform preset name, and the five numbers that
generate the Camelot key chips:

```json
{
  "name": "My Theme",
  "bgDeep": "#111111",
  "surface": "#1A1A1A",
  "surfaceRaised": "#222222",
  "border": "#333333",
  "primary": "#00FFCC",
  "accent": "#FFC700",
  "accentBg": "#33FFC700",
  "mint": "#FFFFFF",
  "textBright": "#EEEEEE",
  "textMuted": "#888888",
  "playedFadeColor": "#111111",
  "waveformPalette": "Bands",
  "camelotPalette": {
    "hueOffset": 0,
    "saturation": 0.78,
    "majorLightness": 0.55,
    "minorLightness": 0.42,
    "onChipForeground": "#101820"
  }
}
```

What those mean, in plain words:

| Key | What it colours |
|---|---|
| `bgDeep` | The window behind everything |
| `surface`, `surfaceRaised` | The track list, and the bars and menus above it |
| `border` | Hairlines and the rings on the disc |
| `primary` | The main highlight colour |
| `accent`, `accentBg` | The analysed tick, the BPM column, the selected row |
| `mint` | The needle on the disc, and the default playhead |
| `textBright`, `textMuted` | Titles, and everything secondary |
| `playedFadeColor` | The fade over the part of the waveform already played |
| `waveformPalette` | A preset name that seeds the downbeat colour — `"Bands"` is the standard three-band look |
| `camelotPalette` | Rotates and tones the key-chip colour wheel; `keyChipText` (optional, default white `#FFFFFF`) is the text on the key chips. `onChipForeground` is still read (themes set it) but nothing draws with it any more |

**Optional sections.** Leave any of them out entirely, or leave out any single
key inside one, and Sholto works the colour out from your accent, primary and
mint, or falls back to the standard look — so a short theme file is a perfectly
good theme file, and every older theme keeps working unchanged.

`"minimap"` colours the section-map strip: `backdrop`, `playhead`, `label`,
`divider`, and one colour each for `intro`, `buildUp`, `drop`, `breakdown`,
`verse`, `chorus`, `bridge` and `outro`.
The bundled themes carry section colours picked from each band's own palette, so
a drop is always the loudest colour on the strip. A theme of your own that leaves
those keys out gets section colours derived from its accent, primary and mint.

`"waveform"` colours the big waveform: `background`, `low` (the bass band),
`mid` and `high` (the inner band), `rgbLow`, `rgbMid` and `rgbHigh` (the three
colours the RGB style mixes), `threeBandLow`, `threeBandLowMid`, `threeBandMid` and
`threeBandHigh` (the 3-BAND style's blue, brown, amber and white), plus `downbeat`, `beatTick`, `playhead`,
`marker`, `gain` (the fader line), `loop` (the loop band), `vocal` and
`vocalInactive` (the vocal lane, on and muted), `snapGlow` (the beat-snap glow),
`gridEdit` (the tint once a grid has been nudged) and `edge` (the outline).

The rest of the app has its own optional sections: `"stems"` (`drums`, `vocals`,
`instrumental`, and `chipText` — the label colour on a lit stem chip, default black `#000000`; unrelated to `camelotPalette.keyChipText`, which colours the Camelot key chips), `"status"` (`ok`, `warn`, `error`, `attention`), `"tags"`
(`chipBg`, `chipFg`, `indicatorBg`, `indicatorFg`, plus `genreChipBg` and `genreChipFg` for genre chips), `"faceplate"` (`rest`,
`hover`, `selected`, `glow`), `"ring"` (`start`, `mid`, `late`, `end`) and
`"knob"` (`arc` — the glowing ring on the Settings knobs, green by default), plus
the single colours `mute`, `scrim`, `shadow` and `iconPlate`.

One rule worth keeping when you pick band colours: no band may be so dark it
disappears against the background, and neighbouring bands must differ in hue or
brightness. Otherwise the waveform reads as one flat blob and you can't spot the
arrangement.

If a theme file has a mistake in it, Sholto skips that file and prints a line to
the console rather than refusing to start.
