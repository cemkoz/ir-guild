from lib import *
B={}
def blast_furnace():
    s=S()
    # hillside bank + charging bridge
    s.p([(4,84),(4,26),(40,26),(48,40),(40,84)],GREEN)
    s.hatch([(4,84),(4,26),(40,26),(48,40),(40,84)],step=3.2,ang=90,sw=.4)
    s.r(40,23,10,3,TIMBER,1)
    # stack: truncated pyramid
    st=[(40,84),(84,84),(74,24),(50,24)]
    s.p(st,STONE); s.hatch([(70,84),(84,84),(74,24),(66,24)],step=2.4)
    for yy in (40,56,70): s.l(46+(84-yy)*0.0+ (yy-24)*-0.1,yy,80-(84-yy)*-0.0-(yy-24)*0.0+ -(84-yy)*0+0,yy,.4,FAINT)
    s.r(47,19,30,5,IRON,1.3); s.l(49,16,49,19,1); s.l(75,16,75,19,1); s.l(49,16,75,16,1)
    s.flame(62,19,.9)
    s.arch(55,64,14,20,IRON); s.arch(44,70,7,14,IRON,1)
    # casting house
    s.wall(84,60,22,24,STONE2,5,False); s.gable(84,60,22,12,TILE)
    s.arch(90,66,10,18,IRON)
    # engine house with beam
    s.wall(106,46,18,38,BRICK,5); s.p([(104,46),(115,38),(126,46)],SLATE)
    s.arch(111,54,7,12,GLASS,1); s.dark(111,72,7,12)
    s.l(100,34,126,26,2.2); s.c(113,30,1.8,GILT,1); s.l(100,34,100,41,1.2); s.l(126,26,126,34,1.2)
    s.smoke(62,16,26,1.0)
    s.ground(); return s
B['blast_furnace']=blast_furnace

def hardware_workshop():
    s=S()
    s.wall(18,42,76,42,BRICK,7); s.gable(18,42,76,14,SLATE,3)
    # ribbon windows
    for yy in (48,66):
        for i in range(3): s.win(24+i*22,yy,18,9,6,1)
    s.door(50,72,12,12)
    s.r(62,72,10,2,STONE2,.8)
    # forge lean-to
    s.wall(94,56,24,28,BRICK2,5); s.lean(94,56,24,8,SLATE,'l')
    s.dark(100,68,10,16,2)
    s.chim(106,22,6,30); s.chim(30,32,5,12)
    # hanging sign bracket
    s.l(18,60,10,60,1.4); s.l(10,60,10,64,1); s.r(6,64,8,6,PAPERF,1)
    s.smoke(109,19,28,1,3); s.smoke(32,29,14,-1,2)
    s.ground(); return s
B['hardware_workshop']=hardware_workshop

def cutlers_workshop():
    s=S()
    # dam / launder and wheel
    s.water(4,40,76,86); s.p([(4,40),(30,40),(30,43),(4,43)],TIMBER,1)
    s.l(8,43,8,76,1.2,INK); s.l(24,43,24,50,1)
    s.wheel(32,64,16,8,True)
    s.wall(46,46,56,38,STONE,8,False)
    for i in range(0,5):
        s.l(48,52+i*7,100,52+i*7,.35,FAINT)
    s.gable(46,46,56,16,SLATE,3)
    s.win(54,56,10,9,2,2); s.win(70,56,10,9,2,2); s.win(86,56,10,9,2,2)
    s.door(70,70,10,14,TIMBER)
    # grindstone at door
    s.c(92,76,6,STONE2,1.2); s.c(92,76,1.3,(INK,1),1); s.l(92,82,92,84,1.2)
    s.chim(96,30,6,22,STONE); 
    s.smoke(99,27,16,1,2)
    s.ground(46,124); s.l(4,86,40,86,1.2); return s
B['cutlers_workshop']=cutlers_workshop

