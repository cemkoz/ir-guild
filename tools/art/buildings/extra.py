from lib import *
B={}
def construction_scaffold():
    s=S()
    for x in (14,50,86,118): s.l(x,86,x,12,2.2,INK)
    for y in (70,52,34,16): s.r(10,y,112,2.6,TIMBER,1)
    for y in (70,52,34):
        for x in (14,50,86): s.l(x,y,x+36,y-18,1.2)
    for y in (68,50,32): s.r(14,y-1,36,2,PD,.8); s.r(86,y-1,32,2,PD,.8)
    # ladder
    s.l(60,84,70,16,1.6); s.l(68,84,78,16,1.6)
    for i in range(10): s.l(60.6+i*1.45+0, 80-i*6.5, 68.6+i*1.45, 80-i*6.5,1)
    # hod and barrow
    s.r(98,76,8,8,TIMBER,1.2); s.l(96,76,108,76,1)
    s.ground(); return s
B['construction_scaffold']=construction_scaffold
def player_flag():
    s=S(24,32)
    s.l(6,31,6,3,1.8); s.c(6,2.6,1.6,GILT,1)
    s.p([(7,5),(22,8),(17,12),(22,16),(7,18)],MADDER,1.2)
    s.hatch([(7,13),(19,13),(22,16),(7,18)],step=2,sw=.5)
    s.c(6,31,1.2,(INK,1),.5)
    return s
B['player_flag']=player_flag
