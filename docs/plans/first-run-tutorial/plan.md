# First-Run Tutorial Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or
> superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A first-run tour that points at the real controls with an amber ring, pointer and spotlight. It has
11 chapters (6 essential) and can be skipped, paused, resumed and replayed from a ModalShell menu. The controller
chapter runs on the Faceplate.

**Architecture:**
- A reusable highlighter lives in `MainUI/Controls/Guide`: controls carry `GuideTarget.Id`/`.Deck` attached
  properties, a locator measures them into a `GuideLayer` declared last in `MainWindow`, and a drawn `GuideSpotlight`
  paints the dim, ring and pointer.
- The tour lives in `MainUI/Tutorial`: a JSON script, a view model that runs steps and listens for the DJ's move,
  and a menu as ModalShell content.
- Progress is App state, saved over the bus (`SaveTutorialProgress` / `GetTutorialProgress`) by an App store under
  the settings key `tutorial_progress`. A new `StartupSettled` event tells the UI when the startup questions are over.

**Tech Stack:** .NET 10, Avalonia 11 (headless + Skia in tests), xUnit, System.Text.Json.

**Spec:** [README.md](README.md) in this folder (brainstorm, audit, gaps, design, look defaults). Read it first; this
plan argues from it and does not repeat its tables.

## Global Constraints

- Builders work in **cloud sessions**, never on the desktop.
- **Tests: per-task red/green only.** Run only the new test with `dotnet test <project> --filter "FullyQualifiedName~<Class>"`.
  Never run the full suite, `just test` or `dotnet test Sholto.slnx` between tasks. There is **one** full CI run, in Task 17.
- Do not change `Controls/Modal/ModalShell.*` or any existing modal's content. The tour adds one more ModalShell (its menu)
  and nothing else to the modal family.
- **No statics.** The exceptions are `const`, extension methods, and Avalonia property registrations with their
  `Get`/`Set` accessors (`GuideTarget` is one, like `DeviceLayout`).
- Collaborators come in through constructors as interfaces we own; the one exception is `FaceplateViewModel`, the sealed type
  `IFaceplateGuideCoordinator.AttachFaceplate` already takes.
- Use a primary constructor when the constructor only stores. Use an explicit one when it subscribes or calls something
  (`TutorialStage`, `FaceplateStepDriver`, `TutorialViewModel`).
- One top-level type per file. Each namespace is the project root plus the folder path.
- A type that builds something is `XFactory : IXFactory` with `Create(...)`. No `Parser`/`Mapper`/`Converter`/`Provider`/`Json` suffixes.
- **No colour literals** in code or XAML. Colours live only in `Themes/defaults.json`. XAML binds `{DynamicResource Sholto…}`.
- Tunables go in `GuideOptions` and `TutorialOptions`, registered in `SholtoOptions`. Each default is pinned by a test, and
  each class reads `IOptions<T>.Value` once in its constructor.
- Reduced motion comes only from `IMotionPreference`. Time comes from `IFrameClock`, so the harness's `ManualFrameClock`
  drives it.
