#!/usr/bin/env python3
"""Generates data/game/dynasty.json. Edit values here, run python3 tools/gen_dynasty.py, then python3 tools/validate_data.py."""
import json
P=960
def L(x): return int(x*P)
names_m="John William Thomas James George Joseph Richard Edward Henry Charles Samuel Robert Benjamin Daniel Matthew Josiah Abraham Isaac Nathaniel Jonathan Francis Peter Stephen Arthur Frederick Walter Alfred Ralph Hugh Lawrence".split()
names_f="Mary Elizabeth Anne Sarah Jane Margaret Hannah Martha Susannah Catherine Frances Harriet Charlotte Eleanor Lucy Rebecca Esther Ruth Priscilla Rachel Emma Caroline Louisa Isabella Agnes Alice Grace Phoebe Dorothy Judith".split()
surnames="""Ashworth Hartley Pemberton Halden Corvell Marrick Tavener Aldwin Bramley Cawthorne Dunsford Ellerby Farrant Garside Hebblethwaite Ingleby Jessop Kenworthy Lacey Midgley Netherwood Oldroyd Pickersgill Quarmby Rawcliffe Sowerby Thackray Underwood Varley Wainhouse Yeadon Ackroyd Bentley Crossley Dalby Earnshaw Fothergill Greenhalgh Haworth Illingworth Kershaw Lister Mellor Nuttall Ormerod Priestley Rushworth Stansfield Tetley Uttley Whitworth Ainsley Brearley Calvert Denby Eastwood Firth Gledhill Holroyd Jagger Kilner Lumb Marsden Normanton Oddie Pollard Ramsden Shackleton Thornber Walshaw Wilberforth Aspinall Barraclough Clegg Dewhirst Entwistle Fawcett Grimshaw Hirst Ibbotson""".split()
assert len(set(surnames))==len(surnames)
inds=[
 # ADR-036: every works type belongs to one industry (its know-how line); industries follow the sectors of sectors.json
 # (iron mines sit with ironmaking, as in the iron_steel sector). Complements are the chain neighbours: they count in the
 # marriage surplus and, capped, towards the build gate (spillover opens tier 2, never tier 3).
 {"id":"agriculture","name":"Agriculture and estates","buildingTypes":["farm"],"complements":[]},
 {"id":"mining","name":"Coal mining","buildingTypes":["coal_pit"],"complements":["iron"]},
 {"id":"iron","name":"Iron and steel","buildingTypes":["iron_mine","blast_furnace","iron_forge","steelworks"],"complements":["mining","metalwares","engineering"]},
 {"id":"metalwares","name":"Hardware and cutlery","buildingTypes":["hardware_workshop","cutlery_workshop"],"complements":["engineering"]},
 {"id":"textiles","name":"Spinning and weaving","buildingTypes":["spinning_mill","weaving_shed"],"complements":["trade","chemicals"]},
 {"id":"engineering","name":"Engineering and motors","buildingTypes":["engineering_works","magneto_works","motor_works"],"complements":["utilities"]},
 {"id":"chemicals","name":"Chemicals","buildingTypes":["alkali_works","dye_works"],"complements":[]},
 {"id":"utilities","name":"Power and telephones","buildingTypes":["power_station","telephone_exchange"],"complements":[]},
 {"id":"trade","name":"Wholesale trade and carrying","buildingTypes":[],"complements":["banking"]},
 {"id":"banking","name":"Banking and finance","buildingTypes":[],"complements":[]},
]
def mem(role,sex,age,name=None,kh=None):
    d={"role":role,"sex":sex,"age":age}
    if name: d["name"]=name
    if kh: d["knowHow"]=kh
    return d
def ai(id,surname,kh,den="anglican",cls="manufacturer",status=4):
    return {"id":id,"surname":surname,"class":cls,"denomination":den,"status":status,
      "members":[mem("head","m",40,None,kh),mem("spouse","f",35),mem("child","m",15),mem("child","f",13),mem("child","m",8)]}
