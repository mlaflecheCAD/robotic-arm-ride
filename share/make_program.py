"""Ride program outputs from ride_program.json: KRL .src (KUKA KSS) + Ride Program PDF with renders."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import json, matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.backends.backend_pdf import PdfPages
from PIL import Image
import numpy as np
P = json.load(open(f"{ROOT}/data/ride_program.json"))
VMAX = [80, 75, 70, 70, 70, 110]          # deg/s (Spez KR 600 FORTEC)
SEG_T = {"LOAD": 6, "LIFT": 4, "SWING LEFT": 4, "DIVE": 3.5, "INVERSION": 4, "SIDE ROLL": 3, "SWING RIGHT": 4, "UNLOAD": 6}
names = [s["name"] for s in P]
# ---- KRL ----
L = ["&ACCESS RVP", "&REL 1", "DEF ROBOTIC_ARM_RIDE( )", "; 6-Axis Robotic Arm Ride program - KUKA KR 600 R2830 F + Ride Gondola (531 kg payload)",
     "; generated from ride_program.json (Onshape doc fdb55a12, v0.8). Axis values = KUKA axis angles (deg).",
     "; Safety: F-CPU permissives on $IN[] via PROFIsafe; SafeOperation cartesian workspace + velocity monitoring active.",
     "; Load data: TOOL_DATA[1] = gondola + 2 patrons (verify with KUKA.Load before commissioning).", "",
     "DECL E6AXIS XP_" + " ; positions", ]
L = L[:-1]
for s in P:
    if s["name"] == "UNLOAD": continue
    a = s["kuka"]
    L.append(f"DECL E6AXIS XP_{s['name'].replace(' ', '_')} = {{A1 {a[0]:.1f}, A2 {a[1]:.1f}, A3 {a[2]:.1f}, A4 {a[3]:.1f}, A5 {a[4]:.1f}, A6 {a[5]:.1f}, E1 0.0, E2 0.0, E3 0.0, E4 0.0, E5 0.0, E6 0.0}}")
L += ["", "INI", "BAS(#INITMOV, 0)", "$TOOL = TOOL_DATA[1]", "$LOAD = LOAD_DATA[1]", "$APO.CPTP = 30", "",
      "PTP XP_HOME", "PTP XP_LOAD", "", "LOOP"]
prev = next(s for s in P if s["name"] == "LOAD")
seq = [s for s in P if s["name"] not in ("HOME", "LOAD")]
L += ["  ; --- station: wait for unload / load, restraints locked, gate closed, two-hand dispatch ---",
      "  WAIT FOR $IN[101] AND $IN[102] AND $IN[103]   ; restraints locked (K3), gate closed (K2), dispatch permissive (F-CPU)"]
rows = []
for s in seq:
    d = np.abs(np.array(s["kuka"]) - np.array(prev["kuka"]))
    T = SEG_T.get(s["name"], 4)
    pct = [min(100, max(5, round(d[k] / T / VMAX[k] * 100))) for k in range(6)]
    tmin = max(d[k] / VMAX[k] for k in range(6))
    rows.append((s["name"], T, tmin, pct))
    nm = s["name"].replace(" ", "_")
    L.append(f"  ; {s['desc']}")
    for k in range(6): L.append(f"  $VEL_AXIS[{k + 1}] = {pct[k]}")
    L.append(f"  PTP XP_{'LOAD' if nm == 'UNLOAD' else nm}{' C_PTP' if s['name'] not in ('UNLOAD', 'INVERSION') else ''}")
    if s["hold"] and s["name"] not in ("UNLOAD",):
        L.append(f"  WAIT SEC {s['hold']:.1f}")
    prev = s
L += ["  WAIT FOR $IN[104]   ; standstill monitored -> F-CPU releases restraint unlock (S4)", "ENDLOOP", "END"]
open(f"{ROOT}/share/ROBOTIC_ARM_RIDE.src", "w").write("\n".join(L) + "\n")
# ---- PDF ----
OUT = f"{ROOT}/share/6-Axis Robotic Arm Ride Program.pdf"
def img(i, s):
    import glob
    f = glob.glob(f"{ROOT}/share/program/{i:02d}_{s['name'].replace(' ', '_')}.png")
    if not f: return None
    im = Image.open(f[0]).convert("RGBA"); bg = Image.new("RGBA", im.size, "white"); bg.alpha_composite(im); return bg.convert("RGB")
with PdfPages(OUT) as pdf:
    fig = plt.figure(figsize=(16.54, 11.69)); ax = fig.add_axes([0, 0, 1, 1]); ax.axis("off")
    ax.text(0.04, 0.94, "6-AXIS ROBOTIC ARM RIDE PROGRAM - KUKA KR 600 R2830 F", fontsize=20, weight="bold")
    ax.text(0.04, 0.905, "Named positions in the Onshape assembly '6-Axis Robotic Arm Ride' = the program points below. KUKA axis angles; Onshape mate value = sign x (KUKA - mastering), sign (-1,-1,-1,-1,-1,+1), mastering A2 -90 / A3 +90.", fontsize=9)
    hdr = ["Step", "Named position", "A1", "A2", "A3", "A4", "A5", "A6", "Flange x, y, z (m)", "Gondola up", "Min z (m)", "Hold s", "Description"]
    xs = [0.04, 0.07, 0.17, 0.21, 0.25, 0.29, 0.33, 0.37, 0.42, 0.53, 0.61, 0.66, 0.70]
    for x, h in zip(xs, hdr): ax.text(x, 0.86, h, fontsize=8.5, weight="bold")
    for i, s in enumerate(P):
        y = 0.83 - i * 0.035
        v = [str(i + 1), s["name"]] + [f"{a:.0f}" for a in s["kuka"]] + [", ".join(f"{c:.2f}" for c in s["flange"]), ", ".join(f"{c:.1f}" for c in s["up"]), f"{s['minz']:.2f}", f"{s['hold']:g}", s["desc"]]
        for x, t in zip(xs, v): ax.text(x, y, t, fontsize=7.5)
    ax.text(0.04, 0.47, "SEGMENT TIMING (axis speed % of KUKA maximum, from the segment time)", fontsize=11, weight="bold")
    for i, (n, T, tmin, pct) in enumerate(rows):
        ax.text(0.04, 0.44 - i * 0.03, f"to {n:12s}  {T:4.1f} s  (fastest possible {tmin:4.1f} s)   $VEL_AXIS A1-A6 = {pct}", fontsize=8, family="monospace")
    ax.text(0.04, 0.17, "Checks: every point inside the KUKA axis ranges; gondola (capsule r 1.0 m, fins 1.35 m) stays >= 0.10 m above the floor; LOAD keeps the riders level at the platform.\n"
            "Dynamic loads of this program are to be re-run in MuJoCo / Isaac Sim with the real KUKA links before commissioning (v0.5 massing results: rider peak 1.7 g).\n"
            "KRL: share/ROBOTIC_ARM_RIDE.src (tab) - PTP E6AXIS points, $VEL_AXIS per segment, C_PTP blending except at the inversion hold and the station.", fontsize=8.5)
    pdf.savefig(fig); plt.close(fig)
    real = [(i, s) for i, s in enumerate(P) if s["name"] != "UNLOAD"]
    for pg in range(0, len(real), 4):
        fig = plt.figure(figsize=(16.54, 11.69))
        for j, (i, s) in enumerate(real[pg:pg + 4]):
            ax = fig.add_axes([0.03 + (j % 2) * 0.49, 0.52 - (j // 2) * 0.48, 0.45, 0.40]); ax.axis("off")
            im = img(i, s)
            if im is not None: ax.imshow(im)
            fig.text(0.03 + (j % 2) * 0.49, 0.93 - (j // 2) * 0.48, f"{i + 1}. {s['name']}   KUKA A1-A6 = {[round(a) for a in s['kuka']]}", fontsize=11, weight="bold")
            fig.text(0.03 + (j % 2) * 0.49, 0.915 - (j // 2) * 0.48, s["desc"], fontsize=8.5)
        pdf.savefig(fig); plt.close(fig)
    fig = plt.figure(figsize=(16.54, 11.69)); ax = fig.add_axes([0, 0, 1, 1]); ax.axis("off")
    ax.text(0.04, 0.96, "KRL LISTING - ROBOTIC_ARM_RIDE.src", fontsize=14, weight="bold")
    src = open(f"{ROOT}/share/ROBOTIC_ARM_RIDE.src").read().splitlines()
    for i, ln in enumerate(src[:120]):
        ax.text(0.04 + (i // 62) * 0.48, 0.93 - (i % 62) * 0.0145, ln[:95], fontsize=6.2, family="monospace")
    pdf.savefig(fig); plt.close(fig)
print(OUT)