- XAML-built controls get collaborators as forced field initialisers with the `WaveformControl` comment ("Forced field
  initialiser: XAML constructs this control"), and data through bindings.
- **Pictures before words.** Chapter status and the essential mark are icons from `Themes/TourIcons.axaml`. Each status
  has its own shape (check, ring with a dot, hollow ring).
- **Commits:** follow the repo's `CLAUDE.md` › Git conventions (identity `freedomfirst26`, no co-author trailer). One
  commit per task, subject `feat(tour): …` or `test(tour): …`.
- **Branches:** each task branches `feat/tour-tNN-<topic>` from the tip of `feat/first-run-tutorial` at its wave's start
  and merges back at the wave's end. Files are disjoint within a wave, so the merges do not conflict. Task 17 opens the
  PR into `develop`.
- **Base.** Written against `develop` at `f8518230`, which already has `refactor/overlays-on-modalshell` (PR #11). If `develop`
  has moved when a wave starts, rebase `feat/first-run-tutorial` on it first.

## Review Focus

1. **The window is resized or the list scrolls while a step shows.** The ring and card must follow the target, not stay
   where it was. Pinned in Task 12 (`Ring_follows_the_target_after_a_layout_change`).
2. **The target vanishes mid-step:** the health dot clears, or the tuner is closed during a read step. The step is skipped,
   with no ring round empty space. Pinned in Task 10 (`TargetMissing_skips_the_step`) and Task 12
   (`A_target_that_disappears_skips_the_step`).
3. **The theme changes during the tour.** The ring, pointer and dim repaint in the new colours on the next frame. Pinned in
   Task 7 (`A_brush_change_repaints`).
4. **The saved progress comes from another build or is hand-edited** (`Finished|bogus.step|x`, `InProgress`). It reads as
   NotStarted when it cannot be read, and an unknown step resumes at the first essential chapter not done. Pinned in Task 3
   (codec tests) and Task 10 (`An_unknown_saved_step_resumes_at_the_first_essential_chapter_not_done`).
5. **A modal opens over a running step:** Settings from the menu, or the output picker after a device unplug. The layer
   hides, keys go to the modal, and the step comes back when it closes. Pinned in Task 14 (`ShowGuide_is_false_while_a_modal_is_open`)
   and Task 15 (`Enter_goes_to_an_open_modal_not_the_tour`).

---

## Waves and parallelism

| Wave | Tasks | Parallel | Gate before it starts |
|---|---|---|---|
| 0 | 1-2 | 2 | none |
| 1 | 3-11 | 9 | wave 0 merged |
| 2 | 12-14 | 3 | wave 1 merged |
| 3 | 15-16 | 2 | wave 2 merged |
| 4 | 17 | 1 | wave 3 merged |

17 tasks; at most 9 builders at once. A builder may run its new tests (red, then green). Only Task 17 runs everything.

**Screenshots.** Waves 0-2 have no wired screen yet. Their visual tasks (7, 12) prove themselves with a headless-render
test that writes a PNG under `TestResults/tour/`, which the builder looks at. The Harness proof shots for every visual
task are listed in Task 16 and captured in Task 17.

## File ownership map

Every **new** file belongs to the task whose Files block creates it. Existing files, and the only task allowed to edit each:

| Existing file | Wave | Task |
|---|---|---|
| `src/Sholto.App.Settings/SettingsKeys.cs` | 1 | 3 |
| `src/Sholto.App/Lifecycle/AppLifecycle.cs` | 1 | 4 |
| `MainUI/Theming/SholtoTheme.cs` | 1 | 6 |
| `MainUI/Theming/SholtoThemeFactory.cs` | 1 | 6 |
| `MainUI/Theming/ThemeBrushesFactory.cs` | 1 | 6 |
| `MainUI/Themes/defaults.json` | 1 | 6 |
| `MainUI/Sholto.Interface.MainUI.csproj` | 1 | 8 |
| `MainUI/App.axaml` | 2 | 12 |
| `MainUI/Views/DeckView.axaml` | 2 | 13 |
| `MainUI/Views/SearchOverlay.axaml` | 2 | 13 |
| `MainUI/Views/TrackListHeader.axaml` | 2 | 13 |
| `MainUI/Views/TrackListEmpty.axaml` | 2 | 13 |
| `src/Sholto.Host/SholtoOptions.cs` | 2 | 14 |
| `src/Sholto.Host/AppStackFactory.cs` | 2 | 14 |
| `src/Sholto.Host/LiveEntities.cs` | 2 | 14 |
| `MainUI/ViewModels/MainViewModelFactory.cs` | 2 | 14 |
| `MainUI/ViewModels/MainViewModel.cs` | 2 | 14 |
| `Harness/Ui/BenchAppFactory.cs` | 2 | 14 |
| `Harness/Program.cs` | 2 | 14 |
| `tests/Sholto.Interface.MainUI.Tests/TestMainViewModelFactory.cs` | 2 | 14 |
| `MainUI/Views/MainWindow.axaml` | 3 | 15 |
| `MainUI/Views/MainWindow.axaml.cs` | 3 | 15 |
| `Harness/Ui/UiScenarioDriver.cs` | 3 | 16 |
| `Harness/State/UiStateSnapshot.cs` | 3 | 16 |
| `Harness/DocScreenshots/scenarios.py` | 3 | 16 |
| `Harness/DocScreenshots/compose.py` | 3 | 16 |
| `docs/features.md` | 4 | 17 |
| `docs/README.md` | 4 | 17 |
| `CHANGELOG.md` | 4 | 17 |
| `pictures/tour-*.webp` (new) | 4 | 17 |

`MainUI` = `src/Sholto.Interface.MainUI`; `Harness` = `tools/Sholto.Interface.MainUI.Harness`. MainUI tests go in
`tests/Sholto.Interface.MainUI.Tests/Guide/` or `…/Tutorial/` (namespaces `Sholto.Interface.MainUI.Tests.Guide` and
`….Tutorial`).

---

## Wave 0: contracts

### Task 1: Bus messages for tour progress and startup

**Files:**
- Create: `src/Sholto.Data/TutorialStatus.cs`, `TutorialProgress.cs`, `SaveTutorialProgress.cs`, `GetTutorialProgress.cs`, `StartupSettled.cs`
- Test: `tests/Sholto.Data.Tests/TutorialMessagesTests.cs`

**Interfaces:**
- Consumes: `ICommand`, `IQuery<T>`, `IStateEvent`, `Origin` (existing).
- Produces:
  ```csharp
  public enum TutorialStatus { NotStarted, InProgress, Finished, Declined }
  public readonly record struct TutorialProgress(TutorialStatus Status, string? StepId, IReadOnlyList<string> DoneChapters);
  public readonly record struct SaveTutorialProgress(TutorialProgress Progress, Origin Origin) : ICommand;
  public readonly record struct GetTutorialProgress() : IQuery<Task<TutorialProgress>>;
  public readonly record struct StartupSettled() : IStateEvent { public int Slot => 0; }
  ```
  `TutorialProgress` equality compares `DoneChapters` by reference, so tests compare its fields.

- [ ] **Step 1: Write the failing tests.** `Startup_settled_is_a_singleton_state_event` asserts `new StartupSettled().Slot == 0`
  and `Assert.IsAssignableFrom<IStateEvent>(new StartupSettled())`. `Get_tutorial_progress_answers_a_task_of_progress` asserts
  `typeof(IQuery<Task<TutorialProgress>>).IsAssignableFrom(typeof(GetTutorialProgress))`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Data.Tests --filter "FullyQualifiedName~TutorialMessagesTests"`. Expected: build FAIL (types missing).
- [ ] **Step 3: Add the five types.** Doc comments in the style of `RecordHintShown.cs`. `StartupSettled`'s comment says: published
  once by the App when the folders question and the output-device question are both over, answered or not; a state event.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): bus messages for tour progress and startup settled`.

### Task 2: MainUI contracts, attached properties and options

**Files:**
- Create in `MainUI/Controls/Guide/`: `GuideTarget.cs`, `IGuideTargetLocator.cs`, `ICalloutPlacement.cs`, `CalloutPlacementResult.cs`,
  `CalloutSide.cs`, `GuideStepMode.cs`, `IGuideShapeFactory.cs`, `GuideOptions.cs`
- Create in `MainUI/Tutorial/`: `TutorialScript.cs`, `TutorialChapter.cs`, `TutorialStep.cs`, `TutorialAdvance.cs`, `TutorialNeed.cs`,
  `ITutorialScriptFactory.cs`, `ITutorialScriptLoader.cs`, `ITutorialRunner.cs`, `ITutorialViewModel.cs`, `ITutorialViewModelFactory.cs`,
  `ITutorialStage.cs`, `ITutorialFaceplate.cs`, `IFaceplateStepDriverFactory.cs`, `ITourMenuViewModel.cs`, `ITourMenuViewModelFactory.cs`,
  `TourChapterRow.cs`, `TourChapterState.cs`, `TourMenuMood.cs`, `TutorialOptions.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Guide/GuideTargetTests.cs`, `tests/Sholto.Interface.MainUI.Tests/Tutorial/TutorialOptionsTests.cs`

**Interfaces (Produces, exact):**

```csharp
// Controls/Guide
public static class GuideTarget   // Avalonia attached-property registration: framework-forced, as DeviceLayout
{
    public static readonly AttachedProperty<string?> IdProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Id", typeof(GuideTarget));
    public static readonly AttachedProperty<int> DeckProperty =
        AvaloniaProperty.RegisterAttached<Control, int>("Deck", typeof(GuideTarget), defaultValue: -1, inherits: true);
    // GetId/SetId/GetDeck/SetDeck accessors, as DeviceLayout.cs:39-44
}
public interface IGuideTargetLocator { Rect? Locate(Visual root, Visual relativeTo, string id, int deck); }
public interface ICalloutPlacement
{
    CalloutPlacementResult Place(Rect target, Size card, Size layer, CalloutSide preferred);
    CalloutPlacementResult Centre(Size card, Size layer);
}
public readonly record struct CalloutPlacementResult(Point CardTopLeft, CalloutSide Side, Point PointerFrom, Point PointerTo);
public enum CalloutSide { Auto, Above, Below, Left, Right, Centre }
public enum GuideStepMode { Read, Try, Bare }   // Bare: no dim, no ring (controller steps)
public interface IGuideShapeFactory
{
    Geometry CreateDim(Size layer, Rect hole);          // whole layer minus a rounded hole
    Geometry CreatePointer(Point from, Point to);       // filled arrow, tip exactly at 'to'
    Rect CreateHole(Rect target);                       // target inflated by the ring gap
}
public sealed class GuideOptions { public int PulsePeriodMs { get; set; } = 1100; public int FadeMs { get; set; } = 180; }

// Tutorial
public enum TutorialAdvance { Next, SearchOpened, SearchTyped, SearchClosed, DeckLoaded, DeckPlaying, MarkerAdded,
                              TunerOpened, TunerClosed, FaceplateOpened, FaceplateClosed, ControlPressed }
public enum TutorialNeed { None, DeckLoaded }
public sealed record TutorialStep(string Id, string ChapterId, string? TargetId, int TargetDeck, CalloutSide Side,
    string Title, string Body, IReadOnlyList<string> Keys, TutorialAdvance Advance, int AdvanceDeck, string? ControlId)
{ public bool IsTry => Advance != TutorialAdvance.Next; }
public sealed record TutorialChapter(string Id, string Title, string IconKey, bool IsEssential, TutorialNeed Need,
    IReadOnlyList<TutorialStep> Steps);
public sealed record TutorialScript(IReadOnlyList<TutorialChapter> Chapters);
public interface ITutorialScriptFactory { TutorialScript Create(string json); }
public interface ITutorialScriptLoader { TutorialScript Load(); }
public interface ITutorialRunner
{
    TutorialScript Script { get; }
    TutorialProgress Progress { get; }
    void StartEssentials();               // from the saved step when InProgress, else the first essential chapter
    void StartChapter(string chapterId);  // that chapter alone
    void Decline();
}
public interface ITutorialViewModel : ITutorialRunner, INotifyPropertyChanged
{
    ITourMenuViewModel Menu { get; }
    bool IsShowing { get; }                    // a step is on screen
    TutorialStep? CurrentStep { get; }
    TutorialChapter? CurrentChapter { get; }
    int StepNumber { get; }                    // 1-based within the chapter
    int StepCount { get; }
    bool IsSucceeded { get; }                  // a try step's move was seen; the check is showing
    GuideStepMode Mode { get; }                // Read, Try, or Bare for controller steps
    bool IsMotionReduced { get; }
    TimeSpan PulsePeriod { get; }
    void Next();
    void Back();
    void Pause();
    void OpenMenu();                           // Finished mood when Progress is Finished, else Menu
    void TargetMissing();                      // the layer cannot find CurrentStep's target
    bool HandleKey(Key key, KeyModifiers modifiers);
}
public interface ITutorialViewModelFactory { ITutorialViewModel Create(ITutorialStage stage); }
public interface ITutorialStage
{
    bool IsSearchOpen { get; }
    bool HasSearchQuery { get; }
    bool IsTunerOpen(int deck);
    bool IsFaceplateOpen { get; }
    ITutorialFaceplate? Faceplate { get; }     // null until the guide's view model is attached
    event Action? Changed;
}
public interface ITutorialFaceplate { void Show(string controlId, int deck); event Action<string, int>? Pressed; }
public interface IFaceplateStepDriverFactory { ITutorialFaceplate Create(Sholto.Interface.Faceplate.ViewModels.FaceplateViewModel faceplate); }
public enum TourChapterState { NotStarted, Current, Done }
public enum TourMenuMood { Welcome, Menu, Finished }
public sealed record TourChapterRow(string ChapterId, string Title, string IconKey, bool IsEssential, TourChapterState State, int StepCount);
public interface ITourMenuViewModel : IModalContent
{
    TourMenuMood Mood { get; }
    IReadOnlyList<TourChapterRow> Chapters { get; }
    int HighlightedIndex { get; }              // -1 = no row
    void Open(TourMenuMood mood);
    void Play(int index);
}
public interface ITourMenuViewModelFactory { ITourMenuViewModel Create(ITutorialRunner runner); }
public sealed class TutorialOptions { public bool OfferOnFirstRun { get; set; } = true; public int TryStepAdvanceDelayMs { get; set; } = 700; }
```

- [ ] **Step 1: Write the failing tests.**
  - `GuideTargetTests` (call `AvaloniaTestApp.EnsureStarted()` first):
    - `Deck_defaults_to_minus_one`;
    - `Deck_is_inherited_by_children`: a `Border` inside a `StackPanel` with `GuideTarget.SetDeck(panel, 1)` reads `GetDeck(border) == 1`;
    - `Id_is_not_inherited`: the child's `GetId` is null.
  - `TutorialOptionsTests`: `Defaults_are_pinned` asserts `1100`, `180`, `true`, `700`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~GuideTargetTests|FullyQualifiedName~TutorialOptionsTests"`. Expected: build FAIL.
- [ ] **Step 3: Add every type above.** `ITourMenuViewModel` uses `Sholto.Interface.MainUI.Controls.Modal.IModalContent`;
  `ITutorialViewModel.HandleKey` uses `Avalonia.Input` types, as `IModal.HandleKey` does.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): guide and tour contracts`.

---

## Wave 1: parts, built in parallel against the contracts

### Task 3: App progress store

**Files:**
- Create in `src/Sholto.App/Lifecycle/`: `ITutorialProgressStore.cs`, `TutorialProgressStore.cs`, `MemoryTutorialProgressStore.cs`,
  `ITutorialProgressCodec.cs`, `TutorialProgressCodec.cs`
- Modify: `src/Sholto.App.Settings/SettingsKeys.cs` (after `HintShownPrefix`)
- Test: `tests/Sholto.App.Tests/Lifecycle/TutorialProgressStoreTests.cs`, `TutorialProgressCodecTests.cs`

**Interfaces:**
- Consumes: Task 1 messages; `ILibraryDatabase`, `ILogFactory`, `AppLifecycleRig` (tests), as `HintCounter` / `HintCounterTests` use them.
- Produces:
  - `public interface ITutorialProgressStore : ICommandHandler<SaveTutorialProgress>, IQueryHandler<GetTutorialProgress, Task<TutorialProgress>>;`
  - `public sealed class TutorialProgressStore(ILibraryDatabase database, ITutorialProgressCodec codec, ILogFactory logs) : ITutorialProgressStore`
  - `public sealed class MemoryTutorialProgressStore : ITutorialProgressStore`, for hosts with no database. It starts NotStarted
    and returns the last progress saved.
  - `public interface ITutorialProgressCodec { string Encode(TutorialProgress p); TutorialProgress Decode(string? stored); }`
  - `SettingsKeys.TutorialProgress = "tutorial_progress"`, with the comment "`Status|stepId|chapter,chapter`; absent or
    unreadable = not started".

- [ ] **Step 1: Write the failing tests.**
  - Codec:
    - `Encodes_status_step_and_chapters`: `(InProgress, "search.fit", ["screen","library"])` → `"InProgress|search.fit|screen,library"`.
    - `A_null_step_and_no_chapters_encode_as_empty_fields`: → `"Declined||"`.
    - `Decodes_what_it_encodes`: round trip of the first case, comparing fields.
    - `Unreadable_values_decode_as_not_started`: a theory over `null`, `""`, `"Bogus|x|y"`, `"InProgress"`; status NotStarted,
      step null, chapters empty.
    - `A_known_status_keeps_an_unknown_step`: `"Finished|bogus.step|x"` → Finished, `"bogus.step"`, `["x"]`.
  - Store:
    - `Saved_progress_reads_back_after_a_restart`: `rig.Settings.Peek(SettingsKeys.TutorialProgress) == "InProgress|search.fit|screen,library"`,
      and a second store over the same rig reads the same fields.
    - `Nothing_saved_reads_as_not_started`.
    - `An_unavailable_database_saves_nothing_and_reads_not_started`: `new AppLifecycleRig(databaseAvailable: false)`.
    - `Memory_store_returns_what_was_saved`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~TutorialProgress"`. Expected: build FAIL.
- [ ] **Step 3: Implement.**
  - Copy `HintCounter`'s shape: one `SemaphoreSlim` turn, a read waits behind writes, `await _database.Opened` (null = unavailable),
    and errors go to the log.
  - The codec splits on `'|'` into exactly 3 parts and parses the status with `Enum.TryParse(ignoreCase: false)`. An empty step
    becomes null. Chapters split on `','` with `RemoveEmptyEntries`.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): save and read tour progress in the App`.

### Task 4: `StartupSettled` from the App lifecycle

**Files:**
- Modify: `src/Sholto.App/Lifecycle/AppLifecycle.cs:91-93` (the `StartAudioAsync` call in `Start`)
- Test: `tests/Sholto.App.Tests/Lifecycle/StartupSettledTests.cs`

**Interfaces:**
- Consumes: `StartupSettled` (Task 1); `OutputDeviceChooser.StartAudioAsync(Task beforeAsking)`, which completes after the
  picker's answer (`OutputDeviceChooser.cs:31-67`).
- Produces: `AppLifecycle` publishes `StartupSettled` once, on the app thread, after `StartAudioAsync` ends (normally or by throwing).

- [ ] **Step 1: Write the failing tests** with `AppLifecycleRig`. Drive the questions the way `OutputDeviceChooserTests` and
  `FolderStartupTests` do; read those first.
  - `Startup_settles_only_after_the_output_question_is_answered`: no saved device → `OutputDeviceNeeded` is published and no
    `StartupSettled` yet. After `ChooseOutputDevice`, exactly one `StartupSettled`.
  - `Startup_settles_with_no_questions_when_folders_and_device_are_saved`: exactly one.
  - `Startup_settles_even_when_starting_audio_fails`: the rig's audio output throws on start; still exactly one.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.App.Tests --filter "FullyQualifiedName~StartupSettledTests"`. Expected: FAIL (no event).
