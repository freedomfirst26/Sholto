# Waveform styles

Each deck's waveform can be drawn two ways. Both show the same track, the same
beatgrid, loops, markers and vocal lane; only the drawing of the music changes.

![A real track drawn in 3-BAND: blue kicks with hard fronts, amber mids, white highs](../pictures/waveform-3band.webp)

| Style | What you see |
|---|---|
| **RGB** (coming later; greyed out for now) | The Rekordbox look: a fine silhouette of stripes, 150 a second. Every kick is a sharp red triangle with a vertical front exactly where the hit lands, so you can line the beat grid up by eye. Each stripe is coloured by the mix of bass (red), mids (green) and highs (blue) at that instant. |
| **3-BAND** (the default, the only one you can pick for now) | The Rekordbox 3Band look, 150 slices a second: bass in blue, mids in amber, where they overlap in brown, and highs in white on top. Every kick is a blue triangle with a vertical front exactly where the hit lands, so you can line the beat grid up by eye. The deck draws one slice per screen pixel, as Rekordbox does, so the edges stay hard. |

In both, height is loudness, so a quiet intro reads short and the drop reads tall.
The colours come from your theme: 3-BAND uses Rekordbox's colours (blue, amber, white) whatever the theme, and RGB is red, green and blue
unless a theme overrides them (see [themes.md](themes.md)). Tracks analysed by an earlier version get their fine waveform filled in the first time you load them; their beats are kept.

## Choosing one

**Settings ▸ Layout Wizard…**, then **Next** to the waveform step.

![The Layout Wizard's waveform step, with RGB and 3-BAND previews side by side](../pictures/wizard-waveform.webp)

Both previews play the same demo track in the theme you picked, so you can compare
them directly. Picking a card changes both decks straight away.

| Key | What it does |
|---|---|
| **← / →** or **1 / 2** | Pick RGB or 3-BAND |
| **Enter** | Apply — keeps the theme and the waveform style |
| **Backspace** | Back to the theme step |
| **Esc** | Cancel — puts back the theme and style you had |

Sholto remembers your choice.
