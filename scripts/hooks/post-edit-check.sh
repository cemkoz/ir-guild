#!/usr/bin/env bash
# Claude Code PostToolUse hook (Edit|Write|MultiEdit): fast, file-local checks.
#  - sim core: no engine references, no floating point (determinism; see ADR-001)
#  - data files: schema validation
input=$(cat)
file=$(echo "$input" | python3 -c 'import json,sys; d=json.load(sys.stdin); print(d.get("tool_input",{}).get("file_path",""))' 2>/dev/null)
[ -z "$file" ] && exit 0
root=$(git rev-parse --show-toplevel 2>/dev/null) || exit 0
rel=${file#"$root"/}

case "$rel" in
  src/IRGuild.Sim/*.cs)
    if grep -nE '^\s*using\s+Godot|Godot\.' "$file" >&2; then
      echo "ADR-001: src/IRGuild.Sim must not reference Godot. Put engine code in client/." >&2; exit 2
    fi
    if grep -nE '\b(float|double)\b|System\.Half\b' "$file" | grep -vE '^\s*[0-9]+:\s*//' >&2; then
      echo "ADR-001: no floating point in the sim core ($rel). Use Fixed / FixedMath, or integers (farthings, units)." >&2; exit 2
    fi
    ;;
  data/*.json|data/*.yaml|data/*.yml)
    if python3 -c "import jsonschema, yaml" 2>/dev/null; then
      out=$(cd "$root" && python3 tools/validate_data.py 2>&1) || { echo "$out" >&2; exit 2; }
    fi
    ;;
esac
exit 0
