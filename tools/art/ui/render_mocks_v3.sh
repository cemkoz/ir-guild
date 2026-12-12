set -e
# Render the three v3 mocks (3840x2160 via deviceScaleFactor 2).
HERE="$(cd "$(dirname "$0")" && pwd)"; R="$HERE/../../../client/assets/ui"; RJ="$HERE/../render.js"
python3 "$HERE/mock_v3.py"
for m in build_list build_list_scrolled commodity firm_works; do node "$RJ" --sheet "$R/_mock_v3_$m.png" "$R/_mock_v3_$m.html" 1920; done
