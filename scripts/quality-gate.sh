#!/usr/bin/env bash
# Phase 0 quality gate. Run by Claude Code hooks (Stop, TaskCompleted) and by hand.
#   1. data validates against schemas    2. build with warnings-as-errors (incl. banned-API analyzer)
#   3. all tests pass                     4. two 100-year headless runs give the same state hash
# Exit 0 = pass. Exit 2 = fail (Claude Code feeds stderr back to the agent and blocks stopping).
# Options: --if-changed  skip if src/, tests/, data/ are unchanged since the last passing run.
set -uo pipefail
cd "$(git rev-parse --show-toplevel 2>/dev/null || dirname "$0"/..)"
[ -d "$HOME/.dotnet" ] && export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

stamp_file=".git/irguild-gate-pass"
fingerprint() {
  { git ls-files -s -- src tests data global.json Directory.Build.props IRGuild.sln
    git diff --no-ext-diff -- src tests data
    git ls-files --others --exclude-standard -- src tests data | while read -r f; do echo "$f"; cat "$f"; done
  } 2>/dev/null | sha256sum | cut -d' ' -f1
}

if [ "${1:-}" = "--if-changed" ] && [ -f "$stamp_file" ] && [ "$(cat "$stamp_file")" = "$(fingerprint)" ]; then
  exit 0
fi

fail() { echo "QUALITY GATE FAILED: $1" >&2; [ -n "${2:-}" ] && echo "$2" | tail -40 >&2; exit 2; }

if command -v python3 >/dev/null && python3 -c "import jsonschema, yaml" 2>/dev/null; then
  out=$(python3 tools/validate_data.py 2>&1) || fail "data validation (python3 tools/validate_data.py)" "$out"
else
  echo "quality-gate: skipping schema validation (pip install jsonschema pyyaml)" >&2
fi

out=$(dotnet build IRGuild.sln -c Release -v q 2>&1) || fail "build (dotnet build -c Release)" "$(echo "$out" | grep -E 'error|warn' | sort -u)"
out=$(dotnet test IRGuild.sln -c Release --no-build -v q 2>&1) || fail "tests (dotnet test)" "$out"

cli=(dotnet run --project src/IRGuild.Sim.Cli -c Release --no-build -- run --seed 42 --years 100 --quiet)
h1=$("${cli[@]}" | grep '^hash=') || fail "headless run crashed" "$h1"
h2=$("${cli[@]}" | grep '^hash=')
[ "$h1" = "$h2" ] || fail "determinism: two runs with seed 42 differ ($h1 vs $h2)"

fingerprint > "$stamp_file" 2>/dev/null || true
echo "quality gate passed ($h1)"