- [ ] **Step 3: Implement.** Replace `_ = _outputDevice.StartAudioAsync(_foldersSettled.Task);` with `_ = SettleStartupAsync();`.
  `private async Task SettleStartupAsync()` wraps that await in `try/finally`; the `finally` does
  `await _appThread.InvokeAsync(() => _publisher.Publish(new StartupSettled()))`. Keep the existing comment above the call.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): announce when the startup questions are over`.

### Task 5: Target locator and card placement

**Files:**
- Create: `MainUI/Controls/Guide/GuideTargetLocator.cs`, `MainUI/Controls/Guide/CalloutPlacement.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Guide/GuideTargetLocatorTests.cs`, `…/Guide/CalloutPlacementTests.cs`

**Interfaces:**
- Consumes: `IGuideTargetLocator`, `ICalloutPlacement`, `CalloutPlacementResult`, `CalloutSide`, `GuideTarget` (Task 2).
- Produces: `public sealed class GuideTargetLocator : IGuideTargetLocator`; `public sealed class CalloutPlacement : ICalloutPlacement`.

Placement rules (`const` layout pixels in `CalloutPlacement`):
- `Gap = 36` between the target edge and the card; `Margin = 12` is the card's minimum inset from the layer edge.
- `PointerStandoff = 10`: the pointer tip stops this far outside the target (6 ring gap + 4).
- `Auto` tries Below, Above, Right, Left, and takes the first side where the whole card fits inside the margin. A
  non-`Auto` preferred side is tried first. If nothing fits, use `Centre`.
- Above/Below: the card is centred on the target's centre X, then clamped into `[Margin, layer.Width - card.Width - Margin]`.
  Left/Right do the same on Y.
- `PointerTo`: on the target edge facing the card, at the target's centre on the other axis, moved out by `PointerStandoff`.
  `PointerFrom`: on the card edge facing the target, at the same cross-axis value clamped into the card's span less 10 at
  each end. For `Centre`, both are the card centre (no pointer is drawn).

- [ ] **Step 1: Write the failing tests.**
  - Placement, with layer `1200×800` and card `300×120`:
    - `Below_is_chosen_when_it_fits`: target `(100,100,200,40)` → `Below`, `CardTopLeft == (50, 176)`.
    - `Above_when_below_would_leave_the_layer`: target `(100,700,200,40)` → `Above`, `CardTopLeft.Y == 544`.
    - `The_card_is_clamped_inside_the_margin`: target `(1100,100,80,40)` → `CardTopLeft.X == 888`.
    - `Preferred_side_wins_when_it_fits`: the first case's target with `Right` → `Right`, `CardTopLeft == (336, 60)`.
    - `Centre_when_no_side_fits`: target `(0,0,1200,800)` → `Centre`, `CardTopLeft == (450, 340)`.
    - `The_pointer_stops_outside_the_target`: first case → `PointerTo == (200, 150)`, `PointerFrom.Y == 176`.
  - Locator (headless `Window` 800×600 with a `Canvas` child; `window.Show()`; run layout):
    - `Finds_a_control_by_id_in_the_layers_coordinates`: `Border` 50×20 at Canvas (30,40) with Id `"x"` → `Rect(30,40,50,20)`.
    - `Matches_the_inherited_deck`: two `Panel`s with Deck 0 and 1, each holding a Border with Id `"deck.bpm"`. Deck 1 returns
      the second one's rect.
    - `Deck_minus_one_takes_the_first_match`.
    - `Hidden_and_zero_sized_targets_are_null`: `IsVisible=false`, and `Width=0`.
    - `An_unknown_id_is_null`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~Sholto.Interface.MainUI.Tests.Guide"`. Expected: FAIL.
- [ ] **Step 3: Implement.** The locator walks `root.GetVisualDescendants()` (include `root`) for the first `Control` whose
  `GetId` equals the id, whose `GetDeck` matches (or the asked deck is -1), that `IsEffectivelyVisible` with non-zero
  `Bounds.Size`. It returns `new Rect(control.TranslatePoint(default, relativeTo)!.Value, control.Bounds.Size)`, or null when
  `TranslatePoint` gives null.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): find a guide target and place the card beside it`.

### Task 6: Theme `guide` colours

**Files:**
- Create: `MainUI/Theming/GuidePalette.cs`: `public sealed record GuidePalette(Color Pointer, Color Spotlight);`
- Modify: `MainUI/Theming/SholtoTheme.cs` (add `GuidePalette Guide` as the **last** positional parameter, after `EffectChipBg`)
- Modify: `MainUI/Theming/SholtoThemeFactory.cs`:
  - the schema comment near line 83: `"guide": { "pointer", "spotlight" },        // OPTIONAL`;
  - the construction near line 139: `Guide: new GuidePalette(Lookup(root, "guide", "pointer"), Lookup(root, "guide", "spotlight"))`.
