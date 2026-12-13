"""Birmingham c.1780, stylised, lower fidelity: no big river, canal basin, many small workshops."""
from manchester import P
W, H = 2400, 1600
SPEC = dict(
  W=W, H=H, seed=1781, field_angle=-8,
  rivers=[([(1450,1590),(1560,1400),(1660,1240),(1780,1110),(2000,1030),(2380,990)], 14)],    # River Rea (a brook)
  canals=[([(60,470),(400,505),(600,575),(700,618)], 16)],                                   # Birmingham Canal, Newhall branch
  basins=[
    [(700,600),(900,600),(900,636),(700,636)],
    [(700,636),(732,636),(732,700),(700,700)],
    [(868,636),(900,636),(900,700),(868,700)],
  ],
  streets=[
    ([(1240,925),(1120,850),(1000,780),(800,762),(550,745),(250,725),(60,705)], 24),      # High Street / New Street
    ([(1260,950),(1420,1010),(1600,1100),(1850,1190),(2380,1290)], 26),                     # Digbeth
    ([(1120,850),(1180,700),(1260,540),(1330,380),(1400,40)], 22),                          # Bull Street
    ([(1000,780),(1050,600),(1030,400),(1000,40)], 20),                                     # Snow Hill
    ([(1250,950),(1120,1010),(1000,1150),(800,1400),(700,1590)], 22),                       # Edgbaston Street
    ([(1180,830),(1450,800),(1700,760),(2000,700),(2380,640)], 22),                          # Dale End
    ([(800,762),(790,950),(900,1100),(1000,1150)], 14),
    ([(1450,800),(1500,1000),(1420,1010)], 14),
    ([(1230,610),(1500,560),(1800,520),(2100,480)], 14),
    ([(550,745),(520,950),(480,1200),(470,1590)], 16),
    ([(250,725),(220,500),(200,60)], 14),
    ([(1700,760),(1760,1100)], 12),
  ],
  places=[ [(1225,880),(1345,880),(1345,965),(1225,965)] ],          # Bull Ring
  yards=[ [(1150,1030),(1310,1030),(1310,1125),(1150,1125)] ],        # St Martin's churchyard
  town=[(1180,800,760,520),(500,700,330,230)],
  compass=(2230,1400,70), scalebar=(1830,1480),
  props=[dict(asset="filler/cart", x=1180, y=900, s=1.1), dict(asset="filler/lamp", x=1215, y=972, s=1.0),
         dict(asset="filler/lamp", x=1355, y=972, s=1.0), dict(asset="filler/tree", x=1170, y=1118, s=1.1),
         dict(asset="filler/tree", x=1300, y=1120, s=1.0)],
  park=dict(name="Adderley Park", **{"from": 1856}, poly=[(140,1390),(400,1370),(420,1490),(150,1500)]),
  rails=[
    dict(name="Curzon Street", **{"from": 1838}, path=[(2360,1180),(2100,1215),(1900,1240),(1700,1245)],
         station=[(1610,1225),(1780,1225),(1780,1265),(1610,1265)]),
  ],
  plots=[
    P("fx_church",1232,1085,"medium","street","existing","St Martin's, by the Bull Ring.","filler/church","fixture"),
    P("fx_market_hall",1285,935,"small","street","existing","The Bull Ring market.","filler/market_hall","fixture"),
    P("fx_chapel",1500,640,"small","street","existing","Meeting house.","filler/chapel","fixture"),
    P("canal_1",800,668,"small","canal","existing","Wharf warehouse between the basin arms.","warehouse"),
    P("canal_2",820,540,"small","canal","vacant","North quay of the basin."),
    P("canal_3",580,690,"medium","canal","vacant","Canal bank, west of the basin."),
    P("street_1",1400,500,"small","street","vacant","Bull Street workshop plot."),
    P("street_2",1120,640,"small","street","vacant","Back of Snow Hill."),
    P("street_3",1580,900,"small","street","vacant","Dale End frontage."),
    P("street_4",1050,950,"small","street","vacant","Edgbaston Street yard."),
    P("street_5",380,640,"small","street","vacant","Workshop row, west of the basin."),
    P("street_6",1500,1190,"small","street","existing","Merchant's counting house, Digbeth.","counting_house"),
    P("street_7",640,860,"small","street","vacant","Workshop yard off New Street."),
    P("street_8",1800,840,"small","street","unavailable","Lord of the manor's land."),
    P("rea_1",1490,1300,"medium","waterside","vacant","Rea brook, a small wheel at best."),
    P("edge_1",2000,360,"medium","edge","vacant","Fields off Bull Street."),
    P("edge_2",760,1180,"medium","edge","vacant","Fields beyond Edgbaston Street."),
    P("edge_3",300,300,"medium","edge","vacant","Heath near the canal."),
  ],
)
