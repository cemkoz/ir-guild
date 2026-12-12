from lib import *
import math
B={}
def water_mill():
    s=S()
    s.water(4,30,50,88)
    s.wall(34,40,60,44,STONE,7,False)
    for i in range(1,6): s.l(35,40+i*7,93,40+i*7,.35,FAINT)
    s.hip(34,40,60,14,THATCH,8,3)
    s.r(58,32,12,8,STONE2,1.2) if False else None
    s.win(42,50,8,8,2,2); s.win(76,50,8,8,2,2); s.win(42,68,8,8,2,2)
    s.r(58,44,12,14,TIMBER,1.2); s.l(64,44,64,58,.6); s.l(64,44,64,36,1); s.l(64,36,72,36,1.6)
    s.door(60,68,10,16)
    s.wheel(26,66,17,10,True)
    s.p([(4,44),(26,44),(26,47),(4,47)],TIMBER,1)
    s.chim(86,28,5,16,STONE); s.smoke(88.5,25,12,1,2)
    s.ground(34,124); s.l(4,86,30,86,1.2); return s
B['water_mill']=water_mill

def steam_mill():
    s=S()
    s.wall(14,36,60,48,BRICK,8); s.hip(14,36,60,8,SLATE,6,3)
    for j in range(4):
        for i in range(8): s.win(18+i*7,40+j*10,4.6,6.5,1,2)
    s.door(40,68,8,16)
    s.wall(74,50,20,34,BRICK2,5); s.gable(74,50,20,10,SLATE,2)
    s.arch(79,56,10,20,GLASS,1.2)
    # tall octagonal chimney, tapered
    s.p([(100,84),(118,84),(115,8),(103,8)],BRICK,1.6); s.hatch([(111,84),(118,84),(115,8),(110,8)],step=2.2,sw=.5)
    s.r(101,4,16,4,STONE2,1.3)
    for y in (28,52): s.l(101+ (y-8)*.1,y,117,y,.8)
    s.arch(106,74,6,10,IRON,1)
    s.smoke(109,3,0,1,0)
    s.ground(); return s
B['steam_mill']=steam_mill
def _sm(s): pass

def puddling_forge():
    s=S()
    s.wall(10,56,108,28,BRICK2,6,True); s.p([(8,56),(16,46),(112,46),(120,56)],SLATE)
    for k in range(4):
        x=18+k*26
        s.arch(x,62,14,22,IRON,1.2); s.arch(x+3,68,8,16,FIRE,.6)
        s.chim(x+4,22,6,26,BRICK); s.flame(x+7,19,.7)
    s.hr(8,56,0,0)
    s.ground(); return s
B['puddling_forge']=puddling_forge

def foundry():
    s=S()
    s.wall(10,48,66,36,BRICK,7); s.gable(10,48,66,16,SLATE,3)
    s.arch(20,58,16,26,IRON,1.4); s.arch(23,66,10,18,FIRE,.7)
    s.win(46,56,8,10,2,2); s.win(60,56,8,10,2,2); s.door(48,68,12,16)
    # cupola furnace
    s.r(84,30,14,54,IRON,1.6); s.hr(92,30,6,54,step=2.2,sw=.5)
    s.p([(82,30),(91,18),(100,30)],IRON,1.6)
    s.r(80,70,22,14,BRICK,1.3); s.arch(87,74,8,10,FIRE,1)
    s.l(91,18,91,12,1.4)
    # jib crane beam
    s.l(106,84,106,40,2.2); s.l(106,42,124,42,2); s.l(106,56,120,42,1); s.l(122,42,122,54,.9); s.r(119,54,6,5,IRON,1)
    s.smoke(91,11,22,1,3)
    s.ground(); return s
B['foundry']=foundry