- Modify: `MainUI/Theming/ThemeBrushesFactory.cs:115-118`: publish `resources["SholtoGuidePointer"]` and `resources["SholtoGuideSpotlight"]`
  with `Solid(...)`.
- Modify: `MainUI/Themes/defaults.json`: `"guide": { "pointer": "#FFB040", "spotlight": "#8C000000" }` after `faceplate`.
- Test: `tests/Sholto.Interface.MainUI.Tests/Theming/GuidePaletteTests.cs`

**Interfaces:**
- Produces: resource keys `SholtoGuidePointer` and `SholtoGuideSpotlight`, used by Tasks 7 and 12 through `{DynamicResource …}`.

- [ ] **Step 1: Write the failing tests.**
  - `A_theme_without_a_guide_group_takes_the_defaults`: every bundled theme's `Guide.Pointer` equals the colour `defaults.json`
    gives (read that file through the same `AssetLoader` path the loader uses, not a literal in the test). Same for `Spotlight`.
  - `A_theme_guide_group_overrides_the_default`: a theme JSON with `"guide": {"pointer": "#112233"}` → `Pointer == Color.Parse("#112233")`.
  - `The_brushes_factory_publishes_both_guide_brushes`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~GuidePaletteTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** as listed under Files. Do not add `guide` to any bundled theme file.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): theme colours for the guide pointer and spotlight`.

### Task 7: The drawn spotlight, ring and pointer

**Files:**
- Create: `MainUI/Controls/Guide/GuideSpotlight.cs`, `MainUI/Controls/Guide/GuideShapeFactory.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Guide/GuideSpotlightTests.cs`, `…/Guide/GuideShapeFactoryTests.cs`

**Interfaces:**
- Consumes: `IGuideShapeFactory`, `GuideStepMode` (Task 2).
- Produces: `public sealed class GuideShapeFactory : IGuideShapeFactory`. `public sealed class GuideSpotlight : Control, ICustomHitTest`
  has these StyledProperties, used by Task 12 from XAML:
  - `Target` (`Rect?`): the target's rect. The drawn hole is `CreateHole(Target)`. Null means dim everything.
  - `PointerFrom`, `PointerTo` (`Point?`): no pointer when either is null.
  - `Mode` (`GuideStepMode`), `IsMotionReduced` (`bool`), `PulsePeriod` (`TimeSpan`).
  - `PointerBrush`, `SpotlightBrush` (`IBrush?`).
  - `PulsePhase` (`double`, animated 0→1).

Drawing (`const` layout pixels, values from README › Look defaults):
- `RingGap = 6` (used by `CreateHole`), `Corner = 8`, `RingThickness = 2`, `HaloThickness = 10`, `HaloOpacity = 0.35`.
- `PulseReach = 14`, `PulseOpacity = 0.85`, `BobReach = 6`, `TryDimOpacity = 0.5`.
- Pointer: shaft 4 wide; head 14 wide and 12 long.

Paint order:
1. The dim: `SpotlightBrush` over `CreateDim(Bounds.Size, hole)`. Try mode pushes `TryDimOpacity`; Bare mode draws no dim.
2. The halo, then the ring, in `PointerBrush`.
3. The pulse ring: grows by `PulsePhase * PulseReach` with opacity `(1 - PulsePhase) * PulseOpacity`. Skipped under reduced motion.
4. The pointer: `CreatePointer` filled with `PointerBrush`, moved toward `PointerTo` by `sin(PulsePhase·π)·BobReach` (0 under reduced motion).

Bare mode draws nothing at all. The pulse is an Avalonia `Animation` on `PulsePhaseProperty` with `IterationCount.Infinite` and
`Duration = PulsePeriod`, cancelled the way `IconHintPulse.StartPulse`/`StopPulse` do. It runs only while attached, visible,
`Target != null` and `!IsMotionReduced`.

`HitTest(Point p)`:
- Read: true, except inside the hole (so clicks there reach the control); with no `Target`, true everywhere.
- Try and Bare: always false.

- [ ] **Step 1: Write the failing tests** (headless, `AvaloniaTestApp.EnsureStarted()`). The window is 400×300 on a background
  brush; `Target = (100,100,80,40)`, so the drawn hole is `(94,94,92,52)`.
  - Shapes:
    - `The_hole_is_the_target_inflated_by_six`;
    - `The_dim_has_a_hole`: `FillContains` is false at the hole centre and true at `(1,1)`;
    - `The_pointer_tip_is_at_to`: the bounds contain both points, and `FillContains` is true 2 DIP before `to` along the line.
  - Hit testing:
    - `Read_mode_swallows_clicks_outside_the_hole_and_passes_them_inside`;
    - `No_target_in_read_mode_swallows_everywhere`;
    - `Try_and_bare_modes_pass_every_click`.
  - Pixels (capture with `CaptureRenderedFrame()` and save to `TestResults/tour/spotlight-*.png`):
    - `The_ring_is_drawn_in_the_pointer_brush`: the pixel at `(94,120)` is the pointer colour;
    - `Outside_is_dimmed_and_the_hole_is_clear`;
    - `A_brush_change_repaints`: a new `PointerBrush` changes the ring pixel after the next frame;
    - `Bare_mode_draws_nothing`.
  - Motion: `Reduced_motion_never_starts_the_pulse`: `PulsePhase` is still 0 after running the dispatcher for 300 ms.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~GuideSpotlightTests|FullyQualifiedName~GuideShapeFactoryTests"`. Expected: FAIL.
- [ ] **Step 3: Implement.** `GuideSpotlight` gets its `IGuideShapeFactory` as a forced field initialiser, with the `WaveformControl`
  comment. Register `AffectsRender` for every drawn property. Cache pens per brush, as `IconHintPulse` does.
- [ ] **Step 4: Run the same filter.** Expected: PASS. Open the PNGs and check they look like README › Look defaults.
- [ ] **Step 5: Commit** `feat(tour): spotlight, amber ring and pointer`.

### Task 8: The tour script

**Files:**
- Create: `MainUI/Tutorial/TutorialScriptFactory.cs`, `MainUI/Tutorial/TutorialScriptLoader.cs`, `MainUI/Tutorial/tutorial.json`
- Modify: `MainUI/Sholto.Interface.MainUI.csproj`: add `<AvaloniaResource Include="Tutorial\tutorial.json" />` beside the `Themes\**` line
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/TutorialScriptFactoryTests.cs`, `…/Tutorial/TutorialScriptContentTests.cs`

**Interfaces:**
- Consumes: the Task 2 model types; `ITutorialScriptFactory`, `ITutorialScriptLoader`.
- Produces:
  - `public sealed class TutorialScriptFactory : ITutorialScriptFactory`
  - `public sealed class TutorialScriptLoader(ITutorialScriptFactory factory) : ITutorialScriptLoader`, which reads
    `avares://Sholto.Interface.MainUI/Tutorial/tutorial.json` through `AssetLoader` the way `SholtoThemeLoader` reads themes.
  - The chapter icon keys Task 12 must define: `TourScreenGlyph`, `TourLibraryGlyph`, `TourSearchGlyph`, `TourCratesGlyph`,
    `TourLoadGlyph`, `TourWaveformGlyph`, `TourTunerGlyph`, `TourStemsGlyph`, `TourMixGlyph`, `TourSettingsGlyph`,
    `TourControllerGlyph`.

JSON shape: README › "Step file".
- Chapter fields: `id`, `title`, `icon`, `essential`, `need`, `steps`.
- Step fields: `id`, `target`, `deck`, `side`, `title`, `body`, `keys`, `advance`, `advanceDeck`, `control`.
- Enum values are camelCase.
- When a field is omitted: `deck` -1, `side` `auto`, `keys` empty, `advance` `next`, `advanceDeck` -1, `target` and `control` null.

`Create` throws `InvalidDataException` naming the offending id when:
- a step id is used twice;
- a chapter has no steps;
- `controlPressed` has no `control`;
- an `advance`, `side` or `need` value is unknown.

Content: the 11 chapters and 59 steps of README › "Steps", in that order, with these chapter ids:
`screen`, `library`, `search`, `organise`, `load`, `waveform`, `tuner`, `stems`, `mixing`, `settings`, `controller`.
- Write final copy for a DJ: title at most 32 characters; body at most 160 characters and at most 2 sentences; plain words;
  no class names.
- Keycaps are written as the key reads: `Space`, `Shift+1`, `Alt+0…5`, `↑`, `F1`.
- `need: deckLoaded` is set on `waveform`, `tuner` and `stems`.

