"""Manchester c.1780, stylised (not traced from any historical map)."""
W, H = 2400, 1600
def P(id, cx, cy, size, terrain, state, notes, building=None, kind="plot"):
    return dict(id=id, cx=cx, cy=cy, size=size, terrain=terrain, initial_state=state, notes=notes, building=building, kind=kind)

SPEC = dict(
  W=W, H=H, seed=1780, field_angle=11,
  rivers=[
    ([(330,30),(350,280),(285,500),(335,700),(385,880),(335,1060),(385,1230),(470,1380),(440,1580)], 40),   # Irwell
    ([(1900,30),(1650,160),(1400,270),(1150,380),(900,470),(700,560),(540,610),(400,680),(345,712)], 20),    # Irk
    ([(2370,1050),(2050,1170),(1750,1240),(1450,1300),(1100,1350),(800,1400),(600,1400),(470,1385)], 24),  # Medlock
  ],
  canals=[([(640,1580),(645,1480),(655,1390),(660,1330),(660,1290)], 16)],  # Bridgewater, to Castlefield basin
  basins=[
    [(590,1240),(982,1240),(982,1280),(590,1280)],
    [(590,1160),(622,1160),(622,1240),(590,1240)],
    [(770,1160),(802,1160),(802,1240),(770,1240)],
    [(950,1160),(982,1160),(982,1240),(950,1240)],
  ],
  streets=[
    ([(700,700),(780,718),(860,745),(940,750)], 18),                                   # Long Millgate
    ([(1040,760),(1150,840),(1300,940),(1500,1010)], 26),                               # Market Street
    ([(1500,1010),(1800,1000),(2100,980),(2380,950)], 26),                              # London Road
    ([(1040,720),(1150,650),(1350,560),(1600,470),(1850,380),(2100,290),(2380,220)], 26), # Oldham Road
    ([(960,690),(990,560),(1030,300),(1080,30)], 22),                                   # Bury / Cheetham road
    ([(700,700),(770,820),(850,950),(930,1060),(1000,1120)], 26),                       # Deansgate
    ([(770,820),(600,832),(450,822),(360,806),(250,792),(100,800)], 20),                # Bridge Street -> Salford
    ([(1000,1120),(700,1125),(560,1130)], 16),                                          # Castle Street
    ([(1000,1120),(1160,1180),(1220,1350),(1250,1590)], 24),                            # Chester road
    ([(850,950),(1000,900),(1150,840)], 14),                                            # cross street
    ([(1150,840),(1190,1000),(1120,1190)], 16),                                         # Portland-ish
    ([(1500,1010),(1480,1200),(1450,1300),(1440,1590)], 16),                            # Ardwick lane
    ([(1350,560),(1440,760),(1500,1010)], 14),
    ([(1150,650),(1100,540)], 12),
    ([(120,800),(105,600),(100,330),(100,60)], 16),                                     # Salford north
    ([(120,800),(110,1000),(105,1250),(110,1580)], 16),                                 # Salford south
    ([(2100,290),(2060,600),(2100,980)], 14),
    ([(1690,1000),(1700,1220)], 12),
  ],
  places=[ [(880,692),(1050,692),(1050,800),(880,800)] ],       # Market Place
  yards=[ [(522,660),(690,660),(690,745),(522,745)] ],           # churchyard
  town=[(1050,800,820,560),(200,800,170,520),(800,1230,330,200)],
  extras=[
    # Bridgewater aqueduct over the Medlock: deck in paper, trough in water
    '<g id="aqueduct"><rect x="642" y="1376" width="36" height="46" fill="#F7F1E3" stroke="#2B2420" stroke-width="2.4"/>'
    '<rect x="652" y="1376" width="16" height="46" fill="#B7C6C4" stroke="#2F4F6F" stroke-width="1"/>'
    '<path d="M642,1388 L678,1388 M642,1398 L678,1398 M642,1408 L678,1408" stroke="#5A4E44" stroke-width=".7" fill="none"/>'
    '<path d="M652,1376 L652,1422 M668,1376 L668,1422" stroke="#2B2420" stroke-width="1.6" fill="none"/></g>'],
  # Railways for the era editions (plan_<era>_rail.svg): drawn only when the sim has a rail link here.
  # Stylised placements, not surveyed: Liverpool & Manchester (1830) to a Salford-bank terminus;
  # Manchester & Leeds into a Victoria terminus by the Irk (1844); London Road (1842) and its line east.
  park=dict(name="Philips Park", **{"from": 1846}, poly=[(1890,1262),(2110,1205),(2165,1300),(2120,1340),(1910,1345)]),
  rails=[
    dict(name="Liverpool Road", **{"from": 1830}, path=[(40,1150),(140,1122),(300,1102)],
         station=[(170,1082),(300,1082),(300,1122),(170,1122)]),
    dict(name="Victoria", **{"from": 1844}, path=[(2360,140),(2000,225),(1700,300),(1480,385),(1320,492),(1160,548),(1040,600),(975,622)],
         station=[(935,595),(1040,595),(1040,650),(935,650)]),
    dict(name="London Road", **{"from": 1842}, path=[(1700,952),(1900,935),(2100,915),(2360,880)],
         station=[(1560,930),(1720,930),(1720,975),(1560,975)]),
  ],
  compass=(2230,1400,70), scalebar=(1830,1480),
  props=[
    dict(asset="filler/cart", x=1210, y=905, s=1.1), dict(asset="filler/cart", x=760, y=772, s=1.0),
    dict(asset="filler/lamp", x=900, y=815, s=1.0), dict(asset="filler/lamp", x=1035, y=815, s=1.0),
    dict(asset="filler/lamp", x=805, y=905, s=1.0), dict(asset="filler/lamp", x=1180, y=1105, s=1.0),
    dict(asset="filler/tree", x=530, y=735, s=1.1), dict(asset="filler/tree", x=668, y=738, s=1.0),
    dict(asset="filler/tree", x=560, y=738, s=.9), dict(asset="filler/tree", x=1370, y=1180, s=1.2),
    dict(asset="filler/tree", x=330, y=1260, s=1.1), dict(asset="filler/tree", x=1400, y=335, s=1.2),
    dict(asset="filler/cart", x=700, y=1100, s=1.0), dict(asset="filler/tree", x=1560, y=690, s=1.2),
    dict(asset="filler/tree", x=1950, y=1280, s=1.2), dict(asset="filler/tree", x=2260, y=520, s=1.2),
  ],
  plots=[
    # fixtures (decorative, not buyable)
    P("fx_church",600,705,"medium","street","existing","Collegiate church, beside the Irk.", "filler/church", "fixture"),
    P("fx_market_hall",965,780,"medium","street","existing","Market Place and its hall.", "filler/market_hall", "fixture"),
    P("fx_chapel",1252,1040,"small","street","existing","Dissenters' chapel.", "filler/chapel", "fixture"),
    P("fx_terrace_a",700,1000,"medium","street","existing","Terraced cottages along Deansgate.", "filler/terrace_row", "fixture"),
    P("fx_terrace_b",1395,1130,"medium","street","existing","Terraced cottages.", "filler/terrace_row", "fixture"),
    # Irwell east bank (water-powered mills)
    P("irwell_east_1",450,545,"medium","waterside","vacant","Irwell, north of the Irk; fall for a wheel."),
    P("irwell_east_2",495,925,"large","waterside","vacant","Irwell, below Bridge Street; good head of water."),
    P("irwell_east_3",470,1050,"medium","waterside","existing","Old corn mill on the Irwell.","water_mill"),
    P("irwell_east_4",490,1185,"medium","waterside","vacant","Irwell near Castlefield."),
    # Salford bank
    P("irwell_west_1",190,430,"medium","waterside","vacant","Salford bank, meadows behind."),
    P("irwell_west_2",230,960,"medium","waterside","unavailable","Salford bank; held by the manorial estate."),
    # Irk
    P("irk_1",790,600,"medium","waterside","vacant","Irk bank; dyers and bleachers' ground."),
    P("irk_2",1230,432,"medium","waterside","vacant","Irk, upstream; little river, steady flow."),
    P("irk_3",1470,150,"medium","waterside","vacant","Irk, upper reach."),
    # Medlock
    P("medlock_1",1760,1330,"medium","waterside","vacant","Medlock south bank."),
    # Castlefield canal basin
    P("canal_1",696,1208,"small","canal","existing","Duke's warehouse on the basin.","warehouse"),
    P("canal_2",876,1208,"small","canal","vacant","Quay between the basin fingers."),
    P("canal_3",800,1340,"medium","canal","vacant","South quay of the basin."),
    P("canal_4",1062,1262,"medium","canal","existing","Canal company office at the basin head.","counting_house"),
    # Streets
    P("street_1",1280,830,"small","street","existing","Merchant's counting house, Market Street.","counting_house"),
    P("street_2",1050,1000,"medium","street","vacant","Deansgate frontage."),
    P("street_3",740,1078,"medium","street","vacant","Backland off Market Street."),
    P("street_4",1290,705,"medium","street","vacant","Oldham Road frontage."),
    P("street_5",1840,1100,"large","street","vacant","London Road, wide plot with yard."),
    P("street_6",1560,572,"small","street","unavailable","Landlord's close; not for sale."),
    # Edge of town
    P("edge_1",1900,550,"large","edge","vacant","Open ground beyond Oldham Road."),
    P("edge_2",2200,790,"medium","edge","vacant","Fields on London Road."),
    P("edge_3",720,250,"medium","edge","vacant","Fields west of the Bury road."),
    P("edge_4",1600,1450,"large","edge","vacant","South of the Medlock."),
    P("edge_5",1000,1450,"medium","edge","vacant","Chester road, beyond the Medlock."),
    P("edge_6",250,1300,"small","edge","unavailable","Salford glebe land."),
  ],
)
