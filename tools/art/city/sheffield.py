"""Sheffield c.1780, stylised (not traced). Don and Sheaf meet at the east; weirs and goits feed grinding wheels; steep hedged fields; pits to the east."""
from manchester import P
import extras as X
W, H = 2400, 1600
COUNTS = dict(field=3, pithead=3, riverside=6, town=6)
SPEC = dict(
  W=W, H=H, seed=1783, field_angle=-24, field_min_score=.9,
  rivers=[
    ([(60,260),(420,330),(800,300),(1150,380),(1450,330),(1800,200),(2380,120)], 34),          # Don
    ([(720,1590),(800,1350),(880,1150),(940,1000),(1050,800),(1150,600),(1230,420)], 20),       # Sheaf
    ([(560,322),(600,420),(780,450),(960,420),(1060,360)], 8),                                   # goit A (north bank of the Don loop)
    ([(870,1190),(790,1150),(770,1040),(830,920),(985,900)], 8),                                 # goit B on the Sheaf
  ],
  canals=[], basins=[],
  streets=[
    ([(1230,470),(1100,540),(950,600),(780,650),(600,700),(300,740),(60,760)], 24),             # Church Street / the west road
    ([(1235,450),(1262,330),(1280,200),(1300,40)], 22),                                          # Lady's Bridge road
    ([(950,600),(930,450),(900,330),(880,40)], 20),                                              # Snig Hill, over the Don
    ([(1230,470),(1400,560),(1700,650),(2000,700),(2380,780)], 22),                              # Attercliffe road
    ([(780,650),(740,850),(700,1000),(600,1250),(520,1590)], 20),                                # the Moor road
    ([(1050,800),(1300,850),(1600,930),(2000,1020),(2380,1100)], 20),                            # Derbyshire road
    ([(950,600),(1000,700),(1050,800)], 14),
    ([(600,700),(560,520),(540,330)], 14),
    ([(1400,560),(1450,400),(1450,340)], 12),
    ([(740,850),(900,880),(1050,800)], 12),
    ([(1700,650),(1800,300)], 12),
    ([(300,740),(260,1000),(240,1590)], 14),
  ],
  places=[ [(830,700),(930,700),(930,770),(830,770)] ],
  yards=[ [(930,470),(1060,470),(1060,545),(930,545)] ],      # parish churchyard
  town=[(950,640,640,420),(1500,660,480,260),(650,1000,250,330)],
  compass=(2230,1400,70), scalebar=(1830,1480),
  ground_extras=[
    X.contour([(240,900),(330,820),(450,860),(470,980),(360,1060),(250,1010)], 5, 20),
    X.contour([(1650,1200),(1800,1150),(1950,1220),(1900,1380),(1720,1400)], 5, 20),
    X.contour([(1900,320),(2050,270),(2200,340),(2150,470),(1980,450)], 5, 18),
    X.contour([(400,1250),(520,1200),(640,1280),(600,1420),(440,1400)], 4, 22),
    X.contour([(1450,150),(1580,110),(1700,160),(1650,260),(1500,250)], 3, 20),
  ],
  extras=[
    X.weir(560,322,100,40), X.weir(1090,376,80,36), X.weir(880,1170,15,24), 
    X.wheel(700,448,7), X.wheel(960,418,6), X.wheel(775,1045,7), X.wheel(940,1120,6), X.wheel(800,1148,6), X.wheel(850,925,6),
  ],
  props=[dict(asset="filler/cart", x=880, y=785, s=1.0), dict(asset="filler/lamp", x=820, y=775, s=1.0), dict(asset="filler/lamp", x=940, y=775, s=1.0),
         dict(asset="filler/tree", x=1000, y=545, s=1.0), dict(asset="filler/tree", x=950, y=548, s=.9), dict(asset="filler/tree", x=1700, y=1290, s=1.2)],
  park=dict(name="Norfolk Park", **{"from": 1848}, poly=[(1650,1100),(1900,1080),(1920,1200),(1670,1220)]),
  rails=[
    dict(name="Sheffield station", **{"from": 1840}, path=[(900,1560),(1060,1300),(1110,1160)],
         station=[(1060,1080),(1180,1080),(1180,1170),(1060,1170)]),
  ],
  plots=[
    P("fx_church",995,520,"medium","street","existing","The parish church above the Don.","filler/church","fixture"),
    P("fx_market_hall",880,745,"small","street","existing","Market place and its hall.","filler/market_hall","fixture"),
    P("fx_chapel",1450,470,"small","street","existing","Meeting house.","filler/chapel","fixture"),
    P("fx_terrace_a",1560,780,"medium","street","existing","Cutlers' cottages.","filler/terrace_row","fixture"),
    # riverside: grinding wheels on the Don, Sheaf and goits
    P("riv_1",440,405,"medium","waterside","vacant","Don, above the goit; wheel and weir."),
    P("riv_2",700,520,"medium","waterside","existing","Old corn mill on the goit.","water_mill"),
    P("riv_3",1000,265,"medium","waterside","vacant","Don, north bank below the weir."),
    P("riv_4",1380,265,"medium","waterside","vacant","Don above Lady's Bridge; cutlers' ground."),
    P("riv_5",935,1250,"medium","waterside","vacant","Sheaf, east bank; fall for a wheel."),
    P("riv_6",650,1420,"medium","waterside","vacant","Sheaf, upper reach."),
    # town
    P("street_1",700,590,"small","street","vacant","Church Street frontage."),
    P("street_2",1290,640,"small","street","vacant","Near the Sheaf bridge."),
    P("street_3",560,800,"small","street","vacant","The Moor road, cutlers' row."),
    P("street_4",1320,720,"small","street","existing","Merchant's counting house, Attercliffe road.","counting_house"),
    P("street_5",1240,960,"medium","street","vacant","Backland south of the market."),
    P("street_6",1620,550,"small","street","vacant","Attercliffe road frontage."),
    P("street_7",400,620,"small","street","unavailable","Duke's land; not for sale."),
    # fields and pits
    P("edge_1",2000,440,"large","edge","vacant","Steep pasture above the Don."),
    P("edge_2",1500,1250,"medium","edge","vacant","Hedged fields south-east."),
    P("edge_3",410,1100,"medium","edge","vacant","Hill pasture, west."),
    P("edge_4",2150,580,"medium","edge","vacant","Coal pit on the east hill.","colliery"),
    P("edge_5",2190,880,"medium","edge","vacant","Second coal pit."),
    P("edge_6",2100,1250,"medium","edge","vacant","Coal pit, southern drift."),
  ],
)
for p in SPEC["plots"]:
    if p["id"] in ("edge_4", "edge_5", "edge_6"): p["sim"] = "pithead"
