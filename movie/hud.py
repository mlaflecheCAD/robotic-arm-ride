"""Composite the ride-data HUD onto rendered frames (live g-force strip charts, speed/height, axis bars, onboard PIP).
  python hud.py FRAMEDIR [OUTDIR]   reads main_#####.jpg (+ pip_#####.jpg) and traj.json -> OUTDIR/h_#####.jpg"""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, os, json, glob, numpy as np
from PIL import Image, ImageDraw, ImageFont
R = f"{ROOT}/movie/"
src = sys.argv[1]; out = sys.argv[2] if len(sys.argv) > 2 else src + "_hud"; os.makedirs(out, exist_ok=True)
J = json.load(open(R + "traj.json")); C = json.load(open(R + "cams.json"))
t = np.array(J["t"]); S = J["seats"]["1"]; S2 = J["seats"]["2"]; K = np.array(J["kuka"])
ev = J["events"]
def font(sz, bold=False):
    for f in (["/System/Library/Fonts/SFNSMono.ttf"] if sz < 0 else []) + ["/System/Library/Fonts/SFNS.ttf", "/System/Library/Fonts/Helvetica.ttc"]:
        try: return ImageFont.truetype(f, abs(sz))
        except Exception: pass
    return ImageFont.load_default()
F48, F30, F24, F20, F17 = font(48), font(30), font(24), font(20), font(17)
W, H = 1920, 1080
CH = [("Gz", "vertical (eyeballs down +)", (255, 196, 60)), ("Gx", "fore-aft (eyeballs in +)", (90, 200, 255)), ("Gy", "lateral (right +)", (150, 235, 150))]
LIM = {"Gz": (-1.5, 2.0), "Gx": (-1.5, 1.5), "Gy": (-1.5, 1.5)}
PX, PY, PW, PHh = W - 640, 40, 540, 150                      # chart panel
def ypix(v, lo, hi, y0): return y0 + PHh - (v - lo) / (hi - lo) * PHh
# pre-render static chart backgrounds (full-ride trace dimmed)
bg = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(bg)
d.rounded_rectangle((PX - 20, PY - 20, W - 20, PY + 3 * (PHh + 46) + 10), 20, fill=(8, 14, 24, 165))
xs = PX + (t / t[-1]) * PW
for c, (key, lab, col) in enumerate(CH):
    y0 = PY + 30 + c * (PHh + 46); lo, hi = LIM[key]
    d.text((PX, y0 - 28), f"{key}  {lab}", font=F20, fill=(220, 228, 240, 255))
    for g in np.arange(np.ceil(lo), hi + 0.01, 0.5):
        yy = ypix(g, lo, hi, y0); d.line((PX, yy, PX + PW, yy), fill=(255, 255, 255, 70 if g == 0 else 28), width=1)
        if g == int(g): d.text((PX + PW + 4, yy - 9), f"{g:+.0f}", font=F17, fill=(200, 200, 200, 160))
    pts = list(zip(xs, ypix(np.array(S[key]), lo, hi, y0))); d.line(pts, fill=col[:3] + (70,), width=2)
for te, nm in ev:                                           # event ticks on the bottom chart
    x = PX + te / t[-1] * PW; d.line((x, PY + 10, x, PY + 3 * (PHh + 46) - 10), fill=(255, 255, 255, 30), width=1)
d.text((40, H - 46), "Onshape model (RC-000, wiring hidden)  |  KUKA KR 600 R2830 F ride program  |  Isaac Sim RTX  |  rider g from kinematics @ dummy chest", font=F17, fill=(255, 255, 255, 170))
def event_at(tt):
    name = ev[0][1]
    for te, nm in ev:
        if tt >= te - 1e-6: name = nm
    return name
