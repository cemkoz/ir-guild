"""Liverpool c.1780, stylised (not traced). Mersey along the west edge, three enclosed wet docks, ropewalks inland."""
from manchester import P
import extras as X
W, H = 2400, 1600
COUNTS = dict(field=3, pithead=2, riverside=2, town=6, wharf=6)
rw_svg, rw_keep = [], []
for i, y in enumerate((1010, 1040, 1070)):
    s, k = X.ropewalk(1250 + i * 40, y, 1700 + i * 30, y + 6, 8); rw_svg.append(s); rw_keep.append(k)
SPEC = dict(
  W=W, H=H, seed=1782, field_angle=-6, field_min_score=.9,
  rivers=[([(30,-60),(70,400),(25,800),(60,1200),(30,1660)], 440)],       # the Mersey (west edge, clipped by the frame)
  canals=[], 
  basins=[
    [(380,330),(600,330),(600,440),(380,440)],        # George's Dock
    [(240,372),(382,372),(382,396),(240,396)],        #   entrance
    [(400,650),(620,650),(620,740),(400,740)],        # Old Dock
    [(240,682),(402,682),(402,706),(240,706)],        #   entrance
    [(380,940),(600,940),(600,1050),(380,1050)],      # Salthouse Dock
    [(240,982),(382,982),(382,1006),(240,1006)],      #   entrance
  ],
  streets=[
    ([(330,300),(332,600),(336,1100),(340,1250)], 20),                                     # the Strand / quay road
    ([(332,495),(620,495),(900,520)], 18),                                                 # Old Hall Street
    ([(336,790),(640,790),(900,800)], 18),                                                 # Pool Lane
    ([(900,520),(1200,430),(1600,330),(2000,300),(2380,260)], 26),                         # Dale Street, to Warrington
    ([(900,520),(920,800),(930,1100),(900,1400),(880,1590)], 26),                          # Castle Street / Park Lane
    ([(900,800),(1300,900),(1700,1000),(2000,1060),(2380,1100)], 24),                      # Prescot road
    ([(1200,430),(1120,240),(1070,50)], 22),                                               # Scotland Road
    ([(1250,860),(1200,700),(1140,560),(1100,520)], 14),
    ([(930,1100),(1150,1160),(1500,1220),(1900,1300)], 16),                                # Hanover Street
    ([(340,1250),(600,1230),(930,1200)], 16),
    ([(1600,330),(1560,600),(1700,1000)], 14),
    ([(900,1400),(1300,1420),(1700,1380)], 14),
    ([(2000,300),(2060,700),(2000,1060)], 12),
    ([(620,495),(640,790)], 12),
  ],
  places=[ [(850,640),(1010,640),(1010,745),(850,745)] ],                                  # Exchange / market place
  yards=[ [(640,640),(760,640),(760,740),(640,740)] ],                                     # St Peter's-ish yard
  keepouts=rw_keep,
  town=[(930,780,720,540),(520,720,330,520)],
  compass=(2230,1400,70), scalebar=(1830,1480),
  ground_extras=[],
  extras=rw_svg + [
    X.ship(150,300,80,1.3), X.ship(120,560,100,1.1), X.ship(170,860,75,1.2), X.ship(110,1130,95,1.0), X.ship(165,1400,85,1.2),
    X.ship(470,385,0,1.2), X.ship(520,700,0,1.1), X.ship(450,995,0,1.2), X.ship(540,1010,0,1.0),
  ],
  props=[dict(asset="filler/cart", x=700, y=830, s=1.1), dict(asset="filler/cart", x=440, y=820, s=1.0),
         dict(asset="filler/lamp", x=860, y=752, s=1.0), dict(asset="filler/lamp", x=1000, y=752, s=1.0),
         dict(asset="filler/tree", x=700, y=745, s=1.0), dict(asset="filler/tree", x=660, y=748, s=.9),
         dict(asset="filler/cart", x=360, y=560, s=1.0), dict(asset="filler/tree", x=1500, y=1330, s=1.2)],
  park=dict(name="Prince's Park", **{"from": 1842}, poly=[(1880,1170),(2140,1150),(2160,1290),(1900,1300)]),
  rails=[
    dict(name="Lime Street", **{"from": 1836}, path=[(2360,1020),(2100,960),(1830,895)],
         station=[(1650,872),(1830,872),(1830,915),(1650,915)]),
  ],
  plots=[
    P("fx_church",760,568,"medium","street","existing","St Nicholas, the sailors' church near the Strand.","filler/church","fixture"),
    P("fx_market_hall",930,720,"medium","street","existing","The Exchange and town hall on the market place.","filler/market_hall","fixture"),
    P("fx_chapel",1180,1020,"small","street","existing","Dissenters' chapel.","filler/chapel","fixture"),
    P("fx_terrace_a",1400,640,"medium","street","existing","Terraced cottages.","filler/terrace_row","fixture"),
    # wet docks (wharf)
    P("dock_1",480,262,"small","canal","vacant","North quay of George's Dock; timber and tobacco."),
    P("dock_2",690,395,"small","canal","existing","Dock-side warehouse on the east quay of George's Dock.","warehouse"),
    P("dock_3",490,585,"small","canal","vacant","Quay between George's Dock and the Old Dock."),
    P("dock_4",715,705,"small","canal","vacant","East quay of the Old Dock, by the Pool."),
    P("dock_5",490,880,"small","canal","vacant","Quay between the Old Dock and the Salthouse."),
    P("dock_6",490,1125,"small","canal","existing","Sugar house warehouse on the south quay of the Salthouse Dock.","warehouse"),
    # shore (riverside)
    P("shore_1",372,150,"medium","waterside","vacant","Mersey shore north of the docks; shipbuilders' slips."),
    P("shore_2",372,1380,"medium","waterside","vacant","Toxteth shore, south of the docks; yards and a ropery."),
    # town
    P("street_1",1290,560,"small","street","vacant","Dale Street frontage, merchants' counting rooms."),
    P("street_2",1380,230,"medium","street","vacant","Dale Street, north side."),
    P("street_3",1480,1140,"medium","street","vacant","Prescot road frontage."),
    P("street_4",740,1010,"medium","street","existing","Merchant's counting house, Castle Street.","counting_house"),
    P("street_5",1100,1290,"medium","street","vacant","Hanover Street, behind the ropewalks."),
    P("street_6",1400,480,"medium","street","vacant","Backland near Scotland Road."),
    P("street_7",1750,820,"medium","street","unavailable","Corporation land; not for sale."),
    # edge (field / pithead)
    P("edge_1",1700,210,"large","edge","vacant","Fields north, towards Everton."),
    P("edge_2",1500,1480,"large","edge","vacant","South of the ropewalks."),
    P("edge_3",2150,1380,"medium","edge","vacant","Fields beyond the town."),
    P("edge_4",2160,720,"medium","edge","vacant","Coal pit, on the road to Prescot.","colliery"),
    P("edge_5",2200,480,"medium","edge","vacant","Second coal pit, Knotty Ash side."),
  ],
)
# pithead = the two coal pits
for p in SPEC["plots"]:
    if p["id"] in ("edge_4", "edge_5"): p["sim"] = "pithead"
