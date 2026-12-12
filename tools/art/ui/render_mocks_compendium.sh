set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; R="$HERE/../../../client/assets/ui"; RJ="$HERE/../render.js"
python3 "$HERE/mock_compendium.py"
for m in arts index; do node "$RJ" --sheet "$R/_mock_compendium_$m.png" "$R/_mock_compendium_$m.html" 1920; done