def bessemer_works():
    s=S()
    s.wall(10,50,30,34,BRICK,6); s.p([(8,50),(25,40),(42,50)],SLATE)
    s.chim(30,16,7,36)
    # gantry frame
    for x in (44,100): s.l(x,84,x,34,2); s.l(x+8 if x==44 else x-8,84,x+8 if x==44 else x-8,34,0)
    s.l(44,34,100,34,2.4); s.l(44,44,100,44,1); 
    for x in range(44,100,14): s.l(x,44,x+14,34,.8); 
    # converter on piers
    s.r(58,66,8,18,STONE,1.4); s.r(78,66,8,18,STONE,1.4)
    s.d("M62 70C56 62 56 54 62 50L66 46H78L82 50C88 54 88 62 82 70Z",IRON,1.8)
    s.hatch([(76,46),(82,50),(88,62),(82,70),(74,70)],step=2.2,sw=.5)
    s.l(70,46,70,42,1.4)
    s.l(50,66,58,66,1.4); s.c(70,58,1.8,GILT,1)
    s.flame(72,44,1.6)
    s.smoke(72,28,0,1,0)
    s.p([(100,84),(100,60),(112,60),(124,84)],STONE2,1.4) if False else None
    s.r(104,70,18,14,STONE2,1.3); s.arch(108,72,10,12,FIRE,.8)
    s.smoke(72,14,12,1,2)
    s.ground(); return s
B['bessemer_works']=bessemer_works

def pottery_kiln():
    s=S()
    def bottle(cx,top,base,wb,wm,wn):
        pts=f"M{cx-wb} {base}C{cx-wb-2} {base-18} {cx-wm} {base-26} {cx-wm+2} {top+22}C{cx-wn} {top+14} {cx-wn-2} {top+8} {cx-wn-3} {top}H{cx+wn+3}C{cx+wn+2} {top+8} {cx+wn} {top+14} {cx+wm-2} {top+22}C{cx+wm} {base-26} {cx+wb+2} {base-18} {cx+wb} {base}Z"
        s.d(pts,BRICK,1.7)
        for y in (top+16,top+34,base-18): s.d(f"M{cx-wm-1} {y}Q{cx} {y+3} {cx+wm+1} {y}",None,.8)
        s.hatch([(cx+wm*.4,top+4),(cx+wb+2,base),(cx+wm*.2,base)],step=2.2,sw=.5)
        s.arch(cx-4,base-12,8,12,IRON,1)
    bottle(30,14,84,20,16,8); 
    bottle(86,30,84,16,13,7)
    s.smoke(30,10,0,1,0)
    s.wall(52,62,22,22,BRICK2,4); s.gable(52,62,22,8,TILE,2)
    s.arch(58,70,6,14,IRON,1)
    s.wall(104,58,20,26,BRICK2,4); s.gable(104,58,20,10,SLATE,2); s.win(110,66,8,7,2,1)
    s.smoke(30,12,16,1,3); s.smoke(86,28,14,1,2)
    s.ground(); return s
B['pottery_kiln']=pottery_kiln

def brewery():
    s=S()
    s.wall(30,34,50,50,BRICK,7)
    s.p([(28,34),(55,24),(82,34)],SLATE) if False else None
    s.p([(30,34),(38,22),(72,22),(80,34)],SLATE,1.6)
    # louvred ventilator cowl
    s.r(48,14,14,8,STONE2,1.2)
    for x in (51,55,59): s.l(x,14,x,22,.6)
    s.p([(46,14),(55,2),(64,14)],SLATE,1.5)
    for j in range(2):
        for i in range(4): s.win(36+i*10,38+j*14,6,9,1,3)
    s.arch(52,64,12,20,TIMBER,1.4); s.l(58,64,58,84,.6)
    s.wall(80,52,22,32,BRICK2,4); s.lean(80,52,22,8,SLATE,'l')
    s.chim(86,20,7,36); s.smoke(89.5,17,16,1,3)
    # barrels
    for x,y in ((10,78),(22,78),(16,66)):
        s.r(x-5,y-6,10,12,TIMBER,1.2,3); s.l(x-5,y-2,x+5,y-2,.7); s.l(x-5,y+2,x+5,y+2,.7)
    s.r(106,72,18,10,TIMBER,1.2); s.c(110,86,4,None,1.3); s.c(120,86,4,None,1.3)
    s.ground(); return s
