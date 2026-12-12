#!/usr/bin/env bash
# Claude Code Stop / TaskCompleted hook: run the quality gate if sim code or data changed.
input=$(cat)
# Don't loop: if Claude is already continuing because of this hook, let it stop.
if echo "$input" | grep -q '"stop_hook_active": *true'; then exit 0; fi
exec "$(dirname "$0")/../quality-gate.sh" --if-changed
