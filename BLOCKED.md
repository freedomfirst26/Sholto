# BLOCKED

- Could not delete the remote branch `docs/windows-parity-plan` (its two plan files are now on
  `develop` via PR #20).
  - `gh api -X DELETE repos/freedomfirst26/sholto/git/refs/heads/docs/windows-parity-plan`:
    HTTP 403, "Write access to this GitHub API path is not permitted through this proxy."
  - `git push origin --delete docs/windows-parity-plan`: "the remote end hung up unexpectedly"
    (the session may push only its own claude/* branch).
  - To do from the desktop: `git push origin --delete docs/windows-parity-plan`.
