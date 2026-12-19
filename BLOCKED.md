# BLOCKED

- Deleting branches `claude/windows-comeback-restore-d4zyek` and `claude/windows-comeback-test-suite-fy48p0`
  failed: `gh api -X DELETE repos/freedomfirst26/sholto/git/refs/heads/<branch>` returned HTTP 403
  "Write access to this GitHub API path is not permitted through this proxy." Both are fully merged into
  `develop` (PR #18, merge commit 28aa55d), so they can be deleted from the desktop:
  `git push origin --delete claude/windows-comeback-restore-d4zyek claude/windows-comeback-test-suite-fy48p0`.

Everything else is done: origin/develop merged in cleanly (docs only, so the suite was not re-run;
d7d3ae44 was green, 3074 passed, 1 skipped), PR #18 opened and merged into develop.
