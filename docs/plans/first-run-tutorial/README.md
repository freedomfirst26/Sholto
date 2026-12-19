# First-run tutorial: what to show, what the UI can show, and the amber pointer

Branch `feat/first-run-tutorial`. Planning only: nothing under `src/` or `tests/` changes on this branch.
The implementation plan is [plan.md](plan.md).

Read for this: TODO.md › Parked › "First-run tutorial"; `docs/README.md`, `features.md`, `deck.md`, `library.md`,
`search.md`; the MainUI, Faceplate, Keyboard, App lifecycle and Harness code. Nothing was built or run. A claim
marked "by reading" has not been checked by running it.

---

## 1. What a new DJ should see

### Principles

1. **Point at the real thing.** Every step lights the real control on the real screen with an amber ring and an
   amber pointer. There are no screenshots inside the tour.
2. **Try it, then read on.** Where a move is safe (open search, load a song, drop a marker, open the tuner,
   press a controller button) the step waits for the DJ to do it and moves on by itself.
3. **Short by default.** The first-run tour plays the essential chapters only, about 5 minutes. The rest is
   one menu away.
4. **Never trap anyone.** Every step has Skip. Esc or × pauses the tour where it is; F1 brings it back.
5. **The controller is taught by the Faceplate.** The controller chapter opens the controller guide at full
   size and asks for real presses; the guide's own amber does the pointing.

### Chapters

| # | Chapter | Essential | Steps | Try-it moves |
|---|---|---|---|---|
| 1 | The screen | yes | 4 | none |
| 2 | Your library | yes | 5 | none |
| 3 | Search | yes | 7 | Space, type, Esc |
| 4 | Crates and tags | no | 4 | none |
| 5 | Load and play | yes | 6 | 1, P |
| 6 | Waveform and section map | yes | 5 | M |
| 7 | Beatgrid and BPM tuner | no | 5 | click BPM or G, Esc |
| 8 | Stems and effects | no | 4 | none |
| 9 | Mixing two decks | no | 3 | none |
| 10 | Settings and help | no | 6 | none |
| 11 | Your controller | yes | 10 | open guide, 8 presses, Esc |

59 steps; the essential path is 37 of them (chapters 1, 2, 3, 5, 6, 11).

### Steps

Each line: step id · target (`GuideTarget.Id`, deck) · advance · what the card says (the gist, not final copy).
"centred" means no target: a centred card with no ring. Deck numbers are 0 (Deck 1) and 1 (Deck 2), as
`DeviceLayout.Deck` and `Origin.Deck` use them.

**1. The screen** (`screen`)
- `screen.library` · `library.list` · next · Your music, one row per song. The list keeps what you load into it.
- `screen.deck1` · `deck`, 0 · next · Deck 1: section map on top, disc and BPM on the left, waveform across.
- `screen.deck2` · `deck`, 1 · next · Deck 2, the same, below.
- `screen.sync` · `sync.strip` · next · Between the decks: are they in time?

**2. Your library** (`library`)
- `library.headers` · `library.headers` · next · Click a heading to sort, again to flip. The choice is kept.
- `library.analysed` · `library.col.analysed` · next · Tick = analysed; spinner = working; ! = failed.
- `library.key` · `library.col.key` · next · The key as a Camelot code; neighbours mix in harmony.
- `library.rating` · `library.col.rating` · next · Click a star, or Alt+0…5 on the highlighted song.
- `library.reanalyse` · `library.list` · next · Double-click a song to analyse it again. Delete takes it out of the list.

**3. Search** (`search`)
- `search.open` · centred · searchOpened · Press Space to search.
- `search.type` · `search.query` · searchTyped · Type a few letters, or initials: bsn finds Born Slippy.
- `search.filters` · `search.query` · next · Add bpm:128, key:8a or #vocal to narrow it.
- `search.fit` · `search.results` · next · Ranked by fit with the other deck: green fits, amber is usable, grey clashes.
- `search.slots` · `search.slots` · next · Where a load goes. Enter loads the lit deck; ← → switch; Shift+1 / Shift+2.
- `search.rail` · `search.rail` · next · Track List, crates, tags, genres: click one to narrow search to it.
- `search.close` · centred · searchClosed · Esc closes search.