- [ ] **Step 1: Write the failing tests.**
  - Factory, on inline JSON:
    - `Parses_chapters_and_steps_in_order`;
    - `Omitted_fields_take_their_defaults`;
    - `A_missing_target_is_a_centred_step`;
    - `Rejects_a_duplicate_step_id`: the message contains the id;
    - `Rejects_controlPressed_without_a_control`;
    - `Rejects_an_unknown_advance`;
    - `Rejects_an_empty_chapter`.
  - Content, on the bundled file through the loader:
    - `The_bundled_tour_has_11_chapters_and_59_steps`;
    - `The_essential_chapters_are_screen_library_search_load_waveform_controller` (in that order);
    - `Every_control_is_a_DDJ_FLX4_control`: build the doc with `new FaceplateDocLoader().Load(new DdjFlx4Faceplate())`, as
      `MainViewModelRig.NewFaceplate` does;
    - `Card_copy_fits`;
    - `Decks_are_minus_one_zero_or_one`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TutorialScript"`. Expected: FAIL.
- [ ] **Step 3: Implement** the factory with `System.Text.Json` (`JsonDocument`; no DTO types needed), the loader, and the JSON.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): the tour script`.

### Task 9: What the tour can see: stage and Faceplate driver

**Files:**
- Create: `MainUI/Tutorial/TutorialStage.cs`, `MainUI/Tutorial/FaceplateStepDriver.cs`, `MainUI/Tutorial/FaceplateStepDriverFactory.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/TutorialStageTests.cs`, `…/Tutorial/FaceplateStepDriverTests.cs`

**Interfaces:**
- Consumes: `ITutorialStage`, `ITutorialFaceplate`, `IFaceplateStepDriverFactory` (Task 2); `IGlanceViewModel` (`IsOpen`, `Query`),
  `IDeckViewModel` (`EditOpen`), `IFaceplateGuideCoordinator` (`IsFaceplateOpen`, `Faceplate`), and `FaceplateViewModel`
  (`Select`, `SelectionChanged`, `BlinkRequested`, `ActiveRowId`, `Selected`, `SelectedDeck`).
- Produces:
  - `public sealed class TutorialStage : ITutorialStage` with
    `TutorialStage(IGlanceViewModel glance, IDeckViewModel deck1, IDeckViewModel deck2, IFaceplateGuideCoordinator faceplate, IFaceplateStepDriverFactory drivers)`.
  - `public sealed class FaceplateStepDriver : ITutorialFaceplate` with `FaceplateStepDriver(FaceplateViewModel faceplate)`.
  - `public sealed class FaceplateStepDriverFactory : IFaceplateStepDriverFactory`.

Rules:
- The stage raises `Changed` when any watched property changes: `IsOpen`, `Query`, either deck's `EditOpen`, `IsFaceplateOpen`,
  `Faceplate`. `HasSearchQuery` is `!string.IsNullOrWhiteSpace(glance.Query)`. `IsTunerOpen(deck)` reads deck 0 or 1.
- The stage builds `Faceplate` once, with `drivers.Create(...)`, the first time `faceplate.Faceplate` is non-null. It may already
  be non-null at construction.
- The driver reports `Pressed(id, deck)` on any of these (README gap 14):
  - `SelectionChanged(id, deck)` that did not come from its own `Show`, and `id` is non-null;
  - `BlinkRequested(id)`, reported with `SelectedDeck`;
  - `PropertyChanged(ActiveRowId)` to a non-null value while `Selected` is non-null, reported with `(Selected.Id, SelectedDeck)`.

- [ ] **Step 1: Write the failing tests.**
  - Driver, on a real DDJ-FLX4 doc. The press is `faceplate.Handle(new CommandReceived(new Origin(…, "deck.play", <a PLAY gesture id>, 0), …))`;
    take the gesture id from `ddj-flx4.guide.json`.
    - `Show_selects_the_control_without_reporting_a_press`;
    - `A_live_press_of_the_shown_control_is_reported`;
    - `A_live_press_of_another_control_is_reported_with_its_id_and_deck`;
    - `A_click_on_the_picture_is_reported`: `faceplate.Select("deck.cue.transport", 0)` from outside the driver.
  - Stage, on the glance and deck view models `MainViewModelRig` builds and a real `FaceplateGuideCoordinator`:
    - `Changed_fires_and_IsSearchOpen_follows_when_search_opens`;
    - `HasSearchQuery_follows_the_typed_text`;
    - `IsTunerOpen_follows_each_deck`;
    - `Faceplate_is_null_until_attached_then_built_once`: a counting driver factory.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TutorialStageTests|FullyQualifiedName~FaceplateStepDriverTests"`. Expected: FAIL.
- [ ] **Step 3: Implement.** Both have explicit constructors that subscribe.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): what the tour watches, and controller presses`.

### Task 10: The tour view model

**Files:**
- Create: `MainUI/Tutorial/TutorialViewModel.cs`, `MainUI/Tutorial/TutorialViewModelFactory.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/TutorialViewModelTests.cs`, `…/Tutorial/TutorialRig.cs`

**Interfaces:**
- Consumes: the Task 1 messages; the Task 2 tour types; `ICommandSender`, `IQueryAsker` (via `AskAsync`), `IEventSubscriber`,
  `IAppThread`, `IFrameClock`/`IFrameTickHandler`, `IMotionPreference`; the `DeckContentChanged`, `DeckPlayStateChanged`,
  `MarkerAdded` and `StartupSettled` events.
- Produces:
  - `public sealed class TutorialViewModel : ITutorialViewModel, IFrameTickHandler, IEventHandler<StartupSettled>, IEventHandler<DeckContentChanged>, IEventHandler<DeckPlayStateChanged>, IEventHandler<MarkerAdded>`, with
    `TutorialViewModel(TutorialScript script, ITutorialStage stage, ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppThread appThread, IFrameClock clock, IMotionPreference motion, IOptions<TutorialOptions> tutorial, IOptions<GuideOptions> guide, ITourMenuViewModelFactory menus)`.
    The constructor subscribes, sets `Menu = menus.Create(this)` and starts reading progress.
  - `public sealed class TutorialViewModelFactory(ITutorialScriptLoader loader, ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppThread appThread, IFrameClock clock, IMotionPreference motion, IOptions<TutorialOptions> tutorial, IOptions<GuideOptions> guide, ITourMenuViewModelFactory menus) : ITutorialViewModelFactory`.
    `Create(stage)` calls `loader.Load()` once per call.

Behaviour:
- **Progress.** Read once at construction with `GetTutorialProgress`; the result is posted to the app thread. Until it
  arrives, `Progress` is `(NotStarted, null, [])`.
- **Offer.** On `StartupSettled`, once progress is known: when `OfferOnFirstRun` is on and the status is NotStarted, call
  `Menu.Open(Welcome)`, once.
- **Essential run.** Essential chapters in script order, skipping done ones.
  - It starts at the saved step when the status is InProgress and that step is in an essential chapter not yet done.
  - Otherwise it starts at the first essential chapter not done; when all are done, at the first essential chapter.
  - An unknown saved step counts as no saved step.
- **Chapter run** (`StartChapter`): only that chapter. At its end: mark it done, hide, `OpenMenu()`.
- **Needs.** A `DeckLoaded` need with Deck 1 empty runs step `load.pick` first. "Empty" is the last `DeckContentChanged` for
  deck 0 having `!IsLoaded || Track is null`.
- **Next** on a chapter's last step adds the chapter to `DoneChapters`, then goes on to the next essential chapter (essential
  run) or stops (chapter run). The essential run ending saves Finished, hides, and opens the menu as Finished.
- **Back** stops at the chapter's first step.
- **Pause** hides and keeps the step. Every change of step, and every pause, sends `SaveTutorialProgress` with
  `Origin(InterfaceIds.MainUI, "tour", "step")`.
- **Try steps.** The step succeeds on its signal: `IsSucceeded = true`, and a deadline of `clock.Now + TryStepAdvanceDelayMs`.
  `OnFrame` (subscribed at order 150) calls `Next()` once the deadline has passed. The signals:
  - `SearchOpened` / `SearchTyped` / `SearchClosed`, `TunerOpened` / `TunerClosed`, `FaceplateOpened` / `FaceplateClosed`:
    evaluated on `stage.Changed`. For a tuner, `AdvanceDeck -1` means either deck.
  - `DeckLoaded`: a `DeckContentChanged` for the deck, with `IsLoaded` and a `Track.FilePath` different from the one the deck
    held when the step began.
  - `DeckPlaying`: `DeckPlayStateChanged` with `Phase == PlayPhase.Playing`.
  - `MarkerAdded`: the deck matches.
  - `ControlPressed`: `stage.Faceplate.Pressed(id, deck)`, where `id == ControlId` and the deck matches (`AdvanceDeck -1` = any).
- **Faceplate.** A step with `ControlId` calls `stage.Faceplate?.Show(ControlId, TargetDeck)` when it starts.
- **Mode.** `Bare` while `stage.IsFaceplateOpen`; otherwise `Try` when `IsTry`, else `Read`.
- **Keys** (`HandleKey`):
  - F1: `Pause()` when showing, else `OpenMenu()`; returns true.
  - Not showing: any other key returns false.
  - Read or Bare step that is not a try: Enter → `Next`, Back → `Back`, Escape → `Pause`; each returns true.
  - Try steps: every key except F1 returns false.
- `TargetMissing()` skips to the next step. On a chapter's last step it ends the chapter, as `Next` does.
- `IsMotionReduced = motion.Reduced`; `PulsePeriod = TimeSpan.FromMilliseconds(guide.PulsePeriodMs)`.

- [ ] **Step 1: Write the failing tests.** `TutorialRig` holds:
  - a small inline script with chapters `a` (essential, 2 read steps), `b` (essential, try step `load.pick` deckLoaded 0,
    then read step `b.read`), `c` (optional, need deckLoaded, one read step) and `d` (essential, controlPressed `deck.play` 0);
  - a fake stage and a fake faceplate;
  - a recording sender and a fake asker returning a chosen `TutorialProgress`;
  - `ManualFrameClock`, `ImmediateAppThread`, a fake motion preference and a recording menu factory.

  Tests (assert the exact values named):
  - `Startup_offers_the_welcome_when_nothing_is_saved`: `Menu.Open(Welcome)` once.
  - `Startup_offers_nothing_when_declined_finished_or_in_progress` (theory); `Startup_offers_nothing_when_the_option_is_off`.
  - `Start_shows_the_first_essential_step_and_saves_in_progress`: `CurrentStep.Id == "a.1"`; the saved progress is `(InProgress, "a.1", [])`.
  - `Next_through_a_chapter_marks_it_done`: after `a.2`, `DoneChapters == ["a"]` and the current step is `load.pick`.
  - `Back_stops_at_the_chapters_first_step`; `Pause_hides_and_keeps_the_step`.
  - `Resume_starts_at_the_saved_step`; `An_unknown_saved_step_resumes_at_the_first_essential_chapter_not_done`.
  - `A_try_step_waits_then_moves_on_after_the_delay`: after a load, `IsSucceeded`. At +699 ms it is still `load.pick`; at
    +701 ms it is `b.read`.
  - `A_load_on_the_other_deck_does_not_count`; `The_track_already_loaded_does_not_count`.
  - `A_controller_step_shows_its_control_and_finishes_on_its_press`: `Show("deck.play", 0)`. A press of `deck.jog` does not
    count; a press of `deck.play` does.
  - `A_chapter_needing_a_loaded_deck_starts_with_load_pick_when_deck_1_is_empty`.
  - `TargetMissing_skips_the_step`; `TargetMissing_on_a_chapters_last_step_ends_it`.
  - `Finishing_the_essentials_saves_finished_and_opens_the_menu_finished`.
  - `Read_step_keys_drive_the_tour`; `Try_step_keys_pass_through_except_F1`; `F1_when_hidden_opens_the_menu`.
  - `Decline_saves_declined`; `Motion_and_pulse_come_from_preference_and_options`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TutorialViewModelTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** to the rules above. Keep step lookup by index into a flat list built from the script once.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): the tour view model`.

