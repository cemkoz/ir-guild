set -e
# Render the three mocks to PNG (3840x2160 via deviceScaleFactor 2) and the contact sheet.
HERE="$(cd "$(dirname "$0")" && pwd)"; R="$HERE/../../../client/assets/ui"; RJ="$HERE/../render.js"
python3 "$HERE/mock.py"
for m in hud ledger_screen city_view; do node "$RJ" --sheet "$R/_mock_$m.png" "$R/_mock_$m.html" 1920; done
node "$RJ" --sheet "$R/_sheet.png" "$R/_sheet.html" 1400