def bg(cls,count,den,smin,smax,wealth,land,kh,title=None):
    d={"class":cls,"count":count,"denomination":den,"statusMin":smin,"statusMax":smax,"wealthFarthings":L(wealth),"landFarthings":L(land),"knowHow":kh}
    if title: d["title"]=title
    return d

def tr(id,name,cat,desc,prev,eff=None,her=False,group=None,boost=None,inds=None):
    d={"id":id,"name":name,"category":cat,"description":desc,"prevalence":prev}
    if her: d["heritable"]=True
    if group: d["group"]=group
    if boost: d["classBoost"]=boost
    if eff: d["effects"]=eff
    if inds: d["industries"]=inds
    return d
TRAITS={"calibration":"placeholder-phase0 (design values; list approved by Cem 2026-12-12). Effects small (+-10-30%) except consumption (coordinator spec: frugal x0.6, spendthrift x2, collector x1.5) and gambling. Prevalences are design choices, not historical frequencies; inheritChance 0.3 per parent.",
 "inheritChance":0.3,"maxPerPerson":3,"minPerPerson":1,"forceOnFirmHouses":[],
 "list":[
  tr("mechanical","Mechanical turn","specialisation","Happiest in the engine house. Learns spinning, ironmaking and hardware 30% faster.",0.08,{"learn":1.3},True,boost={"manufacturer":1.5,"artisan":1.5},inds=["textiles","iron","metalwares"]),
  tr("mineralogist","Mineralogist","specialisation","Reads strata like print. Learns mining and ironmaking 30% faster.",0.05,{"learn":1.3},True,inds=["mining","iron"]),
  tr("counting_house","Counting-house mind","specialisation","Double entry in the blood. Learns trade and banking 30% faster.",0.08,{"learn":1.3},True,boost={"merchant":1.5,"professions":1.3},inds=["trade","banking"]),
  tr("improving_landlord","Improving landlord","specialisation","Drains, enclosures, turnips. Estate rents 20% higher; learns agriculture 30% faster.",0.06,{"landRent":1.2,"learn":1.3},boost={"gentry":2,"peer":2},inds=["agriculture"]),
  tr("innovator","Innovator","specialisation","Always first to the new machine. Can build or re-equip with a new method a year before the rest of the trade; re-equipping costs 15% less; learns a little faster; as head of an AI house, re-equips eagerly.",0.05,{"retrofitCost":0.85,"learn":1.1,"aiRetrofit":1.6,"earlyAccessYears":1},True,group="novelty"),
  tr("old_fashioned","Old-fashioned","specialisation","What served his father serves him. Re-equipping costs 25% more; as head of an AI house, waits 25 years before trusting a new method.",0.07,{"retrofitCost":1.25,"aiRetrofit":0.4,"minMethodAge":25},True,group="novelty"),
  tr("orator","Orator","politics","Holds a room. Speeches in Parliament carry 25% further.",0.05,{"oratory":1.25}),
  tr("well_connected","Well-connected","politics","Knows everyone worth knowing. Patronage 30% richer; the bench takes him a little lower down society.",0.06,{"patronage":1.3,"magistrateSigma":-0.05},boost={"gentry":1.5,"peer":2}),
  tr("radical","Radical","politics","Reform, retrenchment, the rights of man. Office brings him 20% less standing.",0.04,{"officeStatus":0.8,"leaning":-1},group="party",boost={"manufacturer":1.5,"merchant":1.5,"artisan":2}),
  tr("ultra_tory","Ultra Tory","politics","Church and King. Office brings him 10% more standing.",0.05,{"officeStatus":1.1,"leaning":1},group="party",boost={"gentry":2,"peer":2}),
  tr("serious","Serious-minded","politics","Evangelical or Quaker earnestness: plain living, good works. Trade costs the family 15% less standing; household spends 10% less.",0.06,{"tradeDecay":0.85,"drawings":0.9},True),
  tr("magistrate_temper","Magistrate's temper","politics","Born to the bench. Reaches it a little lower down society; office brings 20% more standing.",0.05,{"officeStatus":1.2,"magistrateSigma":-0.05},boost={"gentry":2}),
  tr("frugal","Frugal","consumption","Counts the candles. Household spends 40% less.",0.08,{"drawings":0.6},True,group="purse",boost={"merchant":1.3,"manufacturer":1.3}),
  tr("spendthrift","Spendthrift","consumption","Never saw a bill he would not sign. Household spends twice as much.",0.06,{"drawings":2},group="purse",boost={"peer":1.5,"gentry":1.3}),
  tr("collector","Collector","consumption","Old masters, marbles, rare books. Household spends 50% more; the collection adds a little standing each year.",0.04,{"drawings":1.5,"statusPerYear":0.15},boost={"peer":2,"gentry":1.5}),
  tr("gambler","Gambler","consumption","Newmarket and the hazard table. Household spends 30% more; each year a 12% chance of losing about 30% of the cash in hand and an 8% chance of winning about 35%; as head of an AI house, borrows 50% more.",0.04,{"drawings":1.3,"gambleLossChance":0.12,"gambleLossShare":0.3,"gambleWinChance":0.08,"gambleWinShare":0.35,"aiLeverage":1.5},True,boost={"peer":2,"gentry":1.5}),
  tr("robust","Robust","health","Rarely ill. Mortality 25% lower.",0.10,{"mortality":0.75},True,group="health"),
  tr("sickly","Sickly","health","A weak chest. Mortality 50% higher.",0.07,{"mortality":1.5},True,group="health"),
  tr("fecund","Fecund","health","Comes of a large family. Births 30% more likely (for a wife).",0.08,{"fertility":1.3},True),
  tr("astronomer","Amateur astronomer","flavour","Has a telescope on the roof and a paper before the Royal Society.",0.05),
  tr("hunting_man","Hunting man","flavour","Rides to hounds three days a week in the season.",0.05,boost={"gentry":3,"peer":3}),
  tr("letters","Writes to the newspapers","flavour","Signs himself 'A Ratepayer'.",0.05),
  tr("bees","Keeps bees","flavour","Twelve skeps behind the kitchen garden.",0.05),
  tr("hymns","Hymn-singer","flavour","Leads the chapel choir, loudly.",0.05),
  tr("dandy","Dandy","flavour","Cravats from Bond Street, boots from Hoby.",0.05,boost={"peer":2,"gentry":1.5}),
  tr("poor_speller","Poor speller","flavour","Spells as he speaks, which is with a strong accent.",0.05),
  tr("chess","Chess player","flavour","Plays by post with a curate in Bath.",0.05),
 ]}
