# AI difficulty — how far ahead are the houses? (2026-12-13)

`irguild-playtest houses 12 80 OUT default DIFFICULTY` — 4 houses, 12 seeds, 1770–1849. The player's seat is played by a
playtest bot: **novice** (`balanced:random`: random affordable plans, a weak new player), **cautious** (`cautious:utility`: reviews
quarterly, 30% hurdle, keeps 40% in cash) or **balanced** (`balanced:utility`: a careful, systematic player).
"Richest house / player" is what the Rivals tab shows: the top house's net worth over the player's.

| Richest house / player, 1780 | Easy | Normal | Hard |
|---|---|---|---|
| novice bot | 2.4 | 5.5 | 5.2 |
| cautious bot | 0.68 | 1.65 | 2.02 |
| balanced bot | 0.46 | 1.07 | 1.57 |

By 1800 the bots have caught up or passed the leader at every level; by 1849 a balanced bot is 2.5× the richest house and
5–17× the median house. So under Normal a competent player is level with the strongest rival in the first decade and ahead after;
a player still learning (the novice bot) trails the leader by 2–5× early. Easy halves that.

**Rerun after merging the wage index (ADR-017), metal chains (ADR-018) and marginal agency cost** (8 seeds, 1770–1849):

| Richest house / player | Normal 1780 | Normal 1800 | Normal 1849 | Hard 1780 | Hard 1800 | Hard 1849 |
|---|---|---|---|---|---|---|
| novice bot | 23 | 9.2 | 5.5 | 17 | 3.4 | 7.0 |
| cautious bot | 2.3 | 1.3 | 0.70 | 2.3 | 1.0 | 0.57 |
| balanced bot | 1.5 | 1.4 | 0.91 | 1.7 | 0.70 | 0.57 |

Under Normal the balanced bot ends ahead of the median house in 7/8 seeds. The novice gap widened because the random bot does
worse under the real-wage index, not because houses got stronger (house ratios against careful bots barely moved).

## Why the AIs looked "way better" before
- Opening capital: houses had £3,000–5,000 against the merchant's £2,500. Now 0.5× (Easy), 0.8× (Normal), 1.0× (Hard).
- Diligence: every house checked every town, works and trade route each quarter (trade monthly) and always took one of its three
  best projects. Easy: once a year, any of its top six; Normal: three times a year; Hard: monthly, always the best.
- Before PR 88 one Liverpool trader compounded to £1.3M; PR 88 capped venture scale and priced agency and insurance.
- Corvell (Birmingham iron) ran the Newcastle–London coal trade; houses now build only in their home towns.
- No information or cost advantage was found: same prices, quotes, fees, wages, span-of-control and insurance as the player.

## Detail