### Task 11: The tour menu view model

**Files:**
- Create: `MainUI/Tutorial/TourMenuViewModel.cs`, `MainUI/Tutorial/TourMenuViewModelFactory.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/TourMenuViewModelTests.cs`

**Interfaces:**
- Consumes: `ITutorialRunner`, `ITourMenuViewModel`, `TourChapterRow`, `TourChapterState`, `TourMenuMood` (Task 2); `ModalButtons`,
  `ModalTone`, `ModalWidth`, `ModalScrimClick`.
- Produces:
  - `public sealed class TourMenuViewModel(ITutorialRunner runner) : ITourMenuViewModel`
  - `public sealed class TourMenuViewModelFactory : ITourMenuViewModelFactory`

Copy and buttons. Every mood has Tone `Accent`, Width `Regular`, ScrimClick `Dismisses`, `CapturesText` false and KeyHint
`"↑ ↓ pick · Enter plays · Esc closes"`.

| Mood | Eyebrow | Title | Buttons (Dismiss, Back, Primary) |
|---|---|---|---|
| Welcome | WELCOME | Take the tour? | Not now, null, Start the tour |
| Menu | TOUR | The tour | Close, null, Resume or Start the tour |
| Finished | TOUR | You're set | Close, null, null |

- Subtitles:
  - Welcome: "About 5 minutes: Sholto points, you try."
  - Menu: "Pick up where you stopped, or choose a chapter." when InProgress, else "Choose a chapter, or start from the top."
  - Finished: "The essentials are done. The rest are here whenever you want them."
- Primary reads "Resume" when `Progress.Status == InProgress`. `CanConfirm` is false when there is no Primary.
- Dismiss in Welcome calls `runner.Decline()`. In every mood it closes.
- Confirm calls `runner.StartEssentials()` and closes. `Play(i)` calls `runner.StartChapter(Chapters[i].ChapterId)` and closes.
- `Open(mood)` rebuilds `Chapters` from `runner.Script` and `runner.Progress`:
  - Done when the chapter is in `DoneChapters`;
  - Current when `StepId` belongs to it;
  - otherwise NotStarted.

  It also sets `HighlightedIndex = -1` and raises `PropertyChanged` for every changed property.
- `HandleKey`:
  - Down/Up move `HighlightedIndex` within `[0, n-1]` (Down from -1 goes to 0) and return true.
  - Enter with `HighlightedIndex >= 0` plays that row and returns true.
  - Anything else returns false, so the router turns Enter into Confirm and Esc into Dismiss.

- [ ] **Step 1: Write the failing tests:**
  - `Welcome_reads_take_the_tour_with_start_and_not_now`;
  - `Not_now_declines_and_closes`;
  - `Primary_starts_the_essentials_and_closes`;
  - `Menu_primary_reads_resume_when_in_progress`;
  - `Rows_show_done_current_and_not_started`;
  - `Essential_rows_are_marked`;
  - `Arrows_then_Enter_play_that_chapter`;
  - `Enter_with_no_row_is_left_to_the_router`: `HandleKey(Enter)` returns false;
  - `Finished_has_no_primary`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TourMenuViewModelTests"`. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): the tour menu`.

---

## Wave 2: views, targets and composition

**Gate:** wave 1 is merged into `feat/first-run-tutorial`.

### Task 12: The guide layer, the menu view and the tour icons

**Files:**
- Create: `MainUI/Views/GuideLayer.axaml`, `GuideLayer.axaml.cs`, `MainUI/Views/TourMenuOverlay.axaml`, `TourMenuOverlay.axaml.cs`, `MainUI/Themes/TourIcons.axaml`
- Modify: `MainUI/App.axaml`: add `<ResourceInclude Source="avares://Sholto.Interface.MainUI/Themes/TourIcons.axaml"/>` after `StemStatusIcons`
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/GuideLayerTests.cs`, `…/Tutorial/TourMenuOverlayTests.cs`, `…/Tutorial/TourIconsTests.cs`

**Interfaces:**
- Consumes: `ITutorialViewModel` (as DataContext), `ITourMenuViewModel`, `GuideSpotlight` (Task 7), `GuideTargetLocator` and
  `CalloutPlacement` (Task 5), and the brush keys from Task 6.
- Produces:
  - `GuideLayer` (a UserControl whose DataContext is the tour view model). Task 15 declares it.
  - `TourMenuOverlay` (a ModalShell body; DataContext is `ITourMenuViewModel`).
  - Icon resources: the 11 chapter keys from Task 8, plus `TourDoneGlyph`, `TourCurrentGlyph`, `TourNotStartedGlyph`,
    `TourEssentialGlyph` and `TourTryGlyph`, each a `StreamGeometry` on a 24×24 grid.

**GuideLayer:**
- XAML: a `Panel` holding `<guide:GuideSpotlight PointerBrush="{DynamicResource SholtoGuidePointer}" SpotlightBrush="{DynamicResource SholtoGuideSpotlight}" Mode="{Binding Mode}" IsMotionReduced="{Binding IsMotionReduced}" PulsePeriod="{Binding PulsePeriod}"/>`
  and a `Canvas` holding the card `Border x:Name="Card"`.
- The card, top to bottom:
  - chapter icon and the eyebrow (chapter title upper-cased, then `· n/m`);
  - title (15, SemiBold, TextBright);
  - body (13, TextMuted, wrapping);
  - keycaps (Border with SholtoBorder 1 DIP, SholtoBgDeep, 12 pt);
  - progress dots (current in SholtoGuidePointer, done in TextMuted, rest hollow);
  - buttons: Back, then Next on read steps or Skip on try steps, and × top-right.
- On a try step that has not yet succeeded, show a "Your turn" row with `TourTryGlyph`. On success, show a check in `SholtoStatusOk`.
- The card is SurfaceRaised with a 1 DIP `SholtoGuidePointer` border, corner radius 10 and `MaxWidth=340`.
  `AutomationProperties.Name` is bound to the step title.
- Code-behind holds a forced-initialiser `IGuideTargetLocator` and `ICalloutPlacement`. `Remeasure()` runs when `CurrentStep`
  changes, on the TopLevel's `LayoutUpdated` and when the card's size changes:
  - Step null: hide the card and clear the spotlight.
  - `TargetId` null: `Centre` placement, no target, no pointer.
  - Otherwise `Locate(TopLevel, this, TargetId, TargetDeck)`. Null calls `TargetMissing()` once for that step. A rect goes
    through `Place(rect, card.DesiredSize, Bounds.Size, step.Side)`; then set `Canvas.Left/Top` on the card and the spotlight's
    `Target`, `PointerFrom` and `PointerTo`. Write a value only when it changed, so layout settles.
- In Bare mode the card docks bottom-left of the layer (24 DIP margins) and the spotlight draws nothing.

**TourMenuOverlay:** one row per chapter, the highlighted row styled like the Settings list. Each row shows:
- the chapter icon and the title;
- an `TourEssentialGlyph` dot for essential chapters;
- a status glyph per state (Done check in SholtoStatusOk, Current ring-with-dot in SholtoGuidePointer, NotStarted hollow ring in TextMuted);
- the step count, muted.

A click on a row calls `Play(index)`.

- [ ] **Step 1: Write the failing tests** (headless window 1000×700 with a `Canvas` of GuideTarget-marked Borders and a
  `GuideLayer` on top; a fake `ITutorialViewModel`).
  - `Shows_nothing_without_a_step`.
  - `Places_the_card_beside_the_target_and_sets_the_spotlight`: the spotlight's `Target` equals the Border's rect, and the card
    is at `Place`'s top-left.
  - `Ring_follows_the_target_after_a_layout_change`: move the Border with `Canvas.SetLeft`; after layout the spotlight's
    `Target` has moved.
  - `A_target_that_disappears_skips_the_step`: `IsVisible=false` → the fake records exactly one `TargetMissing`.
  - `A_centred_step_has_a_centred_card_and_no_target`.
  - `Try_steps_show_skip_and_your_turn_read_steps_show_next`.
  - `TourMenuOverlay_shows_one_status_glyph_per_row`; `Clicking_a_row_plays_it`.
  - `Every_chapter_icon_in_the_bundled_tour_is_a_geometry_resource`.
  - Save `TestResults/tour/layer-read.png`, `layer-try.png` and `menu.png`, and look at them.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~GuideLayerTests|FullyQualifiedName~TourMenuOverlayTests|FullyQualifiedName~TourIconsTests"`. Expected: FAIL.
