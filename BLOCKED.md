# BLOCKED

- **Could not delete the original rename branch** (the `claude/*` branch whose tip is a5f3147,
  "docs: rename ... to MagneticLock"). Its work landed in `develop` via PR #21 (merge commit on
  develop). `git push origin --delete` was silently ignored by the git proxy ("Everything
  up-to-date", ref still present) and `gh api -X DELETE .../git/refs/heads/...` returned
  HTTP 403 "Write access to this GitHub API path is not permitted through this proxy".
  The desktop needs to delete it: `git push origin --delete <that branch>`.
- This file lives only on this branch, after the merge into develop; develop is unaffected.