GREATER=6

# Country seats (map placement of a family's estate). Counties: a rural point inside each county (lat/lon, approximate),
# projected with client/assets/map/britain_layout.json: x = 800 + (lon+3.5)*0.580703*165, y = 1000 - (lat-55.3)*165.
def cty(id,name,lat,lon,near=()):
    return {"id":id,"name":name,"x":round(800+(lon+3.5)*0.580703*165),"y":round(1000-(lat-55.3)*165),"near":list(near)}
SEATS={"calibration":"placeholder-phase0 (design values for map placement; county points are approximate rural locations, not historical seats). A family gets a seat when it first holds land or begins a country house: a county near its firm's home town (background families: any county), a generated name and a small offset.",
 "jitter":14,
 "stems":["Ash","Thorn","Brack","Hol","Wel","Lang","Cran","Mar","Stan","Ald","Bel","Hart","Kirk","Lyn","Oak","Ral","Har","Hal","Mel","Brad","Chal","Ever","Fen","Gar","Hen","Kel","Lox","Ross","Sel","Wyn"],
 "endings":["ley","ton","by","ford","wood","combe","mere","field","worth","stead","holme","bury"],
 "kinds":["Park","Hall","Grange","Court","House","Manor","Abbey","Place"],
 "counties":[
   cty("surrey","Surrey",51.24,-0.45,["london"]), cty("kent","Kent",51.2,0.75,["london"]),
   cty("hertfordshire","Hertfordshire",51.85,-0.25,["london"]), cty("essex","Essex",51.8,0.55,["london"]),
   cty("buckinghamshire","Buckinghamshire",51.78,-0.8,["london"]), cty("berkshire","Berkshire",51.45,-1.2,["london"]),
   cty("sussex","Sussex",50.95,-0.3,["london"]),
   cty("cheshire","Cheshire",53.2,-2.55,["manchester","liverpool"]), cty("lancashire","Lancashire",53.9,-2.6,["manchester","liverpool"]),
   cty("derbyshire","Derbyshire",53.1,-1.6,["manchester","sheffield","birmingham"]), cty("west_riding","West Riding",53.95,-1.75,["manchester","sheffield"]),
   cty("denbighshire","Denbighshire",53.1,-3.35,["liverpool"]),
   cty("warwickshire","Warwickshire",52.3,-1.6,["birmingham"]), cty("worcestershire","Worcestershire",52.2,-2.2,["birmingham"]),
   cty("staffordshire","Staffordshire",52.8,-2.0,["birmingham","manchester"]), cty("shropshire","Shropshire",52.65,-2.75,["birmingham"]),
   cty("nottinghamshire","Nottinghamshire",53.15,-1.0,["sheffield"]), cty("leicestershire","Leicestershire",52.7,-1.0,["birmingham"]),
   cty("northumberland","Northumberland",55.2,-2.0,["newcastle"]), cty("durham","Durham",54.7,-1.8,["newcastle"]),
   cty("north_riding","North Riding",54.3,-1.3,["newcastle"]),
   cty("norfolk","Norfolk",52.7,1.0), cty("suffolk","Suffolk",52.2,1.0), cty("lincolnshire","Lincolnshire",53.1,-0.3),
   cty("gloucestershire","Gloucestershire",51.8,-2.2), cty("wiltshire","Wiltshire",51.3,-1.9), cty("somerset","Somerset",51.1,-2.9),
   cty("devon","Devon",50.75,-3.8), cty("dorset","Dorset",50.8,-2.3), cty("hampshire","Hampshire",51.05,-1.3),
   cty("oxfordshire","Oxfordshire",51.8,-1.3), cty("northamptonshire","Northamptonshire",52.3,-0.9),
   cty("herefordshire","Herefordshire",52.1,-2.8), cty("cumberland","Cumberland",54.6,-3.0),
   cty("westmorland","Westmorland",54.45,-2.65), cty("east_riding","East Riding",53.9,-0.6),
   cty("cambridgeshire","Cambridgeshire",52.3,0.05), cty("perthshire","Perthshire",56.5,-3.8),
 ]}

