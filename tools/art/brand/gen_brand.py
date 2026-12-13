import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from brand_lib import *
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "client", "assets", "brand"))
def w(name, s):
    open(os.path.join(OUT, name), "w").write(s)
if __name__ == "__main__":
    w("logo_full.svg", logo_full())
    w("logo_wordmark.svg", logo_wordmark())
    w("logo_emblem.svg", logo_emblem())
    w("logo_light.svg", logo_full(LIGHT_THEME))
