"""London c.1780, a CROPPED district (not the whole city), stylised (not traced): City blocks, the Thames and Pool, a domed cathedral and a fortress precinct in plan, roads to fields in the north-east."""
from manchester import P
import extras as X
W, H = 2400, 1600
COUNTS = dict(field=4, pithead=2, riverside=6, town=12, wharf=6)
cath_svg, cath_keep = X.cathedral(600, 880, 1.0)
fort_svg, fort_keep = X.fortress(2000, 1120, 1.0)
SPEC = dict(
  W=W, H=H, seed=1784, field_angle=7, field_min_score=.9,
  notes="Cropped district of the City, c.1780. Thames along the south edge (south bank beyond the frame; London Bridge leaves the plan at the bottom). "
        "Cathedral (plan, west end left) and the fortress precinct are drawn in plan.svg only, as decorative landmarks (no plot). "
        "'pithead' plots here (edge_4, edge_5) are brick-fields / clay pits at the north-east edge, not coal pits.",
  rivers=[([(-60,1650),(400,1660),(900,1655),(1400,1650),(1900,1660),(2460,1650)], 440)],      # the Thames
  canals=[],
  basins=[ [(1385,1455),(1415,1455),(1415,1372),(1385,1372)], [(1665,1455),(1695,1455),(1695,1372),(1665,1372)] ],   # watergates / docks of the Pool
  streets=[
    ([(60,1295),(800,1290),(1500,1290),(2340,1285)], 20),                                          # Thames Street and the quays
    ([(60,1050),(400,1020),(700,995),(1000,950),(1300,900),(1600,880),(1950,860),(2380,820)], 26), # Fleet St - Cheapside - Cornhill - Whitechapel
    ([(1060,1595),(1060,1290),(1050,1100),(1040,950)], 24),                                        # London Bridge approach
    ([(1500,890),(1520,700),(1560,500),(1620,300),(1680,40)], 26),                                 # Bishopsgate - Shoreditch
    ([(800,975),(820,800),(830,600),(850,300),(870,40)], 22),                                      # Aldersgate - Goswell
    ([(400,1020),(385,1160),(380,1292)], 14),
    ([(1300,900),(1290,1100),(1280,1290)], 18),
    ([(1950,860),(1960,640),(2000,300),(2020,40)], 16),
    ([(830,520),(1100,500),(1400,450),(1560,500)], 20),                                            # Old Street
    ([(820,730),(1100,710),(1520,700)], 16),                                                       # London Wall
    ([(1560,500),(1950,520),(2380,480)], 16),                                                      # Spitalfields lanes
    ([(1600,880),(1620,1100),(1640,1290)], 14),
  ],
  places=[ [(1330,740),(1440,740),(1440,830),(1330,830)] ],                                         # Leadenhall market place
  keepouts=[[(1815,980),(2190,980),(2190,1256),(1815,1256)],   # the Tower and its moat
    cath_keep, fort_keep],
  town=[(1100,900,900,520),(1700,700,500,300),(300,1050,330,220)],
  compass=(2250,1478,60), scalebar=(1830,1500),
  ground_extras=[],
  extras=[cath_svg, fort_svg, X.claypit(1990,640,30), X.claypit(2230,380,30),
    X.ship(150,1500,0,1.2), X.ship(420,1500,4,1.1), X.ship(700,1520,-3,1.3), X.ship(930,1500,2,1.0), X.ship(1250,1520,0,1.2),
    X.ship(1480,1480,-85,1.2), X.ship(1560,1520,90,1.1), X.ship(1620,1470,-80,1.0), X.ship(1780,1500,80,1.2), X.ship(1850,1530,95,1.1), X.ship(2000,1500,0,1.2), X.ship(2200,1510,3,1.0)],
  props=[dict(asset="filler/cart", x=1250, y=870, s=1.0), dict(asset="filler/lamp", x=1320, y=848, s=1.0), dict(asset="filler/lamp", x=1450, y=848, s=1.0),
         dict(asset="filler/cart", x=1180, y=1285, s=1.0), dict(asset="filler/cart", x=1750, y=1288, s=1.0), dict(asset="filler/lamp", x=1330, y=738, s=1.0),
         dict(asset="filler/tree", x=2200, y=700, s=1.2), dict(asset="filler/tree", x=1300, y=250, s=1.2)],
  park=dict(name="Victoria Park", **{"from": 1845}, poly=[(90,660),(330,650),(340,770),(100,785)]),
  # London Dock (1805), dug behind the river front and let into the Thames by a cut: stylised, not surveyed.
  # Its quays take the later growth wharfs (ADR-026).
  docks=[dict(name="London Dock", **{"from": 1805}, poly=[(1480,1150),(1640,1150),(1640,1262),(1480,1262)],
              cut=[(1620,1255),(1680,1320),(1680,1380)], cut_w=30)],
  rails=[
    dict(name="Euston", **{"from": 1837}, path=[(1272,40),(1272,250)],
         station=[(1215,180),(1330,180),(1330,320),(1215,320)]),
    dict(name="Shoreditch", **{"from": 1840}, path=[(2360,470),(2150,450),(1950,441)],
         station=[(1850,420),(2020,420),(2020,462),(1850,462)]),
  ],
  plots=[
    P("fx_church",1460,960,"small","street","existing","A City church.","filler/church","fixture"),
    P("fx_market_hall",1385,812,"small","street","existing","Leadenhall market hall.","filler/market_hall","fixture"),
    P("fx_chapel",870,1230,"small","street","existing","Dissenters' chapel.","filler/chapel","fixture"),
    P("fx_terrace_a",1800,620,"medium","street","existing","Spitalfields weavers' houses.","filler/terrace_row","fixture"),
    # wharves: the legal quays of the Pool
    P("quay_1",1200,1392,"small","canal","existing","Customs-quay warehouse.","warehouse"),
    P("quay_2",1320,1392,"small","canal","vacant","Legal quay, by the watergate."),
    P("quay_3",1480,1392,"small","canal","vacant","Quay, east of the first watergate."),
    P("quay_4",1600,1392,"small","canal","vacant","Quay beside the Pool."),
    P("quay_5",1760,1392,"small","canal","vacant","Quay, east of the second watergate."),
    P("quay_6",1880,1392,"small","canal","existing","Wharf below the fortress.","warehouse"),
    # riverside: yards west of the bridge
    P("shore_1",170,1392,"small","waterside","vacant","Riverside yard, upper river."),
    P("shore_2",325,1392,"small","waterside","vacant","Brewhouse and cooperage ground."),
    P("shore_3",480,1392,"small","waterside","vacant","Riverside yard."),
    P("shore_4",635,1392,"small","waterside","existing","Old riverside brewery.","brewery"),
    P("shore_5",790,1392,"small","waterside","vacant","Dyers' stairs."),
    P("shore_6",945,1392,"small","waterside","vacant","Riverside stairs, upstream of the bridge."),
    # town
    P("street_1",900,1130,"small","street","vacant","Back of Thames Street."),
    P("street_2",560,1160,"small","street","vacant","Near the cathedral yard."),
    P("street_3",1180,1110,"small","street","existing","Merchant's counting house.","counting_house"),
    P("street_4",1420,1100,"small","street","vacant","Mark Lane frontage."),
    P("street_5",1180,790,"small","street","vacant","North of Cornhill."),
    P("street_6",950,760,"small","street","vacant","Near Cheapside."),
    P("street_7",1712,1135,"small","street","vacant","Towards the fortress."),
    P("street_8",1750,1000,"small","street","vacant","Minories lane."),
    P("street_9",1300,620,"small","street","vacant","Beyond London Wall."),
    P("street_10",1750,730,"small","street","vacant","Aldgate frontage."),
    P("street_11",950,415,"small","street","vacant","Old Street workshops."),
    P("street_12",330,870,"small","street","vacant","Fleet side, west of the cathedral."),
    P("street_13",700,1160,"small","street","unavailable","Church land; not for sale."),
    # edge
    P("edge_1",300,300,"large","edge","vacant","Fields, Clerkenwell side."),
    P("edge_2",1100,250,"large","edge","vacant","Fields beyond Old Street."),
    P("edge_3",1450,150,"large","edge","vacant","Fields towards Shoreditch."),
    P("edge_4",2100,650,"medium","edge","vacant","Brick-field and clay pit.","colliery"),
    P("edge_5",2230,270,"medium","edge","vacant","Brick-field, Spitalfields edge."),
    P("edge_6",2250,1050,"medium","edge","vacant","Market-garden fields."),
  ],
)
for p in SPEC["plots"]:
    if p["id"] in ("edge_4", "edge_5"): p["sim"] = "pithead"