B['brewery']=brewery

def glassworks():
    s=S()
    s.d("M28 84C34 60 40 40 44 20H84C88 40 94 60 100 84Z",BRICK,1.8)
    s.hatch([(76,22),(84,22),(100,84),(86,84)],step=2.2)
    s.r(41,16,46,4,STONE2,1.3)
    for y in (36,52,68):
        x1=44-(y-20)*.17; x2=84+(y-20)*.17
        s.d(f"M{x1:.1f} {y}Q64 {y+3} {x2:.1f} {y}",None,.9)
    s.arch(56,62,16,22,IRON,1.4); s.arch(59,68,10,16,FIRE,.8)
    s.wall(8,64,20,20,BRICK2,3); s.lean(8,64,20,8,SLATE,'r',1) if False else s.gable(8,64,20,8,SLATE,2)
    s.wall(100,62,22,22,BRICK2,4); s.gable(100,62,22,9,TILE,2); s.arch(108,70,6,14,IRON,1)
    s.smoke(64,14,20,1,3)
    s.ground(); return s
B['glassworks']=glassworks

def chemical_works():
    s=S()
    # tall chimney
    s.p([(8,84),(18,84),(16,8),(10,8)],BRICK,1.6); s.hatch([(14,84),(18,84),(16,8),(14,8)],step=2.2,sw=.5); s.r(8.5,5,9,3,STONE2,1.1)
    # lead chambers on stilts
    s.r(28,34,36,28,SLATE,1.6)
    for x in range(32,64,6): s.l(x,34,x,62,.5,PAPER)
    s.hr(54,34,10,28,step=2.2,sw=.5)
    for x in (30,45,61): s.l(x,62,x,84,2)
    s.l(30,72,61,72,1); s.l(30,84,45,72,.8)
    s.d("M26 34H66L60 28H32Z",IRON,1.3)
    # retort house
    s.wall(70,52,36,32,BRICK,6); s.gable(70,52,36,12,SLATE,3)
    s.arch(76,62,8,22,IRON,1.2); s.win(90,60,8,8,2,2)
    s.chim(100,36,6,18)
    # tanks and carboys
    s.p([(108,84),(108,64),(124,64),(124,84)],IRON,1.4)
    s.c(114,78,4,VERD,1.2); s.l(114,74,114,72,1.4)
    s.smoke(13,4,0,1,0); s.smoke(13,5,0,1,0)
    s.smoke(103,33,0,1,0)
    s.smoke(13,2,0,1,0)
    s.ground(); return s
B['chemical_works']=chemical_works

def gasworks():
    s=S()
    # gasholder: tank, bell, guide frame
    s.r(26,70,72,14,STONE,1.6); s.hr(86,70,12,14,step=2.4,sw=.5)
    s.r(30,32,64,38,IRON,1.6); s.hr(82,32,12,38,step=2.2,sw=.5)
    for x in range(30,94,8): s.l(x,32,x+8,70,.5,PAPER)
    s.d("M30 32Q62 22 94 32",IRON,1.6)
    for x in (24,44,80,100): s.l(x,84,x,20,1.8)
    s.l(24,20,100,20,1.6)
    for x0,x1 in ((24,44),(44,80),(80,100)):
        s.l(x0,20,x1,36,.7); s.l(x1,20,x0,36,.7); s.l(x0,52,x1,36,.7)
    s.l(24,36,100,36,.9)
    # retort house + chimney
    s.wall(104,58,20,26,BRICK,4); s.gable(104,58,20,8,SLATE,2); s.arch(110,68,8,16,FIRE,.8) if False else s.arch(110,68,8,16,IRON,1)
    s.chim(4,40,5,44) if False else None
    s.chim(112,30,5,28); s.smoke(114.5,27,14,1,2)
    s.ground(); return s
B['gasworks']=gasworks

