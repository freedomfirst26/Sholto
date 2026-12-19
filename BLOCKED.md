# BLOCKED / notes — claude/magnalock-to-magneticlock-edrrii

- **`git grep -i magnalock` returns exactly one line, by design:** `CHANGELOG.md` `## Unreleased`
  carries the line the task asked for verbatim, "Magnalock is now called MagneticLock." That line
  necessarily contains the old name, so the two requirements conflict. I kept the requested line
  (it is a rename notice, the only place the old name is still useful to a DJ). If zero hits is
  the harder requirement, reword it to e.g. "The beat-snap lock is now called MagneticLock."
- **No code identifiers or file names contained "Magnalock".** The code calls the feature
  `MagnetSnap` / `MagnetLink` / `MagnetismOptions` ("magnet" is not the trademark), so those
  were left as they are; only the user-visible tooltips in `MainWindow.axaml` and a doc comment
  in `DeckTempoControl.cs` changed. No picture file or alt text contained the name
  (`pictures/magnet-snap.webp` is unchanged; the tooltip text is not visible in any screenshot).
- Network: the build tried `av-build-tel-api-v1.avaloniaui.net` (Avalonia build telemetry);
  the allowlist refused it (403). Harmless, the build succeeded.