**4. Crates and tags** (`organise`, optional)
- `organise.actions` · `library.list` · next · Enter on a song opens its actions: crate (C), tag (T), rate (R).
- `organise.tags` · `library.col.tags` · next · The tag mark counts a song's tags; click it to edit them.
- `organise.new` · centred · next · In search, Ctrl+N makes a crate and Ctrl+T a tag from what you typed.
- `organise.save` · `library.saveAsCrate` · next · Save as crate keeps today's Track List as a crate.

**5. Load and play** (`load`)
- `load.pick` · `library.list` · deckLoaded 0 · Highlight a song and press 1 for Deck 1 (2 for Deck 2).
- `load.title` · `deck.title`, 0 · next · What's loaded, and its key.
- `load.disc` · `deck.disc`, 0 · next · The platter turns once a bar; the ring is the time left, red in the last 45 s.
- `load.bpm` · `deck.bpm`, 0 · next · The tempo. Move the tempo fader and the original and the range pop out.
- `load.undo` · `deck`, 0 · next · Wrong song? Ctrl+Z within 10 s puts the last one back.
- `load.play` · `deck`, 0 · deckPlaying 0 · Press P to play Deck 1 (Shift+P for Deck 2), or PLAY on the controller.

**6. Waveform and section map** (`waveform`, needs Deck 1 loaded)
- `waveform.view` · `deck.waveform`, 0 · next · The song scrolls past the playhead. Tall is loud; bass, mids, highs have colours.
- `waveform.grid` · `deck.waveform`, 0 · next · Full-height lines start bars, ticks are beats, green bars are vocals.
- `waveform.sections` · `deck.minimap`, 0 · next · The whole song: INTRO, BUILD, DROP… sized in bars, with phrase lines.
- `waveform.marker` · `deck.waveform`, 0 · markerAdded 0 · Press M to drop a marker where Deck 1 is playing.
- `waveform.markerSeen` · `deck.waveform`, 0 · next · The pink line with a flag. Markers are saved with the song.

**7. Beatgrid and BPM tuner** (`tuner`, optional, needs Deck 1 loaded)
- `tuner.open` · `deck.bpm`, 0 · tunerOpened 0 · Beat lines miss the kicks? Click the BPM, or press G.
- `tuner.half` · `deck.tuner`, 0 · next · ½ fixes a tempo read at double speed.
- `tuner.bpm` · `deck.tuner`, 0 · next · ↑ ↓ change the BPM by 0.1 (Shift: 1). Fix the spacing first.
- `tuner.slide` · `deck.tuner`, 0 · next · ← → slide the grid 10 ms (Shift: a beat). ⟲ goes back to the analysis.
- `tuner.close` · `deck.tuner`, 0 · tunerClosed 0 · Esc or × closes the tuner.

**8. Stems and effects** (`stems`, optional, needs Deck 1 loaded)
- `stems.chips` · `deck.stems`, 0 · next · VOX, INST, DRMS: lit when you hear that part, hollow when muted.
- `stems.status` · `deck.stemStatus`, 0 · next · Stems are made on load: queued, separating, or failed.
- `stems.effects` · `deck.effects`, 0 · next · Held effects (Echo, Roll, Crush, Trans) show here while held.
- `stems.clash` · `sync.clash` · next · Counts the bars until both vocals would sing over each other.

**9. Mixing two decks** (`mixing`, optional)
- `mixing.phase` · `sync.phase` · next · Green circle on the centre tick: the beats are together.
- `mixing.magnet` · `sync.magnet` · next · Open chain: Magnalock is ready. Closed on green: locked.
- `mixing.mute` · `deck`, 1 · next · A deck turned all the way down washes red.

