#!/usr/bin/env bash
# Pushes tags v1.0.0..v2.2.0 oldest first. Each tag runs release.yml, which
# creates the GitHub Release from notes/<tag>.md; only the tag matching the
# app version gets a built MD102Control.exe.
set -euo pipefail
for v in 1.0.0 1.0.1 1.1.0 1.2.0 1.2.1 1.3.0 2.0.0 2.0.1 2.0.2 2.0.3 2.1.0 2.2.0; do
  git rev-parse -q --verify "refs/tags/v$v" >/dev/null || git tag -a "v$v" -m "MD102 Control $v"
  git push origin "v$v"
  sleep 20   # keep releases in order
done