def spinning_mill():
    s=S()
    s.wheel(110,68,15,10,True)
    s.wall(20,26,84,58,BRICK,9)
    s.hip(20,26,84,9,SLATE,6,3)
    # cupola with bell
    s.r(54,12,16,5,STONE2,1.2); s.p([(52,12),(62,3),(72,12)],SLATE,1.4); s.l(62,3,62,0,1,INK)
    s.arch(58,14,8,0.1,None,.1) if False else None
    for j in range(4):
        for i in range(8):
            s.win(25+i*9.6,32+j*11,5.6,7.5,1,2)
    for i in range(8): s.win(25+i*9.6,70,5.6,7.5,1,2) if i not in (3,4) else None
    s.door(55,68,10,16); s.l(20,34,104,34,.8)
    # stair tower
    s.wall(12,36,12,48,BRICK,3); s.r(10,34,16,3,STONE2,1)
    s.win(15,44,6,6,1,2); s.win(15,60,6,6,1,2)
    s.ground(); return s
B['spinning_mill']=spinning_mill

def weaving_shed():
    s=S()
    for k in range(3):
        x=10+k*34
        s.wall(x,52,34,32,STONE,6,False)
        for i in range(0,3): s.l(x+1,60+i*8,x+33,60+i*8,.35,FAINT)
        s.gable(x,52,34,10,SLATE,0) if False else None
    s.r(10,52,102,4,STONE2,1)
    s.p([(8,52),(20,40),(100,40),(114,52)],SLATE)
    s.hatch([(70,40),(100,40),(114,52),(80,52)],step=2.4,sw=.5) if False else None
    # long weavers' window upper floor
    for k in range(3):
        x=10+k*34
        s.r(x+4,56,26,9,GLASS,1.1)
        for i in range(1,7): s.l(x+4+i*26/7,56,x+4+i*26/7,65,.55)
        s.door(x+13,70,8,14)
    for x in (10,44,78,112): s.l(x,52,x,84,1.2)
    s.chim(24,28,6,14); s.chim(92,28,6,14)
    s.smoke(27,25,12,1,2)
    # tenter frame with cloth
    s.l(116,60,116,84,1.6); s.l(124,60,124,84,1.6); s.l(114,62,126,62,1.4); s.l(114,76,126,76,1.4)
    s.p([(117,63),(123,63),(123,75),(117,75)],PAPERF,.8); s.hr(117,63,6,12,step=2.2,sw=.4)
    s.ground(); return s
B['weaving_shed']=weaving_shed

def farm():
    s=S()
    # farmhouse
    s.wall(6,50,38,34,STONE,6,False)
    s.gable(6,50,38,18,THATCH,4); s.hatch([(25,32),(48,50),(25,50)],step=2.2,sw=.5)
    s.win(11,58,9,9,2,2); s.win(30,58,9,9,2,2); s.door(21,68,9,16)
    s.chim(36,32,5,14)
    s.smoke(38,29,14,1,2)
    # barn
    s.wall(50,48,48,36,TIMBER,7,False)
    for i in range(1,12): s.l(50+i*4,48,50+i*4,84,.4,SOFT)
    s.gable(50,48,48,14,TILE,3)
    s.arch(66,60,16,24,IRON,1.4); s.l(74,60,74,84,.8,GLASS[0])
    s.r(72,52,4,4,IRON,.8)
    # rick
    s.d("M102 84C100 70 104 62 112 56C120 62 124 70 122 84Z",THATCH,1.5)
    s.hatch([(112,56),(122,84),(110,84)],step=2.4,sw=.5)
    s.l(112,56,112,52,1.4)
    s.l(100,84,100,76,1.2); s.l(96,76,104,76,1)
    s.ground(); return s
B['farm']=farm