**10. Settings and help** (`settings`, optional)
- `settings.menu` · `topbar.settings` · next · Theme, Folders, Output device, Analyse whole library, Layout Wizard, Tour.
- `settings.record` · `topbar.record` · next · Record your mix to a WAV in your Music folder.
- `settings.health` · `topbar.health` · next · Amber dot: a helper is missing. Click it for the system report.
- `settings.resources` · `topbar.resources` · next · How hard your computer is working.
- `settings.dropouts` · `topbar.dropouts` · next · Flashes red when the sound tears, with a count.
- `settings.keys` · centred · next · Every key at a glance (keycap grid: Space, 1, 2, P, M, C, G, Ctrl+Z, Delete, Alt+0…5, F11, F1).

**11. Your controller** (`controller`)
- `controller.open` · `topbar.faceplate` · faceplateOpened · This opens a picture of your DDJ-FLX4. Click it.
- `controller.amber` · Faceplate · next · Amber marks what Sholto uses. While this is open, presses explain instead of play.
- `controller.play` · Faceplate `deck.play`, 0 · controlPressed · Press PLAY / PAUSE on the left deck.
- `controller.cue` · Faceplate `deck.cue.transport`, 0 · controlPressed · CUE sets and returns to the cue point.
- `controller.jog` · Faceplate `deck.jog`, 0 · controlPressed · Touch or turn the jog wheel.
- `controller.load` · Faceplate `deck.load`, 0 · controlPressed · Turn Browse to pick, press LOAD to load.
- `controller.pads` · Faceplate `deck.padmode.hotcue`, 0 · controlPressed · Four pad pages; SHIFT for the second page.
- `controller.eq` · Faceplate `mixer.eq.low`, 0 · controlPressed · EQ, FILTER and the faders live on the controller only.
- `controller.crossfader` · Faceplate `mixer.crossfader`, -1 · controlPressed · The crossfader blends Deck 1 into Deck 2.
- `controller.close` · centred · faceplateClosed · Esc closes the guide; it shrinks into its icon.

With no controller connected, a controller step also moves on when the DJ clicks that control on the picture.

### Skip, resume, replay

- **First launch.** Once the Folders and output-device questions are over (the new `StartupSettled` event) and
  no progress is saved, the tour menu opens as a welcome: primary **Start the tour**, dismiss **Not now**.
- **Not now** saves Declined: the tour is never offered by itself again. **Settings ▸ Tour… (F1)** and F1 always work.
- **Pause.** Esc (on a read step), × on the card, or F1 hides the tour and saves the step. The next F1 opens the
  menu with **Resume** as its primary button.
- **The menu** lists every chapter: its icon, title, an amber dot when essential, a status icon (done, current,
  not started) and its step count. Enter or a click plays that one chapter; the primary button plays the
  essential path from the saved step. A done chapter can be replayed.
- **Finished** when every essential chapter is done; the menu then opens once more as "You're set", listing the
  optional chapters.
- **Needs.** A chapter that needs a loaded Deck 1 starts with `load.pick` when Deck 1 is empty.
- **Missing targets.** A step whose target is absent, hidden or zero-sized is skipped (logged once). The health
  dot, stem status, vocal clash badge and phase meter are only sometimes on screen, so this is the normal case.

---

## 2. What the UI can show today

