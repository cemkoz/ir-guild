import sys,importlib
import os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../client/assets/buildings/')
for mod in sys.argv[1:]:
    m=importlib.import_module(mod)
    for k,f in m.B.items(): open(OUT+k+'.svg','w').write(f().svg())
print('ok')