doc={
 "calibration":"fitted-v1.1 (2026-12-13) by simulated method of moments: irguild-sim dynasty-report, 24 seeds 1770-1914, targets from data/history series uk_demography_by_class_1750_1911, moment_elite_marriage_sorting, uk_marriage_settlements_1770_1880, uk_peerage_size_and_creations_1780_1914 (T8/T11, literature recall, low-medium confidence). Results: docs/research/dynasty-calibration.md. Know-how, managers and status-conversion rates remain placeholder-phase0. Money scaled to the game economy (merchant start £2,500).",
 "industries":inds,
 "demography":{"calibration":"fitted-v1: bands shaped after Hollingsworth (peerage) and Wrigley et al.; level and trend fitted to uk_demography_by_class_1750_1911 (peerage male e0 37 for 1750-99 cohort, 50 for 1850-74; IMR 150; ducal childlessness 1 in 6; 1911 professional completed family size 2.8). sterileShare, fertilityTrend fitted; departAge is a design parameter (younger sons leave the model)",
   "mortality":[{"toAge":1,"rate":0.155},{"toAge":5,"rate":0.025},{"toAge":15,"rate":0.006},{"toAge":30,"rate":0.008},{"toAge":45,"rate":0.011},
     {"toAge":55,"rate":0.018},{"toAge":65,"rate":0.032},{"toAge":75,"rate":0.065},{"toAge":85,"rate":0.14},{"toAge":200,"rate":0.3}],
   "fertileFromAge":18,"fertileToAge":44,"annualBirthRate":0.31,"maleBirthShare":0.512,"adultAge":16,"headMinAge":18,"departAge":30,
   "mortalityTrend":[{"year":1770,"value":1.3},{"year":1800,"value":1.2},{"year":1850,"value":0.9},{"year":1880,"value":0.75},{"year":1914,"value":0.65}],"fertilityTrend":[{"year":1870,"value":1.0},{"year":1880,"value":0.8},{"year":1890,"value":0.6},{"year":1900,"value":0.5},{"year":1914,"value":0.45}],"sterileShare":0.16},
 "knowHow":{"calibration":"placeholder-phase0 (P)","frontierThreshold":0.6,"learnByDoingPerYear":0.25,"teachRatePerYear":0.15,"apprenticeTeachMultiplier":2,
   "teachFromAge":12,"teachToAge":24,"decayPerYear":0.05,"attentionIndustries":2,"sonInLawFamilyDiscount":0.6,"hiredManagerKnowHow":0.6,
   "productivityFloor":0.85,"ownerGapAgencyLoss":0.5,
   "tierCalibration":"placeholder-phase0 (design v0 approved by Cem 2026-12-14, ADR-036): thresholds, ceilings, spillover and expert pay are design values for bots to tune",
   "tierThresholds":[0,0.3,0.6],"tierCeilings":[0.45,0.75,1.0],"learnPerExtraWorks":0.05,"learnByDoingMax":0.4,
   "spilloverShare":0.5,"spilloverCap":0.3,"headTopTierWorks":2},
 "experts":{"calibration":"placeholder-phase0 (ADR-036): a manager poached from a works of tier t carries know-how knowHowByTier[t-1]; each running works of that tier in a town supports perWorks hireable managers (a house's own works only after ownWorksTrainYears); salary = base x (1 + quadratic x k^2) a month",
   "knowHowByTier":[0.25,0.45,0.65],"perWorks":1,"ownWorksTrainYears":10,"salaryBasePerMonthFarthings":2880,"salaryQuadratic":6,"teachPerYear":0.1},
 "managers":{"calibration":"placeholder-phase0: lambda range 0.4-0.8 from marriage-market-mechanic.md §6 (Cem 2026-12-12)",
   "sonInLawLambdaMin":0.4,"sonInLawLambdaMax":0.8,"sonInLawLambdaBase":0.5,"lambdaPerChild":0.05,"lambdaPerSurplus":0.1,
   "widowerLambdaFactor":0.5,"dismissalLambdaPenalty":0.2,"dismissalStatusCost":0.03},
 "marriage":{"calibration":"fitted-v1 to moment_elite_marriage_sorting (gentry within landed 0.70; middle-class within group 0.55; peers' sons' brides from peerage/baronetage 0.40 to 1849, business 0.10 then 0.20) and uk_demography_by_class_1750_1911 (age at first marriage, never-married share); portions validated against uk_marriage_settlements_1770_1880 (peer £20k, gentry £5k, merchant £3k; jointure 10%). weddingTitledMultiplier is a design choice (Cem: marrying down costs aristocrats more)",
   "womenFromAge":20,"womenToAge":36,"widowToAge":45,"menFromAge":23,"menToAge":60,"annualMeetRate":0.35,
   "statusComplementarity":0.0,"statusForMoney":0.5,"knowHowComplementarity":0.3,"sameTradeNetwork":0.5,"sameDenomination":0.3,"quakerEndogamy":1.0,"quakerDisownmentEndYear":1859,
   "ageGapPenaltyPerYear":0.03,"preferredAgeGap":5,"prestigeCostRank":0.5,"prestigeTitledMultiplier":0.0,"weddingTitledMultiplier":1.5,"affectionSd":0.45,"marriageCost":0.3,
   "maxSigmaDistance":0.6,"portionShareOfWealth":0.08,"portionStatusPremium":0.25,"portionMaxShare":0.25,
   "portionGridFarthings":[0]+[L(x) for x in [100,250,500,1000,2500,5000,10000,25000,50000]],
   "jointureRate":0.1,"weddingPrestigeLoss":0.15,"weddingPrestigeGain":0.05,"suitorsShown":5},
 "status":{"calibration":"conversion rates placeholder-phase0 (P/L) per status-mechanic.md; office dates (L): Test and Corporation Acts repealed 1828, Catholic Relief 1829; JP £100/yr land qualification (1744). Household drawings (Cem 2026-12-13): (£150 + 2% of wealth) x (1 + sigma) a year, giving a 1770 merchant ~£330, gentry ~£1,000, a peer ~£3,500 (L: Colquhoun 1803 / Lindert-Williamson social tables put middling households at £150-500 and landed incomes from £1,000); a firm draws only from cash above £500 + two months running costs; background wealth grows 5% gross so landed wealth is roughly flat net of drawings (placeholder). Fortune adds 0.03 status per £1,000 outside land up to £20,000 (P). Honours fitted-v1 to uk_peerage_size_and_creations_1780_1914: first manufacturing peerage 1856 (classFromYear), creations ~13% of the peerage stock per decade rising after 1885; land status capped at a great estate and aiLandShareOfSurplus/tradeDepreciation tuned so business families do not take most honours before 1885",
   "baseDepreciation":0.02,"tradeDepreciation":0.04,"gentryTradeMultiplier":1.0,"landStatusPerThousandPounds":0.05,"landMaturityYears":25,
   "landRentAnnual":0.03,"landCollateralShare":0.25,"foreclosureStatusPerThousandPounds":0.1,"landStatusFullUpToFarthings":L(40000),"landStatusAboveCapShare":0.25,"countryHouseCostFarthings":L(6000),"countryHouseBuildYears":4,"countryHouseStatusPerYear":0.6,
   "schoolingCostPerYearFarthings":L(100),"schoolFromAge":13,"schoolToAge":21,"schooledHeadStatusPerYear":0.4,"philanthropyStatusPerThousandPounds":0.2,
   "magistrateMinSigma":0.5,"magistrateMinLandFarthings":L(3333),"magistrateStatusPerYear":0.2,"mpStatusPerYearPerSeat":0.4,
   "dissenterOfficeYear":1828,"catholicOfficeYear":1829,
   "titles":[{"id":"baronet","perDecade":0.4,"minSigma":0.8,"statusPerYear":0.5,"onAward":5},
             {"id":"peer","perDecade":0.3,"minSigma":0.8,"statusPerYear":1.5,"onAward":15,"perDecadeByYear":[{"year":1770,"value":0.3},{"year":1830,"value":0.3},{"year":1885,"value":0.45}],"classFromYear":[{"class":"manufacturer","year":1856}],"minLandFarthings":L(10000)}],
   "creditSlope":0.4,"creditMin":0.8,"creditMax":1.2,"patronageMinSigma":0.7,"patronageAnnualFarthings":L(400),
   "aiLandShareOfSurplus":0.04,"aiCashReserveFarthings":L(3000),"backgroundWealthGrowth":0.05,"drawingsBaseFarthings":L(150),"drawingsWealthRate":0.02,"drawingsStatusSlope":1.0,"drawingsReserveFarthings":L(500),"wealthStatusPerThousandPounds":0.03,"wealthStatusCapFarthings":L(20000)},
 "traits":TRAITS,
 "seats":SEATS,
 "names":{"male":names_m,"female":names_f,"surnames":surnames},
 "startOptions":[
   {"id":"merchant","surname":"Ashworth","class":"merchant","denomination":"unitarian","status":6,
    "members":[mem("head","m",36,"John",{"textiles":0.7,"trade":0.6}),mem("spouse","f",31,"Mary",{"trade":0.3}),
      mem("child","f",17,"Anne",{"trade":0.2}),mem("child","m",14,"Thomas",{"textiles":0.2}),mem("child","m",9,"William"),mem("child","f",5,"Elizabeth")]},
   {"id":"gentry","surname":"Hartley","class":"gentry","denomination":"anglican","status":25,"landFarthings":L(6000),"landHeldYears":40,"countryHouse":True,
    "members":[mem("head","m",44,"Edward",{"agriculture":0.7,"mining":0.3}),mem("spouse","f",38,"Caroline"),
      mem("child","m",19,"Charles",{"agriculture":0.3}),mem("child","f",18,"Harriet"),mem("child","m",12,"Henry")]}],
 "aiFamilies":[ai("ai_halden","Halden",{"textiles":0.7,"trade":0.3}),ai("ai_corvell","Corvell",{"iron":0.7,"mining":0.5},den="quaker"),
   ai("ai_marrick","Marrick",{"metalwares":0.7}),ai("ai_tavener","Tavener",{"trade":0.7,"textiles":0.3},cls="merchant")],
 "defaultAiFamily":{k:v for k,v in ai("default","",{"trade":0.5}).items() if k!="surname"},
 "backgroundFamilies":[
   bg("peer",4,"anglican",70,110,40000,40000,{"agriculture":0.5},"peer"),
   bg("gentry",3,"anglican",30,45,12000,15000,{"agriculture":0.6,"mining":0.3},"baronet"),
   bg("gentry",GREATER,"anglican",30,50,15000,20000,{"agriculture":0.6,"mining":0.3}),
   bg("gentry",14,"anglican",15,35,6000,8000,{"agriculture":0.6,"mining":0.2}),
   bg("gentry",1,"catholic",15,25,5000,8000,{"agriculture":0.6}),
   bg("professions",6,"anglican",8,15,3000,1000,{"banking":0.3}),
   bg("merchant",5,"anglican",3,10,5000,0,{"trade":0.7}),
   bg("merchant",3,"quaker",3,8,8000,0,{"banking":0.7,"trade":0.5}),
   bg("merchant",1,"jewish",2,6,6000,0,{"banking":0.6,"trade":0.6}),
   bg("manufacturer",3,"anglican",2,7,4000,0,{"mining":0.6,"iron":0.5}),
   bg("manufacturer",2,"quaker",2,7,4000,0,{"iron":0.7,"mining":0.5}),
   bg("manufacturer",3,"unitarian",2,6,3500,0,{"textiles":0.6,"trade":0.3}),
   bg("manufacturer",2,"methodist",1,5,2500,0,{"metalwares":0.6}),
   bg("manufacturer",2,"anglican",2,6,3000,0,{"textiles":0.6}),
 ]}
import os, sys
# Optional overrides for calibration sweeps: python3 tools/gen_dynasty.py '{"marriage.affectionSd": 0.3}'
for k, v in (json.loads(sys.argv[1]) if len(sys.argv) > 1 else {}).items():
    node = doc
    *path, leaf = k.split('.')
    for part in path: node = node[int(part)] if isinstance(node, list) else node[part]
    if isinstance(node, list): node[int(leaf)] = v
    else: node[leaf] = v
json.dump(doc,open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','data','game','dynasty.json'),'w'),indent=2)
