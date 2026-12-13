#!/bin/sh
# Rebuild art + PNGs (1x/2x) for client/assets/menu. Paths are script-relative.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"; M="$HERE/../../../client/assets/menu"; RJ="$HERE/../render.js"
python3 "$HERE/gen_title.py"; python3 "$HERE/gen_cards.py"
mkdir -p "$M/png/1x" "$M/png/2x"
cd "$M"
node "$RJ" png/1x 1920 title_vignette.svg; node "$RJ" png/2x 3840 title_vignette.svg
node "$RJ" png/1x 480 start_merchant.svg start_gentry.svg; node "$RJ" png/2x 960 start_merchant.svg start_gentry.svg
node "$RJ" png/1x 360 prospectus_*.svg; node "$RJ" png/2x 720 prospectus_*.svg