### easy
```
balanced: richest house / player in 1780: median 0.46
balanced: richest house / player in 1800: median 0.97
balanced: richest house / player in 1849: median 0.37
balanced: player / median house net worth at the end: median 14.34, player ahead of the median house in 12/12 seeds
cautious: richest house / player in 1780: median 0.68
cautious: richest house / player in 1800: median 0.84
cautious: richest house / player in 1849: median 0.41
cautious: player / median house net worth at the end: median 5.55, player ahead of the median house in 12/12 seeds
league: richest house / player in 1780: median 0.47
league: richest house / player in 1800: median 0.08
league: richest house / player in 1849: median 0.56
league: player / median house net worth at the end: median 10.43, player ahead of the median house in 10/12 seeds
novice: richest house / player in 1780: median 2.40
novice: richest house / player in 1800: median 2.44
novice: richest house / player in 1849: median 0.50
novice: player / median house net worth at the end: median 7.31, player ahead of the median house in 10/12 seeds
lineup   firm            alive    nw1800    nw1830      nwEnd   RoNW works routes shareEnd
balanced ai_corvell      12/12      2939      8939      20329  0.0 %     2      1    1.2 %
balanced ai_halden        9/12      3361     68705     189489  5.2 %     4      4   10.5 %
balanced ai_marrick      12/12     86241    313936     451353  3.8 %     3      3   23.5 %
balanced ai_tavener      12/12      8304     34592      58696  4.2 %     0      2    3.1 %
balanced player          12/12     89674    210600    1613169  8.9 %    21     34   70.1 %
cautious ai_corvell      12/12     39322    117192     268976  5.9 %     3      2   14.4 %
cautious ai_halden        6/12      3480      6701      46297  4.5 %     0      1    2.4 %
cautious ai_marrick      11/12     86282    339654     458034  4.3 %     4      3   24.1 %
cautious ai_tavener      12/12      8046     25019      63357  4.2 %     0      2    3.3 %
cautious player          12/12    106091    209102    1110459  8.3 %    17     28   63.1 %
handsoff ai_corvell      12/12     36351    114071     316636  6.9 %     3      2   29.2 %
handsoff ai_halden        8/12      2958     10795      28334  2.4 %     1      1    1.7 %
handsoff ai_marrick      12/12    155403    478362     654420  4.0 %     3      3   66.6 %
handsoff ai_tavener      12/12      5742     15470      27030  3.9 %     0      2    3.5 %
league   ai_corvell      12/12      2550      7909      19113  0.0 %     1      1    0.8 %
league   ai_halden        6/12      4021      9918       7976  3.1 %     0      0    0.0 %
league   ai_marrick      11/12      4117      7932      10967  0.0 %     1      1    0.5 %
league   ai_tavener      12/12      6337     33770      76671  3.1 %     0      2    2.5 %
league   bots            57/60     44340    117274     334731  4.5 %     6      8   11.6 %
league   player          10/12     74693    120075     271037  6.6 %     9     26   15.2 %
novice   ai_corvell      12/12     29742     66952     155943  5.0 %     2      2    9.2 %
novice   ai_halden        9/12      3682     15187      37328  4.6 %     2      1    2.8 %
novice   ai_marrick      10/12     56929    126955      87554  1.2 %     2      2   13.2 %
novice   ai_tavener      12/12      8378     29344      70337  4.3 %     0      2    7.3 %
novice   player          12/12     37452    156353     755670  4.1 %    34     44   67.1 %
```

### normal
```
balanced: richest house / player in 1780: median 1.07
balanced: richest house / player in 1800: median 1.24
balanced: richest house / player in 1849: median 0.38
balanced: player / median house net worth at the end: median 16.57, player ahead of the median house in 11/12 seeds
cautious: richest house / player in 1780: median 1.65
cautious: richest house / player in 1800: median 1.41
cautious: richest house / player in 1849: median 0.63
cautious: player / median house net worth at the end: median 2.68, player ahead of the median house in 11/12 seeds
league: richest house / player in 1780: median 0.98
league: richest house / player in 1800: median 0.11
league: richest house / player in 1849: median 0.45
league: player / median house net worth at the end: median 5.47, player ahead of the median house in 9/12 seeds
novice: richest house / player in 1780: median 5.48
novice: richest house / player in 1800: median 2.62
novice: richest house / player in 1849: median 0.41
novice: player / median house net worth at the end: median 8.30, player ahead of the median house in 9/12 seeds
lineup   firm            alive    nw1800    nw1830      nwEnd   RoNW works routes shareEnd
balanced ai_corvell      11/12      4681     11766      11832  1.0 %     2      2    1.3 %
balanced ai_halden       10/12      6636     12613      10578  3.7 %     3      1    0.3 %
balanced ai_marrick      12/12    108560    331993     436839  3.2 %     3      3   25.7 %
balanced ai_tavener      12/12      7668     27946      68954  4.3 %     0      3    3.2 %
balanced player          12/12     88558    185397    1542029  8.7 %    20     29   71.5 %
cautious ai_corvell      12/12     50219    148529     309625  6.0 %     4      3   12.6 %
cautious ai_halden       11/12      6496     45417      45751  2.0 %     3      3    2.3 %
cautious ai_marrick      12/12    131095    394351     564403  3.2 %     3      3   24.3 %
cautious ai_tavener      12/12     10744     35123      70445  4.5 %     0      3    3.2 %
cautious player          12/12     93957    198390    1057231  8.9 %    17     25   51.3 %
handsoff ai_corvell      12/12     43305    133184     325631  6.0 %     4      2   33.3 %
handsoff ai_halden       12/12      6214     13508      17429  1.5 %     2      1    1.6 %
handsoff ai_marrick      12/12    159390    409986     560313  3.9 %     3      3   58.8 %
handsoff ai_tavener      12/12      6469     16929      33906  3.9 %     0      3    4.0 %
league   ai_corvell      12/12      3278      5660      15520  0.0 %     1      1    0.6 %
league   ai_halden       11/12      4065     16407     219600  4.2 %     4      4    8.1 %
league   ai_marrick       7/12      3293      5110      11523  0.0 %     1      2    0.3 %
league   ai_tavener      11/12      5006     32385      84662  2.7 %     0      3    3.1 %
league   bots            51/60     52114    109399     395002  4.7 %     6      7   15.5 %
league   player           9/12     79805    165567     396072  6.6 %     9     21   16.9 %
novice   ai_corvell      10/12     41563     98593     206360  4.4 %     3      2   22.4 %
novice   ai_halden       12/12      3559     21503      26392  2.7 %     4      1    2.0 %
novice   ai_marrick       8/12     64606     49820      69741  2.4 %     3      2    4.4 %
novice   ai_tavener      12/12     14064     39914     110959  5.0 %     0      3    8.8 %
novice   player          12/12     45433    204491     898362  4.5 %    34     44   66.9 %
```