- [ ] **Step 3: Implement.** Use only `DynamicResource` brushes; no colour literals.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): guide layer, tour menu view and icons`.

### Task 13: Guide targets in the deck, search and Track List views

**Files:**
- Modify: `MainUI/Views/DeckView.axaml`, `MainUI/Views/SearchOverlay.axaml`, `MainUI/Views/TrackListHeader.axaml`, `MainUI/Views/TrackListEmpty.axaml`
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/ViewTargetsTests.cs`

**Interfaces:**
- Consumes: `GuideTarget` (Task 2), via `xmlns:guide="using:Sholto.Interface.MainUI.Controls.Guide"`.
- Produces these `guide:GuideTarget.Id` values (attributes only; no layout change):

| View | Element | Id |
|---|---|---|
| DeckView | root | `deck` |
| DeckView | title / artist block | `deck.title` |
| DeckView | Camelot key chip | `deck.key` |
| DeckView | `DiscRing` | `deck.disc` |
| DeckView | main BPM chip (`OnBpmPressed`) | `deck.bpm` |
| DeckView | stem chips panel | `deck.stems` |
| DeckView | stems status chip | `deck.stemStatus` |
| DeckView | held-effect icons panel | `deck.effects` |
| DeckView | `Waveform` | `deck.waveform` |
| DeckView | `Minimap` | `deck.minimap` |
| DeckView | `TuneEditor` | `deck.tuner` |
| SearchOverlay | query box container | `search.query` |
| SearchOverlay | results list | `search.results` |
| SearchOverlay | deck slots header | `search.slots` |
| SearchOverlay | side list | `search.rail` |
| TrackListHeader | `SaveAsCrateButton` | `library.saveAsCrate` |
| TrackListEmpty | root | `library.list` |

`library.list` also goes on the `TrackList` ListBox in Task 15. Only one of the two is visible at a time, and the locator
takes the visible one.

- [ ] **Step 1: Write the failing test.** `Each_view_carries_its_guide_targets` parses each `.axaml` (find the repo root the way
  `tests/Sholto.Architecture.Tests/SourceFiles.cs` does), collects every `GuideTarget.Id` attribute value, and asserts the set
  per file equals the table.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~ViewTargetsTests"`. Expected: FAIL.
- [ ] **Step 3: Add the attributes.**
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): guide targets on the decks, search and Track List`.

### Task 14: Composition: options, store registration, factory, main view model

**Files:**
- Modify: `src/Sholto.Host/SholtoOptions.cs`: `public IOptions<GuideOptions> Guide { get; }` and `public IOptions<TutorialOptions> Tutorial { get; }`,
  both `Options.Create(new …())`.
- Modify: `src/Sholto.Host/AppStackFactory.cs`, beside the hint counter registration: build
  `new TutorialProgressStore(stack.LibraryDatabase, new TutorialProgressCodec(), logs)` and `bus.Register` it for
  `SaveTutorialProgress` and `GetTutorialProgress, Task<TutorialProgress>`.
- Modify: `tools/Sholto.Interface.MainUI.Harness/Program.cs`, after `var bus = new DataBus(…)`: register one `new MemoryTutorialProgressStore()` for both.
- Modify: `MainUI/ViewModels/MainViewModelFactory.cs`:
  - add an optional trailing parameter `ITutorialViewModelFactory? tutorial = null`;
  - in `Create()`, hoist `new FaceplateGuideCoordinator(_faceplateDock)` into a local;
  - set `Tutorial = _tutorial?.Create(new TutorialStage(_glance, _deck1, _deck2, faceplate, new FaceplateStepDriverFactory()))`
    in the object initialiser beside `SearchColumns`.
- Modify: `MainUI/ViewModels/MainViewModel.cs`:
  - `public ITutorialViewModel? Tutorial { get; init; }`;
  - `Modals` appends `Tutorial.Menu` last when `Tutorial` is set;
  - `public bool IsGuideBlocked`: any modal in `Modals` is open. Since PR #11 that list also holds the output picker, tag
    editor, crate picker and track actions. The Faceplate is not a modal and does not block;
  - `public bool ShowGuide => Tutorial is { IsShowing: true } && !IsGuideBlocked`.

  Raise both names whenever `Tutorial.IsShowing` or any modal's `IsOpen` changes.
- Modify: `src/Sholto.Host/LiveEntities.cs` (`BuildApplication`): build a `TutorialViewModelFactory` from
  `new TutorialScriptLoader(new TutorialScriptFactory())`, the bus (sender, asker, subscriber), the app thread, the frame
  clock, `motion` (`LiveEntities.cs:117`), `options.Tutorial`, `options.Guide` and
  `new TourMenuViewModelFactory()`. Pass it as `tutorial:`.
- Modify: `tools/Sholto.Interface.MainUI.Harness/Ui/BenchAppFactory.cs`: the same, with `uiClock` and `motion` (`BenchAppFactory.cs:61,63`).
- Modify: `tests/Sholto.Interface.MainUI.Tests/TestMainViewModelFactory.cs`: an optional `ITutorialViewModelFactory? tutorial = null` passed through.
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/MainViewModelTutorialTests.cs`, `tests/Sholto.Host.Tests/TutorialOptionsRegistrationTests.cs`

**Interfaces:**
- Consumes: everything in waves 0-1.
- Produces: `MainViewModel.Tutorial`, `MainViewModel.ShowGuide` and `MainViewModel.IsGuideBlocked` (Task 15 binds and reads them),
  and `SholtoOptions.Guide` / `SholtoOptions.Tutorial`.

