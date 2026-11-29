#!/usr/bin/env bash
# Creates GitHub Releases v1.0.0..v2.2.0 from notes/vX.Y.Z.md (oldest first, so
# v2.2.0 ends up "Latest"). Publishing a release triggers release.yml, which
# builds and attaches MD102Control.exe. Only the newest release is built; older
# tags point at the first public commit because earlier history wasn't in git.
set -euo pipefail
REPO="${1:-anuranborah99-ui/md102_control}"
VERSIONS=(1.0.0 1.0.1 1.1.0 1.2.0 1.2.1 1.3.0 2.0.0 2.0.1 2.0.2 2.0.3 2.1.0 2.2.0)
LATEST=2.2.0
for v in "${VERSIONS[@]}"; do
  t="v$v"; f="notes/$t.md"
  title="MD102 Control $v - $(python3 -c "import json,sys;print(next(r['title'] for r in json.load(open('notes/releases.json')) if r['v']=='$v'))")"
  if [ "$v" != "$LATEST" ]; then
    { cat "$f"; printf '\n---\n_Historical release: this tag points at the first public commit (the current source). Build the latest version for real use._\n'; } > /tmp/n.md
    extra=(--latest=false)
  else cp "$f" /tmp/n.md; extra=(--latest); fi
  gh release view "$t" -R "$REPO" >/dev/null 2>&1 && { echo "skip $t"; continue; }
  gh release create "$t" -R "$REPO" --target main --title "$title" --notes-file /tmp/n.md "${extra[@]}"
done
