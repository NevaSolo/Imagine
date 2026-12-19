import sys, numpy as np
from PIL import Image, ImageFilter
src, out, prev = sys.argv[1], sys.argv[2], sys.argv[3]
im = Image.open(src).convert('RGB')
A = np.asarray(im).astype(np.float32)
UP = 4

def disc(name, cx, cy, r):
    s = int(np.ceil(r)) + 2
    box = (int(cx) - s, int(cy) - s, int(cx) + s, int(cy) + s)
    crop = im.crop(box).resize(((2*s)*UP, (2*s)*UP), Image.LANCZOS)
    n = crop.size[0]
    yy, xx = np.mgrid[0:n, 0:n]
    ccx = (cx - box[0]) * UP; ccy = (cy - box[1]) * UP
    d = np.hypot(xx + .5 - ccx, yy + .5 - ccy)
    alpha = np.clip((r * UP - d) / 3.0 + 0.5, 0, 1)
    rgba = np.dstack([np.asarray(crop).astype(np.float32), alpha * 255]).astype(np.uint8)
    Image.fromarray(rgba).save(f'{out}/{name}.png')
    return Image.fromarray(rgba)

def keyed(name, box, mode, thr, soft=18, keep=None):
    """Isolates a picto from its background: mode 'dark' (keeps bright) or 'bg' (distance from the border median)."""
    crop = im.crop(box)
    w, h = crop.size
    crop = crop.resize((w*UP, h*UP), Image.LANCZOS)
    a = np.asarray(crop).astype(np.float32)
    if mode == 'dark':
        lum = a.mean(2)
        alpha = np.clip((lum - thr) / soft, 0, 1)
    else:
        border = np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]])
        bg = np.median(border, 0)
        dist = np.sqrt(((a - bg) ** 2).sum(2))
        alpha = np.clip((dist - thr) / soft, 0, 1)
    m = UP + 1                       # the box's border lines on the crop's edges are not part of the picto
    alpha[:m] = 0; alpha[-m:] = 0; alpha[:, :m] = 0; alpha[:, -m:] = 0
    al = Image.fromarray((alpha * 255).astype(np.uint8))
    # keep only the largest blobs: a light opening then a soft blur
    al = al.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    rgba = np.dstack([a, np.asarray(al).astype(np.float32)]).astype(np.uint8)
    img = Image.fromarray(rgba)
    bb = img.getbbox()
    if bb:
        img = img.crop((max(0, bb[0]-2), max(0, bb[1]-2), min(img.size[0], bb[2]+2), min(img.size[1], bb[3]+2)))
    img.save(f'{out}/{name}.png')
    return img

made = []
made.append(disc('icon_hunger', 29.5, 593, 13.5))
made.append(disc('icon_thirst', 29.5, 620.5, 13.5))
made.append(disc('icon_stamina', 29.5, 649.5, 13.5))
made.append(keyed('icon_coin', (628, 664, 650, 682), 'dark', 70))
made.append(keyed('map_you', (1379, 826, 1395, 844), 'bg', 45))
made.append(keyed('map_village', (1379, 845, 1395, 863), 'bg', 45))
made.append(keyed('map_dungeon', (1379, 864, 1395, 883), 'bg', 45))
made.append(keyed('map_monster', (1379, 884, 1395, 902), 'bg', 45))
made.append(keyed('map_danger', (1379, 903, 1395, 921), 'bg', 45))
# construction categories (pictos engraved in the tab boxes)
made.append(keyed('build_structure', (24, 744, 48, 766), 'dark', 62, 28))
made.append(keyed('build_defense', (25, 776, 48, 799), 'dark', 62, 28))
made.append(keyed('build_decoration', (25, 808, 48, 832), 'dark', 62, 28))
made.append(keyed('build_special', (25, 842, 48, 864), 'dark', 62, 28))

# preview: each picto on dark and light backgrounds, x2
W = sum(m.size[0] * 2 + 10 for m in made) + 10
H = max(m.size[1] for m in made) * 2 + 20
pv = Image.new('RGB', (W, H * 2), (30, 24, 18))
pv.paste((200, 180, 140), (0, H, W, H * 2))
x = 10
for m in made:
    m2 = m.resize((m.size[0]*2, m.size[1]*2), Image.LANCZOS)
    pv.paste(m2, (x, 10), m2); pv.paste(m2, (x, H + 10), m2)
    x += m2.size[0] + 10
pv.save(prev)

# ---------------------------------------------------------------- separator (the mockup's gold, drawn x4 then reduced)
def separator(w=640, h=20, ss=4):
    W, H = w * ss, h * ss
    x = (np.arange(W) + .5) / W            # 0..1
    fade = np.clip(np.minimum(x, 1 - x) / 0.32, 0, 1) ** 1.4
    img = np.zeros((H, W, 4), np.float32)
    cy = H / 2
    hi = np.array([232, 178, 82]); mid = np.array([201, 147, 62]); lo = np.array([120, 75, 25])
    def band(y0, y1, col, a):
        img[int(y0):int(y1), :, :3] = col
        img[int(y0):int(y1), :, 3] = np.maximum(img[int(y0):int(y1), :, 3], a * fade * 255)
    band(cy + 1.0*ss, cy + 2.0*ss, np.array([10, 6, 3]), 0.65)   # dark groove below
    band(cy - 1.0*ss, cy + 0.0*ss, hi, 1.0)                      # bright rule
    band(cy + 0.0*ss, cy + 1.0*ss, mid, 1.0)
    line = Image.fromarray(img.astype(np.uint8)).resize((w, h), Image.LANCZOS)
    line.save(f'{out}/separator.png')

    # the gem: a gold diamond with a dark outline and a light facet
    g = 22 * ss
    yy, xx = np.mgrid[0:g, 0:g] + .5
    c = g / 2
    d = (np.abs(xx - c) + np.abs(yy - c)) / c        # 1 = edge
    gem = np.zeros((g, g, 4), np.float32)
    outer = d < 0.98; inner = d < 0.72; core = d < 0.40
    gem[outer] = [30, 16, 6, 235]
    t = np.clip((yy - c) / c * .5 + .5, 0, 1)[..., None]   # top light, bottom dark
    gem[inner, :3] = (hi * (1 - t) + lo * t)[inner]; gem[inner, 3] = 255
    light = inner & (xx < c) & (yy < c)
    gem[light, :3] = gem[light, :3] * .55 + np.array([255, 226, 160]) * .45
    gem[core, :3] = gem[core, :3] * .6 + mid * .4
    Image.fromarray(gem.astype(np.uint8)).resize((22, 22), Image.LANCZOS).save(f'{out}/separator_gem.png')
    return line

sep = separator()
pv2 = Image.new('RGB', (680, 80), (30, 24, 18)); pv2.paste((60, 48, 38), (0, 40, 680, 80))
gem = Image.open(f'{out}/separator_gem.png')
for yo in (10, 50):
    pv2.paste(sep, (20, yo), sep); pv2.paste(gem, (340 - 11, yo - 1), gem)
pv2.resize((1360, 160), Image.LANCZOS).save(prev.replace('.png', '_sep.png'))