def railway_station():
    s=S()
    s.wall(8,48,50,36,STONE,6,False)
    for i in range(1,5): s.l(9,48+i*7,57,48+i*7,.35,FAINT)
    s.gable(8,48,50,14,SLATE,3)
    s.chim(14,32,5,12,BRICK); s.chim(46,32,5,12,BRICK)
    s.c(33,56,6,PAPERF,1.3); s.l(33,56,33,52,.9); s.l(33,56,36,57,.9)
    for x in (14,26,40,48): s.arch(x,66,7,18,GLASS,1.1) if x in (14,48) else None
    s.arch(29,66,8,18,IRON,1.2)
    # platform canopy
    s.l(58,50,92,50,0)
    s.p([(58,46),(92,46),(92,50),(58,50)],TIMBER,1.3)
    for x in (62,76,90): s.l(x,50,x,84,1.8)
    # loco
    s.r(96,58,16,12,IRON,1.5); s.r(110,50,4,10,IRON,1.3) if False else None
    s.r(112,52,10,22,IRON,1.4)
    s.r(94,66,26,8,IRON,1.5)
    s.p([(92,60),(96,60),(98,64),(98,66)],IRON,.0)
    s.r(94,48,6,18,IRON,1.4); s.r(92,45,10,3,STONE2,1.2)
    s.d("M94 66H120",None,0)
    for x in (98,108,116): s.c(x,76,5,STONE2,1.4); s.c(x,76,1,(INK,1),1)
    s.smoke(97,42,18,1,3)
    s.ground(); return s
B['railway_station']=railway_station

def railway_works():
    s=S()
    # sawtooth roof shed
    s.wall(8,52,96,32,BRICK,6)
    for k in range(5):
        x=10+k*19
        s.p([(x,52),(x,40),(x+19,52)],SLATE,1.4); s.p([(x,40),(x,52),(x+1.5,52),(x+1.5,40)],GLASS,1)
    for k in range(3): s.arch(16+k*28,60,20,24,IRON,1.4); s.l(26+k*28,60,26+k*28,84,.6,PAPER)
    s.chim(108,10,8,60); s.smoke(112,7,0,1,0); s.smoke(112,8,18,1,3)
    s.r(106,64,18,20,BRICK2,1.3); s.gable(106,64,18,6,SLATE,2)
    # water tower
    s.ground(); return s
B['railway_works']=railway_works

def bank():
    s=S()
    s.r(14,60,100,24,STONE,1.6)
    for y in (66,72,78): s.l(14,y,114,y,.5,FAINT)
    s.hr(104,60,10,24,step=2.4,sw=.5)
    s.r(26,24,76,36,STONE2,1.5)
    s.p([(22,24),(64,6),(106,24)],STONE,1.6); s.hatch([(64,6),(106,24),(64,24)],step=2.4,sw=.5)
    s.c(64,17,3,None,1)
    for i in range(4):
        x=32+i*20; s.r(x,26,8,34,STONE2,1.2); s.hr(x+5,26,3,34,step=2.2,sw=.5)
        s.r(x-1.5,24,11,2,STONE,.8); s.r(x-1.5,58,11,2,STONE,.8)
    s.r(40,66,48,18,STONE,0); s.door(58,64,12,20,TIMBER)
    s.win(36,66,10,14,2,3); s.win(82,66,10,14,2,3)
    s.r(34,82,60,2,STONE,1); 
    s.ground(); return s
B['bank']=bank

def exchange():
    s=S()
    s.r(10,50,108,34,STONE,1.6); s.hr(106,50,12,34,step=2.4,sw=.5)
    s.r(8,46,112,4,STONE2,1.3)
    for i in range(7): s.arch(16+i*14.4,58,10,26,IRON,1.2)
    s.r(46,30,36,16,STONE2,1.4); s.hr(74,30,8,16,step=2.2,sw=.5)
    # dome
    s.d("M48 30A16 16 0 0 1 80 30Z",VERD,1.6); s.hatch([(70,16),(80,30),(64,30)],step=2.2,sw=.5)
    s.r(60,10,8,4,STONE2,1.2); s.p([(60,10),(64,2),(68,10)],GILT,1.2)
    s.c(64,38,4,PAPERF,1.2); s.l(64,38,64,35,.8); s.l(64,38,66,39,.8)
    for x in (50,60,70): pass
    s.ground(); return s