| Capability | Where | Use in the tour |
|---|---|---|
| Amber rest / hover / selected glow | `Faceplate/Views/FaceplateBoard.cs:60-157` | Controller chapter only |
| Halo, bloom, outline shapes | `Faceplate/Views/FaceplateShapeFactory.cs:26-102` | Look reference for the ring |
| Blink, then hold, on a press | `FaceplateBoard.cs:279-288` | Free press feedback |
| Numbered partner badges | `Faceplate/Views/FaceplateStepBadgeFactory.cs:9` | Not reused |
| Id + deck on a drawn shape | `Faceplate/Views/DeviceLayout.cs:14-20` | Model for `GuideTarget` |
| Live press selects a control | `Faceplate/ViewModels/FaceplateViewModel.cs:182-310` | Controller step advance |
| Guide mount turns Inspect on | `MainUI/ViewModels/FaceplateGuideCoordinator.cs:43-83` | Controller chapter |
| Pulsing rings round one icon | `MainUI/Controls/CollapseToIcon/IconHintPulse.cs:17-172` | Model for the pulse |
| Reduced-motion detection | `CollapseToIcon/DesktopMotionPreference.cs:6-20` | Reused as is |
| Per-key "shown" count | `Sholto.App/Lifecycle/HintCounter.cs:10-64` | Model for the progress store |
| Modal frame, scrim, keys | `MainUI/Controls/Modal/ModalShell.axaml:75-82` | The tour menu |
| Focus a control on open | `Controls/Modal/ModalShell.axaml.cs:38-49` | First menu row |
| Numbered step bubbles | `MainUI/Views/LayoutWizardStepper.axaml:83-101` | Look for menu status |
| Toast (one line, 1.8 s) | `ViewModels/ToastViewModel.cs:24-28` | Not used |
| Tooltips | 75 `ToolTip.Tip` in 8 MainUI files | Not used |
| Accessible names | 13 `AutomationProperties` uses | Card sets its own |
| Theme brushes | `Theming/ThemeBrushesFactory.cs:85,115-118` | Amber and scrim source |
| Theme defaults | `Themes/defaults.json:28,30` | New `guide` group goes here |
| Harness screenshots at scale N | `Harness/Ui/UiScenarioDriver.cs`, `DocScreenshots/` | Proof shots |

---

## 3. Gaps

**Sebastian's guess is right: there is no amber pointer or highlighter for anything in the main window.**
The only rings in the app are the Faceplate's, which light shapes of the device drawing inside the Faceplate's
own canvas (`FaceplateBoard.cs:60-157`, measured by `TranslatePoint` at line 69), and `IconHintPulse`, which pulses
round the one top-bar icon it wraps. No adorner, coach-mark, spotlight, tour or onboarding type exists in `src/`.
Avalonia's `AdornerLayer` is in the window template but nothing uses it.

| # | Gap | Evidence | Plan answer |
|---|---|---|---|
| 1 | No pointer, ring or spotlight for app controls | above | `GuideSpotlight` |
| 2 | No stable ids on app controls | few `x:Name`s; DeckView's repeat per deck | `GuideTarget.Id` / `.Deck` |
| 3 | Nothing anchors a card to a control | only `FaceplateBoard.cs:69`, own canvas | `GuideTargetLocator`, `CalloutPlacement` |
| 4 | No step sequencing | LayoutWizard is a fixed 2-step modal | `TutorialViewModel` |
| 5 | No resume point saved | hint counter stores one integer per key | `TutorialProgressStore` |
| 6 | No "startup questions over" signal | `AppLifecycle.cs:63-93` | `StartupSettled` event |
| 7 | Grid z-order and hit-testing | Grid paints later siblings on top | `GuideLayer` last; `ICustomHitTest` |
| 8 | Keyboard path | focus style only on the search box | F1 + tour keys in the key handler |
| 9 | Reduced motion for new animation | solved once in `IconHintPulse` | reuse `IMotionPreference` |
| 10 | Scaling / DPI | harness renders at scale N | DIPs via `TranslatePoint`; 2× proof |
| 11 | Menu popups are separate windows | Avalonia `Menu` popups | target the top-bar item only |
| 12 | No on-screen mixer | `docs/deck.md` "EQ, filter and faders" | taught in the controller chapter |
| 13 | Unanswered `Task` query returns null | `DataBus.Ask` returns `default!` | harness registers a store |
| 14 | Press on the selected control is quiet | `FaceplateViewModel.cs:207-221,287-310` | driver also watches `ActiveRowId` |
| 15 | Targets that come and go | health dot, stem status, clash, phase | skip a step with no target |
| 16 | A modal opening mid-tour | layer is last, would paint over it | hide the layer while any modal is open |