def colliery():
    s=S()
    # engine house + chimney
    s.wall(8,50,40,34,BRICK,6); s.gable(8,50,40,14,SLATE,3)
    s.arch(14,58,8,16,GLASS,1); s.arch(26,58,8,16,GLASS,1); s.dark(36,66,8,18)
    s.chim(52,18,8,66,BRICK); s.p([(51,18),(61,18),(60,14),(52,14)],STONE2,1) if False else None
    s.smoke(56,13,13,1,3)
    # headframe
    s.l(70,84,80,22,2.2); s.l(96,84,86,22,2.2); s.l(76,64,90,64,1.4); s.l(73,46,87,46,1.4)
    s.l(75,64,87,46,1); s.l(91,64,80,46,1)
    s.c(83,18,6,None,1.6); s.c(83,18,1.5,INK,1); 
    for a in range(0,360,60):
        import math
        s.l(83,18,round(83+6*math.cos(math.radians(a)),1),round(18+6*math.sin(math.radians(a)),1),.6)
    s.c(77,24,3,None,1.2) if False else None
    s.l(41,60,83,18,.9,INK)
    s.l(83,24,83,84,.9)
    # spoil heap
    s.p([(98,84),(110,58),(126,84)],SLATE,1.5)
    s.hatch([(110,58),(126,84),(108,84)],step=2.4,sw=.5)
    s.ground(); return s
B['colliery']=colliery

def iron_mine():
    s=S()
    hill="M4 84C6 52 30 36 56 36C84 36 98 56 100 84Z"
    s.d(hill,GREEN,1.6); s.hatch([(60,38),(100,84),(60,84)],step=2.6,sw=.5)
    for x,y in ((20,60),(34,48),(70,50)): s.d(f"M{x} {y}q4 -3 8 0",None,.7,SOFT)
    # adit
    s.p([(34,84),(34,66),(42,60),(58,60),(66,66),(66,84)],TIMBER,1.6)
    s.p([(40,84),(40,68),(45,64),(55,64),(60,68),(60,84)],IRON,1)
    # rails
    s.l(44,84,44,84,1); s.l(46,84,40,92,.0)
    s.l(40,80,60,80,.0)
    # ore heap + tub
    s.p([(70,84),(82,70),(96,84)],("#7A5434",.9),1.4); s.hatch([(82,70),(96,84),(80,84)],step=2.2,sw=.5)
    s.p([(100,84),(110,74),(124,84)],OCHRE,1.4); s.hatch([(110,74),(124,84),(108,84)],step=2.2,sw=.5)
    # windlass over shaft
    s.l(104,84,108,52,0); 
    s.l(76,84,86,50,0)
    # hut
    s.r(8,66,0,0,None,0)
    # shallow shaft windlass on hill top
    s.l(44,36,50,22,1.6); s.l(64,36,58,22,1.6); s.l(47,29,61,29,1.2); s.l(54,22,54,22,1)
    s.c(54,22,2.5,TIMBER,1.2); s.l(50,22,58,22,1); s.l(54,24,54,36,.8); s.r(52,33,4,4,TIMBER,1)
    s.ground(); return s
B['iron_mine']=iron_mine

def warehouse():
    s=S()
    s.wall(28,26,68,58,BRICK,8); s.gable(28,26,68,16,SLATE,3)
    # hoist hood
    s.r(52,8,20,9,TIMBER,1.2) if False else None
    s.p([(54,16),(62,6),(70,16)],TIMBER,1.4); s.l(62,6,62,3,1.2)
    s.l(62,16,62,26,.0)
    s.l(70,28,86,28,2); s.l(86,28,86,38,.9); s.c(70,28,1.8,GILT,1) ; s.r(83,38,6,5,TIMBER,1)
    for j in range(2):
        for i in range(4):
            s.win(36+i*15,32+j*14,8,9,1,2) if not (i==2) else None
    for j in range(2): s.r(60,31+j*14,10,12,TIMBER,1.2); s.l(65,31+j*14,65,43+j*14,.6)
    s.r(60,59,10,2,TIMBER,1)
    # ground floor arches
    for x in (34,46,74): s.arch(x,64,10,20,IRON,1.3)
    s.l(34,34,34,34,0)
    s.r(58,64,12,20,TIMBER,1.3); s.l(64,64,64,84,.6)
    # canal
    s.water(4,124,84,92)
    s.l(4,84,124,84,1.6)
    s.p([(100,84),(112,84),(120,88),(104,88)],TIMBER,1.2)
    s.l(104,84,104,76,1.2); s.c(104,76,1.2,GILT,.8)
    return s
B['warehouse']=warehouse