B['exchange']=exchange

def newspaper_office():
    s=S()
    s.wall(26,24,48,60,BRICK,7); s.gable(26,24,48,0.1,SLATE) if False else None
    s.p([(24,24),(32,10),(68,10),(76,24)],SLATE,1.6); s.chim(36,2,5,9)
    s.l(50,10,50,2,1.4); s.p([(50,2),(62,5),(50,8)],MADDER,1)
    s.r(40,14,20,8,GLASS,1) if False else None
    for j in range(2):
        s.win(31,28+j*16,10,11,2,3); s.win(59,28+j*16,10,11,2,3); s.win(45,28+j*16,10,11,2,3)
    # shopfront with posted bills
    s.r(28,62,44,22,IRON,1.5); s.r(30,66,18,16,GLASS,1.2); s.door(52,64,10,20,TIMBER)
    for k in range(3): s.r(66,66+k*0,0,0,None,0)
    s.r(34,42,0,0,None,0)
    s.r(30,60,40,4,STONE2,1.2)
    for (x,y,w,h) in ((32,68,6,10),(40,68,6,10)):
        s.r(x,y,w,h,PAPERF,.8)
        for t in range(3): s.l(x+1,y+2+t*3,x+w-1,y+2+t*3,.4,SOFT)
    # lamp and hanging sign
    s.l(26,52,16,52,1.6); s.l(16,52,16,56,1); s.d("M10 56h12v10a6 6 0 0 1 -12 0z",PAPERF,1.2)
    s.l(80,84,80,52,1.8); s.c(80,48,4,GLASS,1.3); s.p([(77,44),(80,40),(83,44)],IRON,1)
    s.ground(); return s
B['newspaper_office']=newspaper_office

def mechanics_institute():
    s=S()
    s.wall(34,38,50,46,BRICK,7); s.p([(32,38),(59,22),(86,38)],SLATE,1.6)
    s.chim(44,24,5,10) if False else None
    s.arch(51,44,16,24,GLASS,1.3); s.l(59,44,59,68,.6); s.l(51,56,67,56,.6)
    s.door(53,70,12,14)
    s.wall(14,52,20,32,BRICK2,0); s.p([(12,52),(24,44),(36,52)],SLATE,1.4)
    s.wall(84,52,20,32,BRICK2,4); s.p([(82,52),(94,44),(106,52)],SLATE,1.4)
    s.arch(20,60,8,14,GLASS,1.1); s.arch(90,60,8,14,GLASS,1.1)
    # campanile
    s.wall(104,24,16,60,BRICK,4); s.r(102,22,20,3,STONE2,1.2)
    s.p([(102,22),(112,8),(122,22)],SLATE,1.5); s.l(112,8,112,3,1.2)
    s.arch(108,30,8,10,GLASS,1) if False else s.arch(108,32,8,12,IRON,1)
    s.c(112,56,4,PAPERF,1.2); s.l(112,56,112,53,.8); s.l(112,56,114,57,.8)
    s.ground(); return s
B['mechanics_institute']=mechanics_institute

def shipyard():
    s=S()
    # slipway
    s.d("M24 74C24 80 36 82 60 82H92C104 82 110 70 114 58L26 58Z",None,1.8)
    for x in range(30,112,6):
        top=60 if x<100 else 58
        s.l(x,59,x-1+ (0),80 if 36<x<98 else 76,1.6 if x%12==0 else 1.1)
    s.d("M24 74C24 80 36 82 60 82H92C104 82 110 70 114 58",None,2,INK)
    s.l(26,58,114,58,1.8)
    s.hatch([(100,58),(114,58),(104,76),(96,80)],step=2.2,sw=.55)
    s.l(110,58,116,40,2.2) if False else None
    s.l(24,58,12,50,1.4) if False else None
    # stocks and scaffolding poles
    for x in (28,52,76,100):
        s.l(x,58,x,24,1.6); s.l(x,84,x,76,1.2)
    s.l(28,34,100,34,1.4); s.l(28,46,100,46,1.4)
    for x in (28,52,76): s.l(x,46,x+24,34,.8)
    # shear legs crane
    s.l(8,84,24,12,2.4); s.l(20,84,26,12,2.4); s.l(25,12,25,12,1)
    s.l(25,12,40,12,1); s.c(25,12,2,GILT,1)
    s.l(25,14,25,44,.9)
    # steam box hut
    s.wall(106,62,18,22,BRICK2,3); s.lean(106,62,18,6,SLATE,'l')
    s.chim(116,40,4,24); s.smoke(118,37,14,1,2)
    s.ground(); return s
