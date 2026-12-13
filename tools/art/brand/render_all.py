"""Render every brand SVG to PNG (1x/2x logos, icon sizes), build icon.ico. Needs Chromium via tools/art/render.js and Pillow."""
import os, subprocess, shutil, tempfile
from PIL import Image
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
B = os.path.join(ROOT, "client", "assets", "brand")
R = os.path.join(ROOT, "tools", "art", "render.js")
def render(out, size, svg):
    subprocess.check_call(["node", R, out, str(size), os.path.join(B, svg)])
png = os.path.join(B, "png"); os.makedirs(png, exist_ok=True)
for name, w in [("logo_full", 1600), ("logo_light", 1600), ("logo_wordmark", 1600), ("logo_emblem", 200), ("splash", 1920), ("loading_tips_frame", 900)]:
    t = tempfile.mkdtemp()
    for k, suf in ((1, ""), (2, "@2x")):
        render(t, w * k, name + ".svg"); shutil.move(os.path.join(t, name + ".png"), os.path.join(png, name + suf + ".png"))
sizes = [16, 24, 32, 48, 64, 128, 256, 512, 1024]
for s in sizes:
    t = tempfile.mkdtemp()
    src = "icon_small.svg" if s <= 32 else "icon.svg"
    render(t, s, src)
    shutil.move(os.path.join(t, src.replace(".svg", ".png")), os.path.join(png, f"icon_{s}.png"))
shutil.copy(os.path.join(png, "icon_256.png"), os.path.join(B, "icon.png"))
big = Image.open(os.path.join(png, "icon_256.png")).convert("RGBA")
imgs = {s: Image.open(os.path.join(png, f"icon_{s}.png")).convert("RGBA") for s in (16, 24, 32, 48, 64, 128, 256)}
big.save(os.path.join(B, "icon.ico"), format="ICO", sizes=[(s, s) for s in imgs], append_images=[imgs[s] for s in imgs if s != 256])
