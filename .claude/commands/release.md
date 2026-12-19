---
description: Sholto release — cut a release candidate, or promote a tested RC to main
---

Two procedures. Work out the version yourself; do not ask the user. Agents never push to `main` or tag a final release: print the promote commands for the user.

# Cut a release candidate

## 1. Gather facts (on `develop`, clean and up to date)

```bash
git fetch origin && git switch develop && git pull --ff-only
git describe --tags --abbrev=0 --exclude '*-rc*'      # last final tag
git log --oneline $(git describe --tags --abbrev=0 --exclude '*-rc*')..HEAD
git status --porcelain
sed -n '/^## Unreleased/,/^## v/p' CHANGELOG.md
```

## 2. Checks. Report every failure before doing anything else.

- **Uncommitted changes?** Stop; a release is cut from a clean tree.
- **Is `## Unreleased` empty?** Nothing to release. Stop.
- **Controller behaviour changed without the guide following?**
  ```bash
  LAST=$(git describe --tags --abbrev=0 --exclude '*-rc*')
  git diff --name-only $LAST..HEAD -- src/Sholto.Interface.Controller/Gestures/ src/Sholto.Interface.Controller.Mappings/ src/Sholto.App/
  git diff --name-only $LAST..HEAD -- src/Sholto.Interface.Faceplate.Devices/
  ```
  First list non-empty and second empty means a gesture probably changed and the in-app
  guide did not follow. Gestures are recognised in `GestureRecognizer` and turned into
  commands in `GestureCommandTranslator` (both in `src/Sholto.Interface.Controller/Gestures/`);
  device mappings live in `src/Sholto.Interface.Controller.Mappings/`. Check the gesture's arm in
  the translator, and the handlers in `src/Sholto.App` it dispatches to, against its sentence in
  `ddj-flx4.guide.json` (under `src/Sholto.Interface.Faceplate.Devices/DdjFlx4/`). The translator
  plus those handlers are the only authority on what a gesture does.
- **Does the changelog still tell the truth?** Read every line under `## Unreleased` and
  spot-check the doubtful ones against the code.
- **Does it build and test?**
  ```bash
  pkill -9 -f "[S]holto\.dll"
  dotnet build Sholto.slnx -nologo
  for p in tests/*/*.csproj; do dotnet test "$p" -nologo -nodeReuse:false; done
  ```
  Known failures that do not block a release:
  `GestureRecognizerTests.Every_declared_id_is_reachable_from_some_event` (`pad.padfx1.roll`),
  `FaceplateDocTests.Every_control_in_the_data_file_has_a_shape_in_the_layout` and
  `FaceplateDocTests.Every_gesture_the_recognizer_can_emit_has_a_description`.

## 3. Decide the version

Semver from the last final tag: breaking change or major rewrite -> major; anything under `### New` -> minor;
only Fixed/Improved/Housekeeping -> patch. State the version and the one-line reason.
Licence statements are GPL-3.0-or-later from v1.4.0; leave them alone for later releases.

## 4. Cut the branch and the RC

```bash
git switch -c release/vX.Y.Z develop
# CHANGELOG.md: rename "## Unreleased" to "## vX.Y.Z", add a fresh empty "## Unreleased" above it. Change nothing else.
git add CHANGELOG.md && git commit -m "changelog: cut vX.Y.Z"
git push -u origin release/vX.Y.Z
git tag -a vX.Y.Z-rc.1 -m "vX.Y.Z-rc.1"
git push origin vX.Y.Z-rc.1
```

`release.yml` builds `vX.Y.Z-rc.1` as a prerelease using the `## vX.Y.Z` changelog section.
Sebastian tests it on his decks. For each fix: commit on `release/vX.Y.Z`, push, tag `vX.Y.Z-rc.N+1`, push the tag, then merge the release branch into `develop` yourself: open a PR `--base develop`, wait for CI green (`gh pr checks --watch`), and `gh pr merge --merge` it. Do not wait on Sebastian for this.

# Promote a release candidate

Only after Sebastian has tested the latest RC (`vX.Y.Z-rc.N`) and approved it. The user runs these; agents print them and stop.

```bash
gh pr create --base main --head release/vX.Y.Z --title "release: vX.Y.Z" --body "Promote vX.Y.Z-rc.N"
gh pr merge release/vX.Y.Z --merge            # MERGE COMMIT, never --squash or --rebase
git fetch origin && git switch main && git pull --ff-only
git tag -a vX.Y.Z -m "vX.Y.Z"
git push origin vX.Y.Z                        # release.yml rejects a final tag not on origin/main
git diff vX.Y.Z-rc.N vX.Y.Z                   # must be empty: the final is the tested RC
git switch develop && git pull --ff-only
git merge --no-ff origin/main                 # merge back (via PR --base develop if develop is protected)
git push origin develop
git push origin --delete release/vX.Y.Z && git branch -d release/vX.Y.Z
```

Hotfix: `git switch -c hotfix/vX.Y.Z main`, fix, PR into `main` with a merge commit, tag `vX.Y.Z`, merge `main` into `develop`.

## Report format

Short. Passed checks get one line total. Spend the words on failures, the version and why, and the commands to run.
