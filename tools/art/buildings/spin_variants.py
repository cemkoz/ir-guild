from lib import *
B={}
def spinning_mill_mule():
    # era 2: brick mill (no wheel) + beam-engine house + tall chimney
    s=S()
    s.wall(14,28,66,56,BRICK,8)
    s.hip(14,28,66,8,SLATE,6,3)
    for j in range(4):
        for i in range(7): s.win(18+i*9,34+j*11,5.4,7,1,2)
    s.l(14,36,80,36,.8)
    s.door(42,68,10,16)
    s.wall(80,44,20,40,BRICK,5)
    s.p([(78,44),(90,36),(102,44)],SLATE,1.5)
    s.arch(86,52,8,12,GLASS,1); s.dark(86,70,8,14)
    # beam engine
    s.l(80,30,104,22,2.2); s.c(92,26,1.8,GILT,1); s.l(80,30,80,37,1.2); s.l(104,22,104,30,1.2)
    # tall chimney
    s.r(108,18,10,66,BRICK,1.5); s.hr(114,18,4,66,step=2.2,sw=.5)
    s.r(106,14,14,4,STONE2,1.2)
    for yy in (34,50,66): s.l(108,yy,118,yy,.4,FAINT)
    s.smoke(113,12,12,1,2)
    s.r(4,76,8,8,TIMBER,1); s.ground(); return s
B['spinning_mill_mule']=spinning_mill_mule
def spinning_mill_ring():
    # era 4: single-storey north-light shed, glazed saw-tooth roof, tall chimney
    s=S()
    s.wall(8,56,92,28,BRICK,8)
    for k in range(4):
        x=8+k*23
        s.p([(x,56),(x,40),(x+23,56)],GLASS,1.4)           # glazed north light
        s.l(x+3,53.5,x+3,43.5,.5); s.l(x+8,50.5,x+8,46,.5); s.l(x+13,53,x+13,49,.5)
        s.p([(x,40),(x+23,56),(x+23,58),(x,42)],SLATE,1.3)   # slate slope edge
    for i in range(7): s.win(13+i*12.2,62,7,10)
    s.door(48,70,12,14)
    s.l(8,58,100,58,.8)
    s.wall(100,50,10,34,BRICK2,4); s.r(98,48,14,3,STONE2,1)
    s.r(114,12,8,72,BRICK,1.5); s.hr(119,12,3,72,step=2.2,sw=.5)
    s.r(112,8,12,4,STONE2,1.2)
    for yy in (28,44,60): s.l(114,yy,122,yy,.4,FAINT)
    s.smoke(118,6,6,1,2)
    s.ground(); return s
B['spinning_mill_ring']=spinning_mill_ring