- [ ] **Step 1: Write the failing tests:**
  - `Without_a_tutorial_factory_Tutorial_is_null_and_Modals_is_unchanged`;
  - `The_tour_menu_is_the_last_modal`;
  - `ShowGuide_follows_the_tour`: a fake tour's `IsShowing` → `ShowGuide`, with `PropertyChanged` raised;
  - `ShowGuide_is_false_while_a_modal_is_open`: opening Settings makes it false and closing makes it true again;
  - `The_faceplate_does_not_block_the_guide`;
  - `Guide_and_tutorial_options_are_registered_with_their_defaults` (Host tests).
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~MainViewModelTutorialTests"` and
  `dotnet test tests/Sholto.Host.Tests --filter "FullyQualifiedName~TutorialOptionsRegistrationTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** as listed under Files.
- [ ] **Step 4: Run the same two filters.** Expected: PASS. Also build `tools/Sholto.Interface.MainUI.Harness` (a build, not a test run).
- [ ] **Step 5: Commit** `feat(tour): wire the tour into the app and the harness`.

---

## Wave 3: the window and the harness

### Task 15: MainWindow: targets, layer, menu, F1

**Files:**
- Modify: `MainUI/Views/MainWindow.axaml`, `MainUI/Views/MainWindow.axaml.cs`
- Test: `tests/Sholto.Interface.MainUI.Tests/Tutorial/TourWindowRig.cs`, `…/Tutorial/TourWindowTests.cs`, `…/Tutorial/TutorialTargetsTests.cs`

**Interfaces:**
- Consumes: `GuideLayer`, `TourMenuOverlay` (Task 12); `MainViewModel.Tutorial/ShowGuide/IsGuideBlocked` (Task 14);
  `ITutorialViewModel.HandleKey/OpenMenu`.
- Produces: the finished window.

`MainWindow.axaml`:
- Add `xmlns:guide`.
- Add `guide:GuideTarget.Id` to these elements:

| Element | Id |
|---|---|
| status (health) dot | `topbar.health` |
| resources dot | `topbar.resources` |
| dropout bolt | `topbar.dropouts` |
| `RecordMixButton` | `topbar.record` |
| `FaceplateButton` | `topbar.faceplate` |
| the "Settings" `MenuItem` | `topbar.settings` |
| `ColumnHeaders` | `library.headers` |
| ANALYZED header cell | `library.col.analysed` |
| tags header cell | `library.col.tags` |
| KEY header cell | `library.col.key` |
| RATING header cell | `library.col.rating` |
| `TrackList` | `library.list` |
| `SyncStrip` | `sync.strip` |
| phase meter | `sync.phase` |
| magnet chain | `sync.magnet` |
| vocal clash badge | `sync.clash` |

- Set `guide:GuideTarget.Deck="0"` on the first `DeckView` and `"1"` on the second.
- Add `<MenuItem Header="Tour…" InputGesture="F1" Click="OnTourClick"/>` as the Settings menu's first item.
- Add `<modal:ModalShell Modal="{Binding Tutorial.Menu}"><modal:ModalShell.Body><v:TourMenuOverlay/></modal:ModalShell.Body></modal:ModalShell>`
  after the OutputPicker shell (`MainWindow.axaml:780-782`).
- Add the **last child of the root Grid**, after the toast: `<Panel x:Name="GuideHost" IsVisible="{Binding ShowGuide}">`
  containing `<v:GuideLayer DataContext="{Binding Tutorial}" IsVisible="{Binding #GuideHost.IsVisible}"/>`. This is the
  hidden-parent rule in the comment above `FaceplateHost` (`MainWindow.axaml:741-743`).

`MainWindow.axaml.cs`:
- In `OnGlobalKeyDown`, directly after the F11 block and before the `foreach (var modal in vm.Modals)` loop (`MainWindow.axaml.cs:129`):
  `if (vm.Tutorial is { } tour && !vm.IsGuideBlocked && tour.HandleKey(e.Key, e.KeyModifiers)) { e.Handled = true; return; }`
- `OnTourClick` calls `vm.Tutorial?.OpenMenu()`.

- [ ] **Step 1: Write the failing tests.** `TourWindowRig` builds a `MainWindow` the way `TrackListDragRig` does, with
  `TestMainViewModelFactory(tutorial: …)` and a real `TutorialViewModelFactory` over the bundled script and a memory store.
  - `F1_opens_the_tour_menu`;
  - `Enter_on_a_read_step_goes_to_the_tour`;
  - `Enter_goes_to_an_open_modal_not_the_tour`: Settings open + a read step showing → Enter reaches Settings and the step does not change;
  - `The_guide_host_is_the_last_child_of_the_root_grid`;
  - `Every_step_of_the_screen_chapter_finds_its_target`: start `screen`; none of its 4 steps calls `TargetMissing`;
  - `TutorialTargetsTests.Every_tour_target_is_set_in_a_view`: every non-null `TargetId` in the bundled script appears as a
    `GuideTarget.Id` in some `MainUI/Views/*.axaml`.
- [ ] **Step 2: Run** `dotnet test tests/Sholto.Interface.MainUI.Tests --filter "FullyQualifiedName~TourWindowTests|FullyQualifiedName~TutorialTargetsTests"`. Expected: FAIL.
- [ ] **Step 3: Implement** as above.
- [ ] **Step 4: Run the same filter.** Expected: PASS.
- [ ] **Step 5: Commit** `feat(tour): the tour in the main window, F1 and Settings ▸ Tour…`.

### Task 16: Harness: drive the tour and list its proof shots

**Files:**
- Modify: `tools/Sholto.Interface.MainUI.Harness/Ui/UiScenarioDriver.cs` (`ClickTarget`, around lines 337-492)
- Modify: `tools/Sholto.Interface.MainUI.Harness/State/UiStateSnapshot.cs`: add `TutorialStepId` (`string?`) and `TutorialShowing` (`bool`)
- Modify: `tools/Sholto.Interface.MainUI.Harness/DocScreenshots/scenarios.py`, `compose.py`

**Interfaces:**
- Consumes: `MainViewModel.Tutorial` (`StartEssentials`, `StartChapter`, `Next`, `OpenMenu`, `Menu.Open`, `CurrentStep`).
- Produces these click targets, each run on the app thread like the others. A wrong name throws
  `InvalidOperationException("unknown tour target …")`.

| Target | Does |
|---|---|
| `Tutorial:Welcome` | `Menu.Open(TourMenuMood.Welcome)` |
| `Tutorial:Menu` | `OpenMenu()` |
| `Tutorial:Start` | `StartEssentials()` |
| `Tutorial:Next` | `Next()` |
| `Tutorial:Chapter:<id>` | `StartChapter(id)` |
| `Tutorial:Step:<id>` | start the step's chapter, `Next()` until `CurrentStep.Id == id` |

New scenario `tour` in `scenarios.py`. Every shot is at 2× unless noted, built on `base()` so both decks are loaded:

| Shot | Steps before the shot | Proves (task) |
|---|---|---|
| `tour-welcome` | `Tutorial:Welcome` | menu view (12) |
| `tour-library` | `Tutorial:Step:library.headers` | read step, ring, pointer (7, 12, 15) |
| `tour-try` | `Tutorial:Step:load.pick` | try step, light dim (7, 10) |
| `tour-deck2` | `Tutorial:Step:mixing.mute` | deck 1 target found (5, 13) |
| `tour-tuner` | `Tutorial:Step:tuner.half` | target inside the tuner (13) |
| `tour-search` | `Tutorial:Step:search.fit` | target over search (13) |
| `tour-centred` | `Tutorial:Step:settings.keys` | centred card, keycaps (12) |
| `tour-controller` | controller on, `Tutorial:Step:controller.play` | Bare mode over the Faceplate (10, 12) |
| `tour-menu` | finish `screen` and `library`, then `Tutorial:Menu` | status glyphs (11, 12) |
| `tour-1x` | `Tutorial:Step:library.headers` at scale 1 | DPI: same layout at 1× (5) |

`compose.py` crops `tour-library` to the ring plus the card, with 24 px of margin, for `docs/features.md`.

- [ ] **Step 1:** Add the click targets and snapshot fields. Run `python3 tools/Sholto.Interface.MainUI.Harness/DocScreenshots/scenarios.py "$(mktemp -d)"`;
  expected: it writes `sc/tour.json` with no error.
- [ ] **Step 2: Build** `tools/Sholto.Interface.MainUI.Harness`; expected: success. (The shots are taken in Task 17.)
- [ ] **Step 3: Commit** `feat(tour): harness targets and tour proof shots`.

---

## Wave 4: docs, proof and the one full run

### Task 17: Docs, changelog, screenshots, full CI, PR

**Files:**
- Modify: `docs/features.md`:
  - a new `## The tour` section before `## Your library`, with three bullets: the offer at first start; F1 and Settings ▸ Tour…;
    chapters, pause, resume and replay. Add the cropped `tour-library` picture with a one-line caption.
  - add F1 to the Keyboard list (`docs/features.md:114-133`).
- Modify: `docs/README.md`: **Settings → Tour…** in "Top bar"; a row `| **F1** | The tour: open its menu, or pause it |` in
  "Keyboard at a glance".
- Modify: `CHANGELOG.md` › `## Unreleased` › `### New`:
  `- **A guided tour.** The first time Sholto starts it offers a short tour: an amber pointer shows each part of the screen, you try the moves, and the controller chapter lights the real buttons as you press them. Press F1, or pick Settings ▸ Tour…, to pause, resume or replay any chapter.`
- Create: `pictures/tour-*.webp` from the Task 16 shots, via `DocScreenshots/capture.sh` (cloud).

- [ ] **Step 1:** Run `capture.sh`. Look at **every** tour image:
  - each ring sits on its target;
  - each card is readable and the pointer touches neither the card text nor the target;
  - the 2× and 1× shots match;
  - the Faceplate shot has no dim.

  Fix the task's code if a shot is wrong.
- [ ] **Step 2:** Write the three doc edits and the changelog line.
- [ ] **Step 3: The one full run.** In the cloud session run `dotnet test Sholto.slnx` once and fix every failure. Expect the
  architecture tests to catch things: one type per file, namespaces, no statics, factory interfaces. CI no longer runs
  for `develop`, so confirm once by hand: `gh workflow run ci.yml --ref feat/first-run-tutorial`, then `gh run watch`.
- [ ] **Step 4:** Open the PR into `develop` (`gh pr create -R freedomfirst26/sholto --base develop`) and merge it straight
  away (`gh pr merge --merge --delete-branch`), as the repo's `CLAUDE.md` › Git conventions say. Remove the worktrees.

---

## Acceptance for the whole plan

- [ ] The full suite passes once in the cloud session and once in the by-hand CI run, including `Sholto.Architecture.Tests`.
- [ ] All 59 steps load from the bundled script, and every target is set in a view (`TutorialTargetsTests`).
- [ ] The 10 `tour-*` harness shots exist, and each one was looked at.
- [ ] `docs/features.md`, `docs/README.md` and `CHANGELOG.md` are updated in the same PR.
- [ ] `git diff --stat develop -- src/Sholto.Interface.MainUI/Controls/Modal` is empty.
