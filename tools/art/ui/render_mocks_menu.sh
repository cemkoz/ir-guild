set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; R="$HERE/../../../client/assets/ui"; RJ="$HERE/../render.js"
python3 "$HERE/mock_menu.py"
for m in title newgame_house before_you_begin prospectus multiplayer splash; do node "$RJ" --sheet "$R/_mock_menu_$m.png" "$R/_mock_menu_$m.html" 1920; done
