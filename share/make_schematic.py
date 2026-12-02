"""6-Axis Robotic Arm Ride control schematic (3 sheets): power single-line, safety circuits, network. Tags match the Ride Control System feature."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.backends.backend_pdf import PdfPages
from matplotlib.patches import FancyBboxPatch

OUT = f"{ROOT}/share/6-Axis Robotic Arm Ride Control Schematic.pdf"
C = {"P": "#e8f0fb", "K": "#fff4d6", "S": "#fde2e2", "F": "#e6f5e6", "N": "#eeeeee"}

def sheet(pdf, title, no, draw):
    fig, ax = plt.subplots(figsize=(16.5, 11.7))  # A3 landscape
    ax.set_xlim(0, 420); ax.set_ylim(0, 297); ax.axis("off")
    ax.add_patch(plt.Rectangle((5, 5), 410, 287, fill=False, lw=1.5))
    ax.add_patch(plt.Rectangle((290, 5), 125, 28, fill=False, lw=1))
    ax.text(293, 26, "6-AXIS ROBOTIC ARM RIDE - CONTROL SCHEMATIC", fontsize=10, weight="bold")
    ax.text(293, 19, title, fontsize=9)
    ax.text(293, 12, f"Sheet {no} of 3   |   v0.6  2026-10-08   |   doc fdb55a12", fontsize=7.5)
    ax.text(293, 7.5, "Concept schematic - for design review, not for wiring", fontsize=7, style="italic", color="#a00")
    draw(ax)
    pdf.savefig(fig); plt.close(fig)

def box(ax, x, y, w, h, tag, text, kind="N"):
    ax.add_patch(FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.6", fc=C[kind], ec="#333", lw=1))
    ax.text(x + w / 2, y + h - 4, tag, ha="center", va="top", fontsize=8.5, weight="bold")
    ax.text(x + w / 2, y + h / 2 - 2, text, ha="center", va="center", fontsize=6.8, wrap=True)
    return (x, y, w, h)

def line(ax, pts, lab=None, color="#222", lw=1.2, ls="-"):
    xs, ys = zip(*pts); ax.plot(xs, ys, color=color, lw=lw, ls=ls)
    if lab:
        mx = (pts[0][0] + pts[-1][0]) / 2; my = (pts[0][1] + pts[-1][1]) / 2
        ax.text(mx, my + 1.5, lab, fontsize=6.3, ha="center", color=color, backgroundcolor="white")

def power(ax):
    ax.text(15, 280, "1  POWER DISTRIBUTION - SINGLE LINE (IEC 60204-1)", fontsize=12, weight="bold")
    box(ax, 15, 230, 50, 30, "SUPPLY", "400 VAC 3ph + PE\n50/60 Hz, TN-S\nfrom site distribution", "N")
    box(ax, 85, 230, 45, 30, "Q0", "Main disconnect\nlockable, door-\ninterlocked (A20)", "S")
    line(ax, [(65, 245), (85, 245)], "3L+PE")
    box(ax, 150, 250, 50, 22, "F1-F3", "MCB 3p - KR C5 feed\n(per KUKA spec)", "N")
    box(ax, 150, 222, 50, 22, "F4", "MCB 1p - G1 PSU", "N")
    box(ax, 150, 194, 50, 22, "F5-F6", "MCB - cabinet fan,\nlight, sockets", "N")
    for y in (261, 233, 205): line(ax, [(130, 245), (140, 245), (140, y), (150, y)])
    box(ax, 220, 248, 50, 26, "KM1 / KM2", "Safety contactors\n(redundant) - drive\npower enable", "K")
    line(ax, [(200, 261), (220, 261)])
    box(ax, 290, 240, 60, 40, "A10  KUKA KR C5", "Robot controller\nX1 power 400 VAC\nX11 / PROFIsafe safety\nX69 smartPAD (A11)", "P")
    line(ax, [(270, 261), (290, 261)], "X1")
    box(ax, 365, 240, 40, 40, "M1-M6", "KR 600 R2830 F\naxis motors A1-A6\n(motor cables\nX20.1 / X20.4)", "P")
    line(ax, [(350, 260), (365, 260)], "X20-X30")
    box(ax, 220, 215, 50, 26, "G1", "PSU 24 VDC 20 A\n(control + safety I/O)", "N")
    line(ax, [(200, 233), (220, 233)])
    line(ax, [(270, 228), (282, 228), (282, 180)], "24 VDC")
    box(ax, 240, 150, 85, 30, "24 VDC bus", "K1 F-CPU, K2-K5 I/O, X10 switch,\nA31 HMI, H1 stack light, field devices", "K")
    box(ax, 15, 150, 120, 50, "NOTES", "- Protective bonding of pedestal, robot base, cabinet\n  and console to site earth (IEC 60204-1 sec. 8).\n- Robot drive power removed by KR C5 safe\n  operation + external KM1/KM2 (STOP 0).\n- Cable route robot -> cabinet through pedestal\n  center bore 420 mm and floor duct.\n- Max robot cable length 50 m (KUKA).", "N")

def safety(ax):
    ax.text(15, 280, "2  SAFETY FUNCTIONS - ISO 13849-1 PL e / Cat. 4, IEC 62061 SIL 3, EN 13814 / ASTM F2291", fontsize=12, weight="bold")
    devs = [("S0", "E-stop console\n2 NC latching"), ("S11", "E-stop platform 1\n2 NC"), ("S12", "E-stop platform 2\n2 NC"),
            ("A11", "smartPAD E-stop\n+ enabling (KUKA)"), ("B1", "Exit gate interlock\nguard locking, 2 ch"),
            ("B11-B12", "Restraint seat 1\nlocked, 2 ch + bar"), ("B21-B22", "Restraint seat 2\nlocked, 2 ch + bar"),
            ("S1 + S2", "Two-hand DISPATCH\n(IEC 60204 type IIIC)"), ("S3", "RIDE STOP\ncontrolled STOP 1"), ("S4 / S5", "Restraint key /\nmode AUTO-MAINT")]
    y = 255
    for tag, t in devs:
        box(ax, 15, y, 55, 17, tag, t, "S" if tag.startswith(("S0", "S1", "A11")) else "F")
        line(ax, [(70, y + 11), (120, y + 11)], color="#c00"); line(ax, [(70, y + 6), (120, y + 6)], color="#06c")
        y -= 23
    ax.text(78, 276, "ch A (red) / ch B (blue), cross-monitored, test pulses", fontsize=6.5)
    box(ax, 120, 40, 70, 232, "K1-K4  SAFETY PLC", "F-CPU + F-DI / F-DQ\n\nSafety functions:\nSF1 E-stop -> STOP 0\nSF2 Ride stop -> STOP 1\nSF3 Gate open -> no dispatch,\n      STOP 1 if open in cycle\nSF4 Restraints not locked ->\n      no dispatch, STOP 1\nSF5 Two-hand dispatch\n      permissive\nSF6 Mode MAINT -> T1\n      reduced speed (KUKA)\nSF7 Restraint unlock only\n      at station + robot\n      at load pose + standstill\n\nK10 safety relay backup\non E-stop loop", "K")
    box(ax, 225, 200, 80, 60, "A10  KR C5 SafeOperation", "PROFIsafe (via X10)\n- safe stop 0 / 1 / 2\n- safe zones / cartesian\n  workspace (envelope)\n- safe velocity monitor\n- safe tool (gondola)\n- brake test", "P")
    line(ax, [(190, 230), (225, 230)], "PROFIsafe", color="#070")
    box(ax, 225, 120, 80, 50, "KM1 / KM2", "Redundant safety contactors\nF-DQ controlled, feedback\n(EDM) into F-DI", "K")
    line(ax, [(190, 145), (225, 145)], "F-DQ 0/1")
    box(ax, 225, 50, 80, 50, "Y11-Y22", "Restraint lock valves /\nactuators seats 1-2\n(fail-safe locked,\nde-energize to lock)", "F")
    line(ax, [(190, 75), (225, 75)], "F-DQ 2/3")
    box(ax, 325, 120, 85, 140, "STOP CATEGORIES", "IEC 60204-1 sec. 9.2.2\n\nSTOP 0: drive power off\n  immediately (E-stop)\n\nSTOP 1: controlled ramp on\n  path, then power off\n  (ride stop, gate, restraint)\n  -> gondola E-stop load\n  factor 2.0 g (Ride Gondola)\n\nSTOP 2: controlled stop,\n  power kept (pause at\n  station)", "N")
    box(ax, 325, 45, 85, 60, "RESTRAINT (F2291 Class 5)", "Over-shoulder restraint\nper seat, 2 independent\nlock sensors, positive\nlocking, manual release\nonly at station", "N")

def network(ax):
    ax.text(15, 280, "3  CONTROL NETWORK - PROFINET / PROFIsafe", fontsize=12, weight="bold")
    box(ax, 170, 210, 80, 35, "X10", "PROFINET managed switch\n8 port (cabinet A20)", "N")
    nodes = [(20, 130, "K1", "Safety PLC F-CPU\nPROFINET IO controller", "K"), (110, 130, "A10", "KUKA KR C5\nPROFINET device +\nPROFIsafe (KUKA.PROFINET)", "P"),
             (200, 130, "A31", "HMI 15 in\nride status / faults /\nride cycle counter", "N"), (290, 130, "K2-K5", "F-DI / F-DQ / DIO\n(backplane of K1)", "K"),
             (20, 40, "A11", "smartPAD-2\n(KR C5 X19)", "P"), (110, 40, "Gondola I/O", "Restraint sensors B11-B22\nvia robot dress pack\nIP67 F-DI module on A6", "F"),
             (200, 40, "Eng. port", "Maintenance laptop\n(KUKA WorkVisual,\nPLC IDE) - locked", "N"), (290, 40, "Site / SCADA", "Park ride monitoring\n(read only, firewall)", "N")]
    for x, y, tag, t, k in nodes:
        box(ax, x, y, 75, 40, tag, t, k)
    for x, y, *_ in nodes[:4]:
        line(ax, [(x + 37, y + 40), (x + 37, 195), (210, 195), (210, 210)], color="#070")
    line(ax, [(57, 80), (57, 130)], "X19")
    line(ax, [(147, 80), (147, 130)], "PROFIsafe via\nA1-A6 dress pack", color="#070")
    line(ax, [(237, 80), (250, 195)], color="#070", ls="--")
    line(ax, [(327, 80), (327, 110), (250, 110), (250, 210)], "firewall", color="#888", ls="--")
    box(ax, 15, 210, 140, 55, "CYCLE (AUTO)", "1 Load: robot at load pose, standstill monitored\n2 Restraints locked (B11-B22) + gate closed (B1)\n3 Two-hand DISPATCH S1+S2 -> F-CPU permissive\n4 KR C5 runs ride program (MuJoCo-verified,\n   1.7 g peak, inversion 10.5 s hold)\n5 Return to load pose -> restraint unlock (S4)", "N")
    box(ax, 270, 210, 140, 55, "STANDARDS", "ASTM F2291 / F1193 / F770  - ride design + ops\nEN 13814-1/-2  - fairground + amusement park\nISO 10218-1/-2  - industrial robots (base robot)\nISO 13849-1 / IEC 62061  - safety functions\nIEC 60204-1  - electrical equipment of machines", "N")

with PdfPages(OUT) as pdf:
    sheet(pdf, "Sheet 1 - Power distribution (single line)", 1, power)
    sheet(pdf, "Sheet 2 - Safety circuits and stop categories", 2, safety)
    sheet(pdf, "Sheet 3 - Control network and ride cycle", 3, network)
print(OUT)
