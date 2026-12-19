# BLOCKED

Branch deletion was refused in the cloud session. Still to delete (both fully merged into
`feat/first-run-tutorial` via PR #19, so they are safe to delete):

- `claude/first-run-tutorial-wave-0-rnqlqh` (f4fc6c3, an ancestor of the test-suite branch)
- `claude/first-run-tutorial-test-suite-hll0k8` (40bb301)

Tried: `git push origin --delete <branch>` (the proxy hangs up: "the remote end hung up
unexpectedly") and `gh api -X DELETE repos/freedomfirst26/sholto/git/refs/heads/<branch>`
(HTTP 403 "Write access to this GitHub API path is not permitted through this proxy").

Desktop: `git push origin --delete claude/first-run-tutorial-wave-0-rnqlqh claude/first-run-tutorial-test-suite-hll0k8`

Everything else is done: PR #19 merged into `feat/first-run-tutorial`, then `develop` merged into it
(clean, no conflicts; 3080 passed / 0 failed / 1 skipped) and pushed as 5b32b50.
This file lives only on `claude/tutorial-wave-0-merge-ja1v5l`, not on the feature branch.