### hard
```
balanced: richest house / player in 1780: median 1.57
balanced: richest house / player in 1800: median 1.10
balanced: richest house / player in 1849: median 0.38
balanced: player / median house net worth at the end: median 5.04, player ahead of the median house in 12/12 seeds
cautious: richest house / player in 1780: median 2.02
cautious: richest house / player in 1800: median 0.60
cautious: richest house / player in 1849: median 0.25
cautious: player / median house net worth at the end: median 5.71, player ahead of the median house in 12/12 seeds
league: richest house / player in 1780: median 0.71
league: richest house / player in 1800: median 0.29
league: richest house / player in 1849: median 1.43
league: player / median house net worth at the end: median 2.58, player ahead of the median house in 7/12 seeds
novice: richest house / player in 1780: median 5.24
novice: richest house / player in 1800: median 1.18
novice: richest house / player in 1849: median 0.53
novice: player / median house net worth at the end: median 5.36, player ahead of the median house in 9/12 seeds
lineup   firm            alive    nw1800    nw1830      nwEnd   RoNW works routes shareEnd
balanced ai_corvell      12/12     43949    139098     340355  7.0 %     4      3   16.5 %
balanced ai_halden        6/12      2350      2613       3612  8.4 %     1      1    0.1 %
balanced ai_marrick       9/12     84747     30476      24236  7.6 %     3      4    1.3 %
balanced ai_tavener      12/12     15417     93026     247333  6.5 %     0      5   14.7 %
balanced player          12/12     80971    136510    1055430  7.9 %    21     30   67.0 %
cautious ai_corvell      12/12     50857    164104     348524  6.9 %     4      3   16.7 %
cautious ai_halden        6/12      1930      2125       4963  7.7 %     2      2    0.2 %
cautious ai_marrick      12/12     50958     26398      32982  6.0 %     3      5    1.5 %
cautious ai_tavener      12/12     16774     80965     213913  6.2 %     0      5   11.9 %
cautious player          12/12     94949    187537    1281271  8.6 %    17     29   66.5 %
handsoff ai_corvell      12/12     50765    164196     322991  6.2 %     4      3   40.0 %
handsoff ai_halden        6/12      4180      2785       9853 12.4 %     2      2    1.6 %
handsoff ai_marrick      12/12     84444    153826     319418  9.6 %     4      5   25.9 %
handsoff ai_tavener      12/12     17055     61216      98180  4.5 %     0      3   10.0 %
league   ai_corvell      12/12     26746     94438     195166  5.7 %     3      2    7.3 %
league   ai_halden        8/12      1378      7103      16931 11.4 %     2      2    0.7 %
league   ai_marrick       8/12      3932      6046       5306  0.0 %     0      0    0.1 %
league   ai_tavener      12/12      7792     71536     156207  4.4 %     0      5    5.9 %
league   bots            53/60     46082    100188     291833  5.1 %     6      7   12.1 %
league   player           7/12     86106    144052     402872  7.0 %     9     10   13.4 %
novice   ai_corvell      12/12     47737    153645     336047  6.9 %     3      3   23.1 %
novice   ai_halden        5/12      2180      1233       2077  3.1 %     0      0    0.0 %
novice   ai_marrick      10/12     11044     10839      17817  3.4 %     3      4    1.4 %
novice   ai_tavener      12/12     23769     64338     204086  6.2 %     0      5   17.8 %
novice   player          12/12     47275    187613     788051  5.1 %    33     47   60.9 %
```