Detail on the ones that bite:

- **7, z-order and clicks.** Grid does not clip and paints in declaration order, so the layer must be the root
  Grid's last child (after the toast, `MainWindow.axaml:795-804`); `SearchOverlay`, `FaceplateHost` and every
  `ModalShell` (output picker, tag editor and track actions included) are earlier siblings. A read step swallows clicks outside the hole and
  lets clicks in the hole through; a try step lets every click through except on the card. That is one
  `ICustomHitTest` with a mode, not a second layer.
- **8, keys.** `OnGlobalKeyDown` (`MainWindow.axaml.cs:113-252`) routes F11 → every open modal (line 129; the output
  picker, tag editor and track actions are ModalShell modals since PR #11) → Faceplate → search → text box → app keys.
  The tour hook goes right after F11 and steps aside while any modal is open.
  F1 is unbound anywhere in `src/`. On a read step the tour takes Enter (next), Backspace (back) and Esc (pause)
  and lets every other key through; on a try step it takes only F1.
- **13, null tasks.** `DataBus.Ask` with no handler reports and returns `default!` (`Sholto.Data/DataBus.cs`, the
  `Ask` method). For `IQuery<Task<T>>` that is a null `Task`; awaiting it throws. The harness builds its own bus
  (`Harness/Program.cs:56`), so it must register a progress store or F1 throws there.
- **14, the quiet press.** A live press raises `BlinkRequested` only when the selected control changes, and
  `Select` raises `SelectionChanged`. When the tour has already selected `deck.play` and the DJ presses PLAY, only
  `ActiveRowId` changes (`FaceplateViewModel.cs:300`). The driver must treat any of the three as a press, and
  ignore the `SelectionChanged` its own `Select` call raises.

Also found, not fixed here: `ModalShell.axaml:58` reads `<Style Selector="">` where the neighbours (lines 63 and
68) are `Button.modalbtn.primary:pointerover` / `:disabled`, so the primary button's own style has probably lost
its selector (by reading). Still there on `develop` `f8518230`; out of scope for this planning branch.

---

## 4. Design: the amber pointer, the ring and the spotlight

### Where it sits

```
MainWindow root Grid (z-order = declaration order)
  DockPanel: top bar, library, decks, sync strip    <- controls carry GuideTarget.Id / GuideTarget.Deck
  SearchOverlay, FaceplateHost
  ModalShell x8: tag editor, track actions, crate picker, system report,
                 layout wizard, settings, folders, output picker
  NEW ModalShell for the tour menu
  load warning, toast
  NEW GuideLayer                                     <- last child: spotlight, ring, pointer, card
```

### The pieces

| Piece | Kind | Folder | Job |
|---|---|---|---|
| `GuideTarget` | attached properties | `MainUI/Controls/Guide` | Marks a control: `Id`, `Deck` (inherits) |
| `GuideTargetLocator` | logic | `Controls/Guide` | (id, deck) → rect in the layer's DIPs, or null |
| `CalloutPlacement` | logic | `Controls/Guide` | Card position, side and pointer line |
| `GuideSpotlight` | drawn control | `Controls/Guide` | Dim, hole, ring, halo, pulse, pointer |
| `GuideOptions` | options | `Controls/Guide` | Pulse period, fade |
| `GuidePalette` | theme | `MainUI/Theming` | `guide.pointer`, `guide.spotlight` |
| `GuideLayer` | view | `MainUI/Views` | Hosts the spotlight and the card |
| `TutorialScript` and kin | model | `MainUI/Tutorial` | Chapters and steps |
| `TutorialScriptFactory` | factory | `MainUI/Tutorial` | JSON text → script |
| `TutorialScriptLoader` | I/O | `MainUI/Tutorial` | Reads `tutorial.json` |
| `TutorialViewModel` | view model | `MainUI/Tutorial` | Runs steps, waits, saves |
| `TutorialStage` | adapter | `MainUI/Tutorial` | What the tour sees in the app |
| `FaceplateStepDriver` | adapter | `MainUI/Tutorial` | Selects a control, reports presses |
| `TourMenuViewModel` | modal content | `MainUI/Tutorial` | Welcome, chapters, resume |
| `TourMenuOverlay` | view | `MainUI/Views` | The menu's body |
| `TutorialProgress` and kin | messages | `Sholto.Data` | Save and read progress |
| `TutorialProgressStore` | App store | `Sholto.App/Lifecycle` | Settings key `tutorial_progress` |
| `StartupSettled` | state event | `Sholto.Data` | Startup questions are over |

Why these places: `GuideTarget` and the spotlight are reusable (a later "what's new" hint can point with them),
so they sit with the other reusable controls in `Controls/`, beside `CollapseToIcon/`. The tour is one feature,
so its model, factory and view models sit together in `Tutorial/` (namespace
`Sholto.Interface.MainUI.Tutorial`; no type or namespace called `Tutorial` or `Guide` exists to shadow).
Progress is domain state the App persists, so it goes over the bus like the hint count.

### How a step runs

1. `TutorialViewModel` makes a step current and raises `PropertyChanged` for `CurrentStep`.
2. `GuideLayer` asks `IGuideTargetLocator.Locate(root, layer, id, deck)`. Null → the view model is told
   (`TargetMissing()`) and skips the step. Otherwise `ICalloutPlacement.Place(...)` gives the card's top-left,
   the side and the pointer line, and the layer sets `GuideSpotlight.Target`, `PointerFrom`, `PointerTo` and moves
   the card.
3. The layer re-measures on the root's `LayoutUpdated` (window resize, a row scrolling, a panel opening).
4. A read step waits for Next. A try step listens: bus events (`MarkerAdded`, `DeckContentChanged`,
   `DeckPlayStateChanged`) and stage changes (search open, query typed, tuner open, Faceplate open, a Faceplate
   press). On the signal the card shows a green check for `TutorialOptions.TryStepAdvanceDelayMs` (700 ms), then
   moves on.
5. Every step change sends `SaveTutorialProgress`.

### Why the layer finds controls by walking the tree

XAML builds the layer, so it cannot take constructor arguments. It gets its collaborators the way
`WaveformControl` already does (`private readonly IWaveformPointerHandler _pointer = new WaveformPointerHandler();`,
with a "forced field initialiser" comment), and its data by binding to the tour view model. The locator walks
`root.GetVisualDescendants()` for the first `Visual` whose `GuideTarget.Id` matches and whose inherited
`GuideTarget.Deck` matches (or the step's deck is -1), that `IsEffectivelyVisible`, with non-zero bounds. The
rect comes from `TranslatePoint` into the layer, so it is in DIPs at any scale.

### Step file

`src/Sholto.Interface.MainUI/Tutorial/tutorial.json`, an `AvaloniaResource` like the themes:

```json
{ "chapters": [
  { "id": "load", "title": "Load and play", "icon": "TourLoadGlyph", "essential": true, "need": "none",
    "steps": [
      { "id": "load.pick", "target": "library.list", "deck": -1, "side": "auto",
        "title": "Load a song", "body": "Highlight a song and press 1 to put it on Deck 1. 2 loads Deck 2.",
        "keys": ["1", "2"], "advance": "deckLoaded", "advanceDeck": 0 }
    ] }
] }
```

`target` null = centred card. `side`: auto, above, below, left, right. `need`: none or deckLoaded. `advance`:
next, searchOpened, searchTyped, searchClosed, deckLoaded, deckPlaying, markerAdded, tunerOpened, tunerClosed,
faceplateOpened, faceplateClosed, controlPressed. `control` names a Faceplate control id (with controlPressed, or
to light it on a read step). Two tests keep the file honest, in the style of `FaceplateDocTests`: every `target`
is a `GuideTarget.Id` set in some `.axaml`, and every `control` is a control in `ddj-flx4.guide.json`.

### Messages

```csharp
public enum TutorialStatus { NotStarted, InProgress, Finished, Declined }
public readonly record struct TutorialProgress(TutorialStatus Status, string? StepId, IReadOnlyList<string> DoneChapters);
public readonly record struct SaveTutorialProgress(TutorialProgress Progress, Origin Origin) : ICommand;
public readonly record struct GetTutorialProgress() : IQuery<Task<TutorialProgress>>;
public readonly record struct StartupSettled() : IStateEvent { public int Slot => 0; }
```

Stored under settings key `tutorial_progress` as `Status|stepId|chapter,chapter`, for example
`InProgress|search.fit|screen,library`. A value that does not read back is NotStarted.

`StartupSettled` is published by `AppLifecycle` once `OutputDeviceChooser.StartAudioAsync` (which awaits the
folders question, then the picker's answer, `OutputDeviceChooser.cs:31-67`) has finished, whether it succeeded
or threw. It is a state event, so a view model that subscribes late still hears it.

### Look defaults

Decided here; Sebastian can override any of them.

| Question | Default | Why |
|---|---|---|
| Pointer and ring colour | `guide.pointer` = `#FFB040` | Faceplate glow amber: already "look here" |
| Spotlight dim | `guide.spotlight` = `#8C000000` | Lighter than the modal scrim `#A0000000` |
| Ring | 2 DIP stroke, 6 DIP gap, 8 DIP corners | Matches the Faceplate outline |
| Halo | 10 DIP soft band, 35% alpha | Matches the Faceplate halo |
| Pulse | ring grows 0→14 DIP and fades, every 1.1 s | Same feel as the icon hint |
| Pointer | filled arrow, 28 DIP, stops 4 DIP short of the ring | Reads before the words |
| Pointer motion | bobs 6 DIP toward the target each pulse | Draws the eye |
| Reduced motion | still ring, halo and pointer; no fade | `IconHintPulse` rule |
| Card | SurfaceRaised, 1 DIP amber border, 10 DIP corners, 340 DIP max | Ties card to ring |
| Card order | icon + "DECKS · 3/5", title, 2 lines max, keycaps, dots, buttons | Picture, keys, words |
| Try step | Next becomes Skip; "Your turn" with a pulsing arrow glyph | Waiting is visible |
| Try success | green check for 0.7 s, then next | Confirms the move |
| Try-step dim | half the read-step alpha; clicks pass | The DJ needs the app |
| Controller steps | no dim; card docked bottom-left of the board | The guide already points |
| Welcome | tour menu in a Regular ModalShell | One frame for overlays |
| Menu status icons | check, ring with dot, hollow ring | Shape differs, not only colour |
| Essential mark | small amber dot before the title | Amber = the tour |
| Menu entry | Settings ▸ Tour… (F1), top of the menu | Findable |
| Keys | F1 tour; read: Enter, Backspace, Esc | F1 is help everywhere |
| Not now | never offered by itself again | Don't nag |
| Existing users | offered once too (no progress saved) | They have not seen it |

---

## 5. Not in scope

- A keyboard Faceplate (dropped from TODO.md on 2026-12-19; this tour teaches keys in context plus one keycap card).
- Sub-menu items (menu popups are separate windows), and anything inside a modal (track actions, tag editor, output
  picker and the rest): the tour points at the screen, not into dialogs.
- **Settings ▸ Settings…**: its backspin knobs no longer do anything (`docs/features.md:109`).
- Fixing `ModalShell.axaml:58`.
- Translations.

## 6. Base

Written against `develop` at `f8518230`. That commit already contains `refactor/overlays-on-modalshell` (PR #11), so the
tag editor, track actions and output picker are ModalShell modals listed in `MainViewModel.Modals`. Every file:line
reference here is from that commit.