def counting_house():
    s=S()
    s.wall(26,26,76,58,BRICK,7)
    # parapet & roof
    s.r(24,22,80,4,STONE,1.4); s.p([(30,22),(40,10),(88,10),(98,22)],SLATE,1.4)
    s.chim(36,3,6,8); s.chim(86,3,6,8)
    # quoins
    for j in range(8):
        s.r(26,28+j*7,4,6,STONE,.6); s.r(98,28+j*7,4,6,STONE,.6)
    for r_ in range(2):
        for i in (0,1,3,4): s.win(34+i*13.5-(0 if i<2 else 0),30+r_*17,8,12,2,3)
    for i in (0,1,3,4): s.win(34+i*13.5,66,8,10,2,3) if False else None
    s.l(26,52,102,52,.6,FAINT)
    s.win(60,30,8,12,2,3); s.win(60,47,8,10,2,3) if False else None
    s.win(55,47,18,0.1,1,1) if False else None
    # doorcase
    s.r(54,58,20,26,STONE,1.4); s.r(56,60,16,2,STONE2,.8)
    s.p([(52,58),(64,52),(76,58)],STONE,1.4)
    s.door(58,68,12,16,TIMBER)
    s.d("M58 68a6 5 0 0 1 12 0Z",GLASS,1); s.l(64,63,64,68,.5); s.l(61,64,62,68,.4); s.l(67,64,66,68,.4)
    s.r(55,84,18,0.1,None,0) if False else None
    # steps and flanking windows
    for i in (0,1,3,4): s.win(34+i*13.5 if i<2 else 34+i*13.5-1,64,8,12,2,3) if i in (0,4) else (s.win(47.5 if i==1 else 79.5,64,8,12,2,3))
    for i in range(3): s.r(52-i*1.5,84-(i+1)*0,24+i*3,0.1,None,0)
    s.r(52,82,24,2,STONE,1)
    # area railings
    for x in range(26,102,4):
        if not 50<x<78: s.l(x,80,x,84,.8)
    s.l(26,80,50,80,.8); s.l(78,80,102,80,.8)
    s.smoke(39,0,0,1,0)
    s.ground(); return s
B['counting_house']=counting_house

def dock():
    s=S()
    # quay
    s.p([(4,70),(54,70),(54,90),(4,90)],STONE,1.6); s.hr(44,70,10,20,step=2.6)
    for y in (76,82,88): s.l(5,y,53,y,.4,FAINT)
    s.l(4,70,54,70,1.8)
    for x in (10,40): s.r(x,66,4,4,IRON,1)
    # crane: post, jib, treadwheel
    s.l(24,70,24,28,2.4); s.l(24,32,50,40,2); s.l(24,28,50,40,0)
    s.l(24,52,40,36,1.2); s.l(24,40,50,40,0); s.l(50,40,50,56,.9); s.r(47,56,6,5,TIMBER,1.2)
    s.wheel(14,52,10,8,False)
    # small shed
    s.wall(4,54,0,0,None,0,False) if False else None
    # water
    s.water(54,124,70,90)
    # hull
    s.d("M58 66C60 76 70 80 86 80H108C118 80 122 72 124 62L58 62Z",TIMBER,1.8)
    s.d("M58 62H124",None,1.6); s.l(60,66,122,66,.6,SOFT)
    s.hr(96,62,28,18,ang=45,step=2.6,sw=.55) if False else None
    s.hatch([(100,63),(122,63),(116,78),(100,80)],step=2.4)
    for x in (70,86,102): s.c(x,70,1.2,IRON,.8)
    # masts and furled yards
    for x,t in ((70,14),(90,8),(110,14)):
        s.l(x,62,x,t,1.8)
    for x,yy in ((70,26),(90,20),(110,26)):
        s.l(x-9,yy,x+9,yy,1.8); s.l(x-7,yy+12,x+7,yy+12,1.4)
    s.l(58,62,48,50,1.4)
    s.l(70,16,90,10,.5,SOFT); s.l(90,10,110,16,.5,SOFT); s.l(48,50,70,16,.5,SOFT)
    return s
B['dock']=dock
