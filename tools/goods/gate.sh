#!/usr/bin/env bash
# Balance gate for a goods-catalogue wave: runs the same suite on a data dir and writes OUT/summary.txt.
# usage: tools/goods/gate.sh DATA_DIR OUT_DIR [SEEDS] [YEARS]
# Compare a wave's data (tools/goods/wave1.py --out DIR) with main's data/game; a wave lands only if it is no worse.
set -euo pipefail
DATA=$(realpath "$1"); OUT=$2; S=${3:-8}; Y=${4:-131}
mkdir -p "$OUT"; OUT=$(realpath "$OUT")
cd "$(dirname "$0")/../.."
export PATH=$HOME/.dotnet:$PATH IRGUILD_DATA=$DATA
PT=playtest/IRGuild.Playtest/bin/Release/net8.0/irguild-playtest.dll
CLI=src/IRGuild.Sim.Cli/bin/Release/net8.0/irguild-sim.dll
[ -f "$PT" ] || dotnet build playtest/IRGuild.Playtest.sln -c Release >/dev/null
[ -f "$CLI" ] || dotnet build src/IRGuild.Sim.Cli -c Release >/dev/null

# 1. price stability, hands-off, 3 seeds x 141 years
for s in 1 2 3; do dotnet "$CLI" run --seed $s --years 141 --metrics "$OUT/m$s.csv" --data "$DATA" --quiet > "$OUT/run$s.txt" 2>&1 & done; wait
# 2. sector returns + regional gaps -> calibration scorecard
dotnet "$PT" sectors "$S" "$Y" "$OUT/sim" > /dev/null
dotnet "$PT" gaps "$S" "$Y" "$OUT/sim" > /dev/null
# 3. AI houses: survival and concentration (hands-off and against bots), 80 years
dotnet "$PT" houses "$S" 80 "$OUT/houses" > "$OUT/houses.txt"
# 4. bot smoke batch (as CI)
A=passive,greedy:utility,cautious:utility,trader:utility,industrialist:utility,integrator:utility,balanced:utility
dotnet "$PT" batch --modes solo --agents $A --seeds "$S" --years 30 --out "$OUT/solo" > /dev/null

{
  echo "== data: $DATA"
  echo "== price stability (3 seeds)"; for s in 1 2 3; do IRGUILD_DATA=$DATA python3 playtest/tools/price_stability.py "$OUT/m$s.csv" | tail -1; done
  echo "== scorecard hands-off"; python3 playtest/calibration/scorecard.py "$OUT/sim" 2>&1 | tail -15
  echo "== houses"; tail -25 "$OUT/houses.txt"
  echo "== solo batch"; python3 playtest/tools/report.py "$OUT/solo" 2>&1 | head -30
  echo "== gluts (stock / 1770 stock, median of 3 seeds, 1911)"; python3 tools/goods/gluts.py "$OUT"/m*.csv
} > "$OUT/summary.txt" 2>&1
echo "gate → $OUT/summary.txt"