files = sorted(glob.glob(os.path.join(src, "main_*.jpg")))
for fp in files:
    i = int(fp[-9:-4]); tt = t[min(i, len(t) - 1)]
    im = Image.open(fp).convert("RGBA").resize((W, H))
    ov = bg.copy(); dr = ImageDraw.Draw(ov)
    # live traces up to now + cursor dots
    n = min(i, len(t) - 1) + 1
    for c, (key, lab, col) in enumerate(CH):
        y0 = PY + 30 + c * (PHh + 46); lo, hi = LIM[key]; v = np.array(S[key][:n])
        if n > 1: dr.line(list(zip(xs[:n], ypix(v, lo, hi, y0))), fill=col + (255,), width=3)
        x, y = xs[n - 1], ypix(v[-1], lo, hi, y0); dr.ellipse((x - 6, y - 6, x + 6, y + 6), fill=col + (255,))
        dr.text((PX + PW - 120, y0 - 30), f"{v[-1]:+.2f} g", font=F24, fill=col + (255,))
    # left info block
    dr.rounded_rectangle((40, 40, 560, 330), 20, fill=(8, 14, 24, 165))
    dr.text((66, 56), "6-AXIS ROBOTIC ARM RIDE - ride cycle test", font=F24, fill=(200, 225, 255, 255))
    dr.text((66, 92), event_at(tt), font=F30, fill=(255, 255, 255, 255))
    g = S["g"][n - 1]; v = S["v"][n - 1]; z = S["z"][n - 1]
    dr.text((66, 140), f"{g:4.2f} g", font=F48, fill=(255, 205, 90, 255)); dr.text((250, 162), "resultant, dummy 1", font=F20, fill=(220, 220, 220, 230))
    dr.text((66, 208), f"{v:4.2f} m/s", font=F30, fill=(255, 255, 255, 255)); dr.text((260, 208), f"{z:4.2f} m high", font=F30, fill=(255, 255, 255, 255))
    inv = S["Gz"][n - 1] < -0.5
    dr.text((66, 254), f"t {tt:5.1f} / {t[-1]:.0f} s" + ("     INVERTED" if inv else ""), font=F24, fill=(255, 120, 120, 255) if inv else (220, 230, 240, 255))
    dr.rounded_rectangle((66, 296, 534, 306), 5, fill=(255, 255, 255, 60)); dr.rounded_rectangle((66, 296, 66 + 468 * tt / t[-1], 306), 5, fill=(90, 190, 255, 230))
    # axis bars (KUKA A1..A6 vs range)
    dr.rounded_rectangle((40, 350, 560, 600), 20, fill=(8, 14, 24, 165))
    dr.text((66, 362), "KUKA axis angles", font=F20, fill=(200, 225, 255, 255))
    LIMS = [(-185, 185), (-130, 20), (-100, 144), (-350, 350), (-120, 120), (-350, 350)]
    for k in range(6):
        y = 398 + k * 32; lo, hi = LIMS[k]; a = K[n - 1][k]; x0, x1 = 120, 470
        dr.text((66, y - 4), f"A{k + 1}", font=F20, fill=(230, 230, 230, 255))
        dr.rounded_rectangle((x0, y + 2, x1, y + 16), 7, fill=(255, 255, 255, 45))
        zx = x0 + (0 - lo) / (hi - lo) * (x1 - x0); ax = x0 + (a - lo) / (hi - lo) * (x1 - x0)
        dr.rounded_rectangle((min(zx, ax), y + 2, max(zx, ax) + 1, y + 16), 7, fill=(255, 140, 40, 230))
        dr.text((x1 + 10, y - 4), f"{a:+5.0f}°", font=F20, fill=(255, 255, 255, 255))
    # PIP onboard
    pp = os.path.join(src, f"pip_{i:05d}.jpg")
    if os.path.exists(pp):
        pip = Image.open(pp).convert("RGBA").resize((576, 324)); x0, y0 = W - 620, H - 400
        dr.rounded_rectangle((x0 - 6, y0 - 34, x0 + 582, y0 + 330), 14, fill=(8, 14, 24, 200))
        dr.text((x0 + 6, y0 - 30), "ONBOARD  -  test dummies (Hybrid III style, seats 1-2)", font=F17, fill=(220, 230, 240, 255))
        ov.alpha_composite(pip, (x0, y0))
    Image.alpha_composite(im, ov).convert("RGB").save(os.path.join(out, f"h_{i:05d}.jpg"), quality=92)
print("hud", len(files), "->", out)
