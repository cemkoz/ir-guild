from lib import *
B={}
def import_house():
    s=S()
    X,W,Y=42,50,16   # tall narrow three-storey front
    s.wall(X,Y,W,84-Y,BRICK,7)
    # hipped slate roof behind parapet, central pedimented break
    s.p([(X-2,Y),(X+8,6),(X+W-8,6),(X+W+2,Y)],SLATE,1.4)
    s.r(X-2,Y-2,W+4,3,STONE,1.2)
    s.p([(X+15,Y-2),(X+W/2,Y-11),(X+W-15,Y-2)],STONE,1.4)
    s.hatch([(X+W/2,Y-11),(X+W-15,Y-2),(X+W/2,Y-2)],step=2.2,sw=.5)
    s.c(X+W/2,Y-5.5,1.7,GLASS,.8)
    # string courses
    s.r(X,41,W,1.6,STONE,.8); s.r(X,60,W,1.6,STONE,.8)
    # quoins
    for j in range(8):
        s.r(X,Y+3+j*8,3,5,STONE,.6); s.r(X+W-3,Y+3+j*8,3,5,STONE,.6)
    for y in (22,45):
        for x in (47,55.5,64,72.5,81):
            if (x,y)==(47,22): s.r(47,22,6,13,TIMBER,1.1); s.l(50,22,50,35,.6)
            else: s.win(x,y,6,13,2,3)
    # ground floor flanking windows
    for x in (46,80): s.win(x,66,8,11,2,3)
    # pedimented doorway
    s.r(60,64,14,20,STONE,1.4)
    s.p([(58,64),(67,57),(76,64)],STONE,1.3)
    s.l(58,64,58,84,0)
    s.door(63,68,8,16,TIMBER)
    s.d("M63 68a4 4 0 0 1 8 0Z",GLASS,1)
    s.r(57,82,20,2,STONE,1)
    # hoist: loading door top floor left, beam projecting out over quay
    s.r(44,25,0,0,None,0)
    s.r(46,22,0,0,None,0)
    s.l(44,19,16,19,2.4)              # hoist beam
    s.l(44,26,26,19,1.2)              # brace
    s.c(16,19,1.8,GILT,1)             # pulley
    s.l(16,20.5,16,44,.8)             # rope
    s.p([(11,44),(21,44),(22,52),(10,52)],PAPERF if False else STONE2,1.3)  # bale in mid-air
    s.hr(11,44,10,8,ang=0,step=1.6,sw=.45)
    s.l(10,48,22,48,.6)
    s.l(16,44,16,52,.5)
    # quay stone
    s.l(4,84,124,84,1.6)
    # cargo on quay (right): hogshead, tea chest, cotton bale, sack
    # sugar hogshead
    s.d("M96 84C94 80 94 72 96 68H108C110 72 110 80 108 84Z",TIMBER,1.3)
    s.l(95,73,109,73,.8); s.l(95,79,109,79,.8)
    s.hatch([(104,68),(108,68),(108.5,84),(104,84)],step=2,sw=.45)
    # tea chest
    s.r(10,76,12,8,TIMBER,1.3); s.l(10,79,22,79,.6); s.hr(18,76,4,8,step=2,sw=.45)
    s.r(14,70,8,6,TIMBER,1.2)
    # cotton bale
    s.r(25,77,13,7,STONE2,1.3); s.l(29,77,29,84,.6); s.l(35,77,35,84,.6)
    # sack
    s.d("M41 84C40 79 42 76 45 75C48 76 50 79 49 84Z",STONE2,1.2); s.l(43,76,47,76,.6)
    # water sliver, right edge, stays below ground line
    s.r(113,84,11,8,WATER,1.2)
    s.l(115,87,122,87,.4,SOFT); s.l(115,90,122,90,.4,SOFT)
    s.l(4,84,124,84,1.6)
    return s
B['import_house']=import_house
