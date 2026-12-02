"""Ride-data HUD for the golden-hour cuts.  python hud2.py SET   (SET = golden | vertical | pov | slowmo)
Reads camsets/SET.json (per-frame ride time t), frames/SET/main_#####.jpg (+ pip), traj.json -> frames/SET_hud/h_#####.jpg"""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, os, json, numpy as np
from PIL import Image, ImageDraw, ImageFont
R = f"{ROOT}/movie/"
SET = sys.argv[1]; CS = json.load(open(R + f"camsets/{SET}.json"))
src, out = R + f"frames/{SET}", R + f"frames/{SET}_hud"; os.makedirs(out, exist_ok=True)
J = json.load(open(R + "traj.json")); t = np.array(J["t"]); S = J["seats"]["1"]; K = np.array(J["kuka"]); ev = J["events"]
def at(arr, tt): return float(np.interp(tt, t, arr))
def font(sz):
    for f in ["/System/Library/Fonts/SFNS.ttf", "/System/Library/Fonts/Helvetica.ttc"]:
        try: return ImageFont.truetype(f, sz)
        except Exception: pass
    return ImageFont.load_default()
F = {s: font(s) for s in (17, 20, 24, 30, 40, 48, 64, 84)}
CH = [("Gz", "vertical (eyeballs down +)", (255, 196, 60)), ("Gx", "fore-aft (eyeballs in +)", (90, 200, 255)), ("Gy", "lateral (right +)", (150, 235, 150))]
LIM = {"Gz": (-1.5, 2.0), "Gx": (-1.5, 1.5), "Gy": (-1.5, 1.5)}
PANEL = (8, 14, 24, 165)
LIMS = [(-185, 185), (-130, 20), (-100, 144), (-350, 350), (-120, 120), (-350, 350)]
def event_at(tt):
    nm = ev[0][1]
    for te, n in ev:
        if tt >= te - 1e-6: nm = n
    return nm
def charts(d, x0, y0, w, h, gap, tt, live=True, labels=True):
    """Three stacked strip charts; dim full trace, bright trace up to tt, cursor + value."""
    xs = x0 + t / t[-1] * w; n = int(np.searchsorted(t, tt, side="right"))
    for c, (key, lab, col) in enumerate(CH):
        yy0 = y0 + c * (h + gap); lo, hi = LIM[key]; v = np.array(S[key])
        yp = lambda val: yy0 + h - (val - lo) / (hi - lo) * h
        if labels: d.text((x0, yy0 - 28), f"{key}  {lab}", font=F[20], fill=(220, 228, 240, 255))
        for g in np.arange(np.ceil(lo), hi + 0.01, 0.5):
            d.line((x0, yp(g), x0 + w, yp(g)), fill=(255, 255, 255, 70 if g == 0 else 26), width=1)
            if g == int(g): d.text((x0 + w + 6, yp(g) - 10), f"{g:+.0f}", font=F[17], fill=(200, 200, 200, 170))
        for te, _ in ev: d.line((x0 + te / t[-1] * w, yy0, x0 + te / t[-1] * w, yy0 + h), fill=(255, 255, 255, 22))
        d.line(list(zip(xs, yp(v))), fill=col + (70,), width=2)
        if n > 1: d.line(list(zip(xs[:n], yp(v[:n]))), fill=col + (255,), width=3)
        cur = at(v, tt); cx = x0 + tt / t[-1] * w; d.ellipse((cx - 6, yp(cur) - 6, cx + 6, yp(cur) + 6), fill=col + (255,))
        d.text((x0 + w - 130, yy0 - 32), f"{cur:+.2f} g", font=F[24], fill=col + (255,))
def info(d, x, y, w, tt, title="6-AXIS ROBOTIC ARM RIDE - ride cycle test"):
    d.rounded_rectangle((x, y, x + w, y + 290), 20, fill=PANEL)
    d.text((x + 26, y + 16), title, font=F[24], fill=(200, 225, 255, 255))
    d.text((x + 26, y + 52), event_at(tt), font=F[30], fill=(255, 255, 255, 255))
    d.text((x + 26, y + 100), f"{at(S['g'], tt):4.2f} g", font=F[48], fill=(255, 205, 90, 255))
    d.text((x + 210, y + 122), "resultant, dummy 1", font=F[20], fill=(220, 220, 220, 230))
    d.text((x + 26, y + 168), f"{at(S['v'], tt):4.2f} m/s", font=F[30], fill=(255, 255, 255, 255))
    d.text((x + 220, y + 168), f"{at(S['z'], tt):4.2f} m high", font=F[30], fill=(255, 255, 255, 255))
    inv = at(S["Gz"], tt) < -0.5
    d.text((x + 26, y + 214), f"t {tt:5.1f} / {t[-1]:.0f} s" + ("     INVERTED" if inv else ""), font=F[24], fill=(255, 120, 120, 255) if inv else (220, 230, 240, 255))
    d.rounded_rectangle((x + 26, y + 256, x + w - 26, y + 266), 5, fill=(255, 255, 255, 60))
    d.rounded_rectangle((x + 26, y + 256, x + 26 + (w - 52) * tt / t[-1], y + 266), 5, fill=(90, 190, 255, 230))