B['shipyard']=shipyard

def telegraph_office():
    s=S()
    s.wall(28,52,46,32,BRICK,6); s.hip(28,52,46,12,SLATE,10,3)
    s.chim(36,34,5,14)
    s.win(34,60,9,11,2,2); s.win(58,60,9,11,2,2); s.door(47,68,10,16)
    s.smoke(38,31,12,1,2)
    # poles + wires
    for x,h in ((10,28),(100,24),(120,30)):
        s.l(x,84,x,h,2.2); s.l(x-6,h+4,x+6,h+4,1.6)
        for dx in (-5,5): s.c(x+dx,h+2,1,GLASS,.8)
        s.l(x-5,h+6,x+5,h+6,0)
    s.d("M4 30Q40 44 60 40T100 28",None,.8,INK); s.d("M4 33Q40 47 60 43T100 31",None,.8,INK)
    s.d("M100 28Q112 32 120 32",None,.8); s.d("M100 31Q112 35 120 35",None,.8)
    s.l(74,52,74,30,1.4); s.d("M60 40L74 40",None,0)
    s.ground(); return s
B['telegraph_office']=telegraph_office

def terraced_housing():
    s=S()
    for k in range(5):
        x=8+k*23.2
        s.r(x,50,23.2,34,BRICK if k%2==0 else BRICK2,1.5)
        s.win(x+3,56,7,9,2,2); s.win(x+13,56,7,9,2,2)
        s.door(x+13,70,7,14) if k%2==0 else s.door(x+3,70,7,14)
        s.win(x+3 if k%2==0 else x+13,72,7,8,2,2)
        s.hr(x+16.5,50,6.7,34,step=2.6,sw=.45)
    s.p([(6,50),(12,40),(118,40),(124,50)],SLATE,1.6)
    for k in range(5): s.chim(x_:=8+k*23.2+16,28,5,13) if False else s.chim(8+k*23.2+(3 if k%2 else 15),30,5,10)
    s.l(8,36,8,36,0)
    s.smoke(26.5,27,12,1,2); s.smoke(96,27,12,1,2)
    s.ground(); return s
B['terraced_housing']=terraced_housing

def country_house():
    s=S()
    s.wall(40,38,48,46,STONE,7,False)
    for i in range(1,6): s.l(41,38+i*7,87,38+i*7,.35,FAINT)
    s.p([(38,38),(64,22),(90,38)],SLATE,1.6) if False else None
    s.p([(34,38),(64,18),(94,38)],STONE,1.6); s.hatch([(64,18),(94,38),(64,38)],step=2.4,sw=.5); s.c(64,31,3.5,GLASS,1)
    for i in range(4): s.r(46+i*11,40,5,28,STONE2,1.1)
    s.r(44,38,40,2,STONE,.8)
    s.door(58,68,12,16); 
    s.win(46,70,8,10,2,3) if False else None
    for x in (36,90):
        pass
    for x in (10,94):
        s.wall(x,52,24,32,STONE,4,False); s.hip(x,52,24,10,SLATE,6,2)
        s.win(x+4,58,6,9,2,2); s.win(x+14,58,6,9,2,2); s.win(x+4,72,6,9,2,2); s.win(x+14,72,6,9,2,2)
    s.chim(18,34,5,10); s.chim(106,34,5,10)
    s.r(34,82,60,2,STONE,1)
    s.tree(4,84,6); s.tree(124,84,6)
    s.ground(); return s
B['country_house']=country_house