def axes(d, x, y, tt):
    d.rounded_rectangle((x, y, x + 520, y + 250), 20, fill=PANEL); d.text((x + 26, y + 12), "KUKA axis angles", font=F[20], fill=(200, 225, 255, 255))
    for k in range(6):
        yy = y + 48 + k * 32; lo, hi = LIMS[k]; a = at(K[:, k], tt); x0, x1 = x + 80, x + 430
        d.text((x + 26, yy - 4), f"A{k + 1}", font=F[20], fill=(230, 230, 230, 255))
        d.rounded_rectangle((x0, yy + 2, x1, yy + 16), 7, fill=(255, 255, 255, 45))
        zx = x0 + (0 - lo) / (hi - lo) * (x1 - x0); ax = x0 + (a - lo) / (hi - lo) * (x1 - x0)
        d.rounded_rectangle((min(zx, ax), yy + 2, max(zx, ax) + 1, yy + 16), 7, fill=(255, 140, 40, 230))
        d.text((x1 + 10, yy - 4), f"{a:+5.0f}°", font=F[20], fill=(255, 255, 255, 255))
def pip(ov, d, path, x, y, w, label):
    if not os.path.exists(path): return
    p = Image.open(path).convert("RGBA").resize((w, w * 9 // 16)); h = w * 9 // 16
    d.rounded_rectangle((x - 6, y - 34, x + w + 6, y + h + 6), 14, fill=(8, 14, 24, 205)); d.text((x + 6, y - 30), label, font=F[17], fill=(220, 230, 240, 255))
    ov.alpha_composite(p, (x, y))
FOOT = "Onshape model RC-000 (wiring hidden)  |  KUKA KR 600 R2830 F ride program  |  Isaac Sim RTX  |  rider g from kinematics at dummy chest"
ONB = "ONBOARD  -  test dummies (Hybrid III style, seats 1-2)"
for i, fr in enumerate(CS["frames"]):
    fp = f"{src}/main_{i:05d}.jpg"
    if not os.path.exists(fp): continue
    tt = fr["t"]; im = Image.open(fp).convert("RGBA"); W, H = im.size
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    if SET in ("golden", "slowmo"):
        d.rounded_rectangle((W - 660, 20, W - 20, 650), 20, fill=PANEL); charts(d, W - 640, 70, 540, 150, 46, tt)
        info(d, 40, 40, 520, tt); axes(d, 40, 350, tt)
        pip(ov, d, f"{src}/pip_{i:05d}.jpg", W - 620, H - 380, 576, ONB)
        d.text((40, H - 46), FOOT, font=F[17], fill=(255, 255, 255, 170))
        if SET == "slowmo":
            d.rounded_rectangle((40, H - 150, 520, H - 70), 18, fill=(200, 40, 40, 210))
            d.text((66, H - 140), "4x  SLOW MOTION", font=F[48], fill=(255, 255, 255, 255))
    elif SET == "pov":
        info(d, 40, 40, 520, tt, title="RIDER POV  -  over dummy 1's shoulder")
        d.rounded_rectangle((W - 660, H - 560, W - 20, H - 60), 20, fill=PANEL); charts(d, W - 640, H - 510, 540, 120, 44, tt)
        d.text((40, H - 46), FOOT, font=F[17], fill=(255, 255, 255, 170))
    elif SET == "vertical":
        d.rounded_rectangle((30, 30, W - 30, 250), 24, fill=PANEL)
        d.text((60, 46), "6-AXIS ROBOTIC ARM RIDE  ride cycle test", font=F[30], fill=(200, 225, 255, 255))
        d.text((60, 92), event_at(tt), font=F[40], fill=(255, 255, 255, 255))
        d.text((60, 150), f"{at(S['g'], tt):4.2f} g", font=F[64], fill=(255, 205, 90, 255))
        inv = at(S["Gz"], tt) < -0.5
        d.text((380, 152), f"{at(S['v'], tt):4.2f} m/s    {at(S['z'], tt):3.1f} m high", font=F[30], fill=(255, 255, 255, 255))
        if inv: d.text((380, 196), "INVERTED", font=F[30], fill=(255, 120, 120, 255))
        pip(ov, d, f"{R}frames/golden/pip_{i:05d}.jpg", 60, 1000, 600, "ONBOARD  -  test dummies")
        d.rounded_rectangle((30, 1390, W - 30, H - 60), 24, fill=PANEL); charts(d, 60, 1440, W - 160, 100, 40, tt)
        d.text((40, H - 44), "Onshape  |  KUKA KR 600  |  Isaac Sim RTX", font=F[20], fill=(255, 255, 255, 180))
    Image.alpha_composite(im, ov).convert("RGB").save(f"{out}/h_{i:05d}.jpg", quality=92)
print("hud", SET, "->", out)
