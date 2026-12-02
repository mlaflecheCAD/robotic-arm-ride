"""6-Axis Robotic Arm Ride control system - complete schematic package (A3 landscape PDF), generated from model.py.
Sheets: cover + index + legend, 480 VAC power, 24 VDC distribution, one I/O sheet per module (traced to the field
device through terminals and cable cores), console / stations / robot interface, terminal strip diagrams, cable
schedule, wire lists, device lists (BOM), cabinet layout."""
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.backends.backend_pdf import PdfPages
from matplotlib.patches import FancyBboxPatch, Circle, Rectangle
import model as M
from collections import defaultdict

OUT = M.OUT + "/6-Axis Robotic Arm Ride Control Panel Schematic Package.pdf"
REV, DATE = "v0.7", "2026-10-08"
SHEETS = []          # (title, draw fn)
COLOR = {"Black": "#111", "Blue": "#1f4fd1", "White": "#888", "Orange": "#e07000", "Green": "#2a9d2a", "Red": "#c00"}

# ---------------- connectivity graph ----------------
G = defaultdict(list)          # node "REF:PIN" -> [(other, label, kind)]
def link(a, b, lab, kind):
    G[a].append((b, lab, kind)); G[b].append((a, lab, kind))
for enc, ws in M.W.items():
    for i, fr, fp, tr, tp, sty, sig in ws:
        link(f"{fr}:{fp}", f"{tr}:{tp}", i, ("wire", sty, sig))
for cid, n, fr, fp, tr, tp, sty, sig in M.CORES:
    link(f"{fr}:{fp}", f"{tr}:{tp}", f"{cid}/{n}", ("core", sty, sig))
TERMS = {r for r, d in M.DEV.items() if d[2] in ("TB_2_5", "TB_10", "TB_PE")}
for r in TERMS:
    q = int(M.DEV[r][4] or 0)
    for k in range(1, q + 1):
        link(f"{r}:{k}", f"{r}:{k}F", "", ("bridge", "", ""))

def trace(start):
    """Paths from a pin to device pins (stop at non-terminal refs other than the start ref)."""
    sref = start.split(":")[0]
    out, stack = [], [(start, [start], set([start]))]
    while stack:
        node, path, seen = stack.pop()
        for nb, lab, kind in G[node]:
            if nb in seen: continue
            ref = nb.split(":")[0]
            p2 = path + [(lab, kind), nb]
            if ref in TERMS:
                stack.append((nb, p2, seen | {nb}))
            elif ref != sref or len(path) > 1:
                out.append(p2)
    return out

# ---------------- drawing helpers ----------------
def frame(ax, title, no, total):
    ax.set_xlim(0, 420); ax.set_ylim(0, 297); ax.axis("off")
    ax.add_patch(Rectangle((5, 5), 410, 287, fill=False, lw=1.4))
    for i in range(1, 8):
        ax.text(5 + i * 410 / 8 - 25.6, 289, str(i), fontsize=6, color="#777")
    ax.add_patch(Rectangle((270, 5), 145, 30, fill=False, lw=1))
    for y in (25, 15): ax.plot([270, 415], [y, y], lw=0.5, color="#555")
    ax.plot([355, 355], [5, 25], lw=0.5, color="#555")
    ax.text(273, 28, "6-AXIS ROBOTIC ARM RIDE  -  RIDE CONTROL SYSTEM", fontsize=8.5, weight="bold")
    ax.text(273, 18.5, title, fontsize=8)
    ax.text(273, 9, f"Doc fdb55a12  |  {REV}  |  {DATE}", fontsize=6.5)
    ax.text(358, 18.5, f"Sheet {no} / {total}", fontsize=8, weight="bold")
    ax.text(358, 9, "Concept - for design review", fontsize=6, style="italic", color="#a00")

def bx(ax, x, y, w, h, t1, t2="", fc="#f3f3f3", fs=7):
    ax.add_patch(FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.4", fc=fc, ec="#333", lw=0.9))
    ax.text(x + w / 2, y + h - 2.5, t1, ha="center", va="top", fontsize=fs, weight="bold")
    if t2: ax.text(x + w / 2, y + h / 2 - 2, t2, ha="center", va="center", fontsize=fs - 1.3)

def wcol(sty):
    return COLOR.get(M.STY.get(sty, ("Black",))[0], "#111") if sty else "#111"

def sym(ax, x, y, kind, label=""):
    """Small IEC symbols at (x, y) on a horizontal line; returns right x."""
    if kind == "NC":
        ax.plot([x, x + 3], [y, y], c="k", lw=0.8); ax.plot([x + 3, x + 8], [y, y + 2.5], c="k", lw=0.8)
        ax.plot([x + 7.5, x + 7.5], [y, y + 3], c="k", lw=0.8); ax.plot([x + 8, x + 11], [y, y], c="k", lw=0.8); r = x + 11
    elif kind == "NO":
        ax.plot([x, x + 3], [y, y], c="k", lw=0.8); ax.plot([x + 3, x + 8], [y, y + 2.5], c="k", lw=0.8)
        ax.plot([x + 8, x + 11], [y, y], c="k", lw=0.8); r = x + 11
    elif kind == "COIL":
        ax.add_patch(Rectangle((x + 2, y - 2), 7, 4, fill=False, lw=0.8)); ax.plot([x, x + 2], [y, y], c="k", lw=0.8)
        ax.plot([x + 9, x + 11], [y, y], c="k", lw=0.8); r = x + 11
    elif kind == "LAMP":
        ax.add_patch(Circle((x + 5.5, y), 3, fill=False, lw=0.8)); ax.plot([x + 3.4, x + 7.6], [y - 2.1, y + 2.1], c="k", lw=0.6)
        ax.plot([x + 3.4, x + 7.6], [y + 2.1, y - 2.1], c="k", lw=0.6); r = x + 11
    elif kind == "VALVE":
        ax.add_patch(Rectangle((x + 2, y - 2), 7, 4, fill=False, lw=0.8)); ax.plot([x + 2, x + 9], [y - 2, y + 2], c="k", lw=0.6); r = x + 11
    else:
        ax.add_patch(Rectangle((x, y - 2.2), 11, 4.4, fill=False, lw=0.8, ls="--")); r = x + 11
    if label: ax.text(x + 5.5, y + 3.6, label, ha="center", fontsize=5.2)
    return r

def kind_of(ref, pin):
    t = M.DEV[ref][2]
    if t == "ESTOP" or t == "PB_NC": return "NC"
    if t in ("PB_NO", "KEY_2POS"): return "NO"
    if t == "LIGHT_24V": return "LAMP"
    if t.startswith("CONT"): return "COIL" if pin in ("A1", "A2") else ("NC" if pin in ("21", "22") else "NO")
    if ref in ("B1", "B2"): return "COIL" if pin in ("A1", "A2") else "NC"
    if ref in ("XR", "XG"): return "VALVE" if pin in ("5", "6", "11", "12") else ("BOX" if pin in ("13", "14") else "NO")
    if ref in ("B11", "B12", "B21", "B22"): return "NO"          # OSSD safety sensor outputs
    if ref in ("Y11", "Y21"): return "VALVE"
    if ref in ("Y12", "Y22"): return "COIL"
    return "BOX"

# ---------------- sheets ----------------
def cover(ax):
    ax.text(20, 270, "RIDE CONTROL SYSTEM - SCHEMATIC PACKAGE", fontsize=18, weight="bold")
    ax.text(20, 260, "6-Axis Robotic Arm Ride (KUKA KR 600 R2830 F) - ride control cabinet A20, operator console A30, platform E-stop stations A41 / A42", fontsize=9)
    ax.text(20, 253, "Generated from elec/model.py (single source of truth) - the same data builds the Onshape cabinets and public wire routing wire routing.", fontsize=7.5, style="italic")
    ax.text(20, 240, "SHEET INDEX", fontsize=10, weight="bold")
    for i, (t, _) in enumerate(SHEETS):
        ax.text(22 + (i // 22) * 120, 233 - (i % 22) * 6.2, f"{i + 1:>2}   {t}", fontsize=7)
    ax.text(270, 240, "WIRE COLORS (NFPA 79)", fontsize=10, weight="bold")
    for i, (k, (c, st, g)) in enumerate(M.STY.items()):
        y = 232 - i * 6.5
        ax.plot([272, 290], [y, y], c=COLOR.get(c, "#111"), lw=2.2)
        ax.text(294, y - 1.2, f"{k:6s}  {c}{(' / ' + st) if st else ''}  {g} AWG", fontsize=7)
    ax.text(270, 165, "SYMBOLS (IEC 60617)", fontsize=10, weight="bold")
    for i, (k, t) in enumerate((("NC", "NC contact (E-stop, gate, ride stop)"), ("NO", "NO contact (dispatch, key, reset)"),
                                ("COIL", "Coil (contactor, lock solenoid)"), ("LAMP", "Pilot light"), ("VALVE", "Solenoid valve"), ("BOX", "Device / interface"))):
        y = 157 - i * 8; sym(ax, 272, y, k); ax.text(288, y - 1.2, t, fontsize=7)
    ax.text(20, 95, "NOTES", fontsize=10, weight="bold")
    notes = ["Supply 480 VAC 3-ph 60 Hz (W01, by others); SCCR of the cabinet to be marked per UL 508A SB.",
             "Safety functions to ISO 13849-1 PL e / Cat. 4 (dual-channel inputs with test pulses VS1-VS4, cross-monitored in the F-CPU).",
             "STOP 0: F-DQ0 / DQ1 drop KM1 + KM2 (KR C5 mains) and K10 opens KR C5 X11 external E-stop; STOP 1 via PROFIsafe ramp first.",
             "EDM: KM1 / KM2 mirror NC contacts read on K2 DI9 / DI10 before every start.",
             "Terminal pins: n = cabinet side, nF = field side. Cable cores are numbered per cable (W05/12 = cable W05 core 12).",
             "Wire numbers: 1xx 480 VAC, 2xx 24 VDC, 3xx / 4xx safety I/O, 5xx standard I/O, 6xx console, 7xx stations (prefix + sequence).",
             "Field cables enter A20 bottom through glands sized from the cable schedule; shields bonded at the cabinet end only.",
             "Seat sensors B11 / B12 / B21 / B22 (OSSD), lock 1 valves Y11 / Y21 and lock 2 pawl solenoids Y12 / Y22 reach the gondola through XR -> KUKA dress pack W12 -> XG; all release outputs are energize-to-unlock."]
    for i, n in enumerate(notes): ax.text(22, 87 - i * 6.5, f"{i + 1}.  {n}", fontsize=7)

def power(ax):
    ax.text(15, 280, "480 VAC POWER DISTRIBUTION", fontsize=11, weight="bold")
    xs = [20, 75, 130, 185, 240, 295, 350]
    bx(ax, 15, 225, 40, 30, "SITE", "480 VAC 3-ph\n60 Hz\nby others")
    bx(ax, 70, 225, 40, 30, "Q1", "Disconnect\n63 A, door-\ninterlocked")
    bx(ax, 125, 225, 40, 30, "F1", "CB 3P 32 A\ncurve C")
    bx(ax, 180, 225, 40, 30, "KM1", "Safety\ncontactor\n40 A")
    bx(ax, 235, 225, 40, 30, "KM2", "Safety\ncontactor\n40 A")
    bx(ax, 290, 225, 40, 30, "X1", "Terminals\n10 mm2")
    bx(ax, 345, 225, 55, 30, "A10 KUKA KR C5", "Robot controller\nmains X1\n3 x 480 VAC")
    for (a, b) in ((55, 70), (110, 125), (165, 180), (220, 235), (275, 290), (330, 345)):
        for k, dy in enumerate((6, 0, -6)):
            ax.plot([a, b], [240 + dy, 240 + dy], c="#111", lw=1.2)
    for a, lab in ((62, "W01 4/C 8 AWG"), (337, "W02 4/C 10 AWG")):
        ax.text(a, 250, lab, fontsize=5.5, ha="center", color="#333")
    rows = [w for w in M.W["CAB"] if w[5] in ("P480", "P480S", "PE", "PES")]
    bx(ax, 125, 165, 40, 30, "F2", "CB 3P 10 A")
    bx(ax, 180, 165, 50, 30, "G1", "PSU 3 x 480 VAC /\n24 VDC 20 A")
    ax.plot([90, 90, 125], [225, 180, 180], c="#111", lw=1.2); ax.plot([165, 180], [180, 180], c="#111", lw=1.2)
    ax.text(15, 150, "Power wiring (from model)", fontsize=8, weight="bold")
    for i, (wi, fr, fp, tr, tp, sty, sig) in enumerate(rows):
        y = 143 - (i % 18) * 7; x = 15 + (i // 18) * 135
        ax.plot([x, x + 10], [y + 1, y + 1], c=wcol(sty), lw=2)
        ax.text(x + 12, y, f"{wi:5s} {fr}:{fp} -> {tr}:{tp}  ({M.STY[sty][2]} AWG)  {sig}", fontsize=5.8)
    for i, (cid, n, fr, fp, tr, tp, sty, sig) in enumerate([c for c in M.CORES if c[0] in ("W01", "W02")]):
        y = 143 - i * 7; x = 285
        ax.text(x, y, f"{cid}/{n}  {fr}:{fp} -> {tr}:{tp}  {sig}", fontsize=5.8)

def dc(ax):
    ax.text(15, 280, "24 VDC DISTRIBUTION AND MODULE SUPPLY", fontsize=11, weight="bold")
    bx(ax, 15, 220, 45, 45, "G1", "24 VDC 20 A\nV+1..3 / 0V1..3\nDC OK 13-14")
    for i, (r, t) in enumerate((("F10", "PLC + I/O 6 A"), ("F11", "Field safety 4 A"), ("F12", "Console/HMI 4 A"), ("F13", "Switch/valves 4 A"))):
        y = 255 - i * 14
        ax.plot([60, 80], [y, y], c=COLOR["Blue"], lw=1.4); bx(ax, 80, y - 5, 28, 10, r, t, fs=6)
    rows = [w for w in M.W["CAB"] if w[5] in ("PWR24", "PWR0", "DC+", "DC0") and w[0].startswith("2")]
    for i, (wi, fr, fp, tr, tp, sty, sig) in enumerate(rows):
        y = 200 - (i % 26) * 7; x = 15 + (i // 26) * 135
        ax.plot([x, x + 10], [y + 1, y + 1], c=wcol(sty), lw=2)
        ax.text(x + 12, y, f"{wi:5s} {fr}:{fp} -> {tr}:{tp}  {sig}", fontsize=5.8)
    bx(ax, 150, 225, 250, 40, "X3  24 VDC distribution terminals", "1 = +24 V field safety (F11)   2 = +24 V console (F12)   3 = +24 V switch / valves (F13)   4 = DC OK common\n5-8 = 0 V bus (bridged)   -   F-CPU and I/O modules fed from F10 in a daisy chain L+ / M", fc="#fff6dd")

def module_sheet(ref):
    def draw(ax):
        t = M.DEV[ref][2]
        ax.text(15, 280, f"{ref}  -  {M.DEV[ref][5]}  ({t})", fontsize=11, weight="bold")
        pins = M.pins_of(t)
        rows = []
        for p in pins:
            for path in trace(f"{ref}:{p}"):
                rows.append((p, path))
        ax.add_patch(Rectangle((15, 30), 28, 238, fc="#e8f0fb", ec="#333"))
        ax.text(29, 270, ref, ha="center", fontsize=9, weight="bold")
        n = max(1, len(rows)); dy = min(9.5, 232 / n)
        for i, (p, path) in enumerate(rows):
            y = 262 - i * dy
            ax.text(41, y - 1, p, fontsize=5.8, ha="right")
            x = 43
            parts = path[1:]
            for j in range(0, len(parts), 2):
                lab, kind = parts[j]; node = parts[j + 1]
                seg = 36 if kind[0] != "bridge" else 6
                ax.plot([x, x + seg], [y, y], c=wcol(kind[1]) if kind[0] != "bridge" else "#999", lw=1.0)
                if lab: ax.text(x + seg / 2, y + 1.2, lab, fontsize=4.8, ha="center", color="#333")
                x += seg
                r, pn = node.split(":")
                if r in TERMS:
                    ax.add_patch(Circle((x, y), 1.2, fc="white", ec="k", lw=0.6)); ax.text(x, y - 3.4, f"{r}:{pn}", fontsize=4.6, ha="center")
                else:
                    x = sym(ax, x, y, kind_of(r, pn), f"{r}:{pn}")
                    ax.text(x + 2, y - 1, f"{M.DEV[r][5][:46]}  -  {kind[2]}", fontsize=5.2)
    return draw

def terminals(strips):
    def draw(ax):
        ax.text(15, 280, "TERMINAL STRIP DIAGRAMS  " + ", ".join(strips), fontsize=11, weight="bold")
        x0 = 15
        for s in strips:
            q = int(M.DEV[s][4] or 0); used = M.TERM.get(s, {})
            colw = 400 / len(strips)
            ax.text(x0, 268, f"{s} - {M.DEV[s][5]} ({M.DEV[s][0]})", fontsize=7, weight="bold")
            dy = min(5.4, 225 / max(q, 1))
            for k in range(1, q + 1):
                y = 260 - k * dy
                ax.add_patch(Rectangle((x0 + colw * 0.42, y - dy * 0.45), 8, dy * 0.9, fc="#ddd" if k in used else "white", ec="#555", lw=0.4))
                ax.text(x0 + colw * 0.42 + 4, y - 1, str(k), fontsize=4.6, ha="center")
                if k in used:
                    sig, inside, outside = used[k]
                    ax.text(x0 + colw * 0.40, y - 1, inside, fontsize=4.6, ha="right")
                    ax.text(x0 + colw * 0.42 + 10, y - 1, f"{outside}", fontsize=4.4)
                else:
                    inner = [w for ws in M.W.values() for w in ws if (w[1] == s and w[2] == str(k)) or (w[3] == s and w[4] == str(k))]
                    if inner: ax.text(x0 + colw * 0.40, y - 1, ", ".join(f"{w[0]}" for w in inner[:3]), fontsize=4.6, ha="right")
                    else: ax.text(x0 + colw * 0.42 + 10, y - 1, "spare", fontsize=4.4, color="#999")
            x0 += colw
    return draw

def cable_sched(ax):
    ax.text(15, 280, "FIELD CABLE SCHEDULE", fontsize=11, weight="bold")
    y = 270
    for cid, cb in M.CABLES.items():
        ax.text(15, y, f"{cid}   {cb['type']}   {cb['frm']}  ->  {cb['to']}", fontsize=7, weight="bold")
        ax.text(200, y, cb["note"], fontsize=6)
        y -= 5.2
        cores = cb["cores"]
        for i in range(0, len(cores), 3):
            line = "     ".join(f"{n:>2}: {fr}:{fp} -> {tr}:{tp} ({sig[:26]})" for n, fr, fp, tr, tp, sig in cores[i:i + 3])
            ax.text(20, y, line, fontsize=5.2); y -= 4.4
        y -= 2.5

def wirelist(enc, part, chunk):
    def draw(ax):
        ws = M.W[enc][part * chunk:(part + 1) * chunk]
        ax.text(15, 280, f"WIRE LIST  {enc} ({M.ENCL[enc]['tag']} {M.ENCL[enc]['name']})  part {part + 1}", fontsize=11, weight="bold")
        hdr = ["Wire", "From", "To", "Color", "AWG", "Signal"]; xs = [15, 40, 95, 150, 185, 200]
        for x, h in zip(xs, hdr): ax.text(x, 270, h, fontsize=7, weight="bold")
        for i, (wi, fr, fp, tr, tp, sty, sig) in enumerate(ws):
            y = 264 - i * 3.9
            col, st, g = M.STY[sty]
            for x, v in zip(xs, [wi, f"{fr}:{fp}", f"{tr}:{tp}", col + ("/" + st if st else ""), str(g), sig]): ax.text(x, y, v, fontsize=5.6)
            ax.plot([150 - 4, 150 - 1], [y + 1, y + 1], c=COLOR.get(col, "#111"), lw=2)
    return draw

def bom(ax):
    ax.text(15, 280, "DEVICE LIST / BILL OF MATERIALS", fontsize=11, weight="bold")
    y, x = 270, 15
    for enc, e in M.ENCL.items():
        ax.text(x, y, f"{e['tag']}  {e['name']}  (enclosure {e['minSize']})", fontsize=7.5, weight="bold"); y -= 5
        for ref, t, loc, qty, desc in e["devices"]:
            libd = M.LIB.get(t, {}).get("desc", t)
            ax.text(x + 3, y, f"{ref:5s} {('x' + qty) if qty else '':4s} {t:15s} row {loc}   {desc}  -  {libd}", fontsize=5.4); y -= 3.9
            if y < 40: y, x = 270, 215
        y -= 3
    ax.text(x, y, "FIELD", fontsize=7.5, weight="bold"); y -= 5
    for r, d in M.FIELD: ax.text(x + 3, y, f"{r:5s} {d}", fontsize=5.4); y -= 3.9

def layout(ax):
    ax.text(15, 280, "A20 CABINET LAYOUT (mounting plate, front view - approximate; the Onshape model is the reference)", fontsize=11, weight="bold")
    W0, H0 = 1100, 1850; s = 0.13; ox, oy = 40, 40
    ax.add_patch(Rectangle((ox, oy), W0 * s, H0 * s, fc="#f5f5f0", ec="k"))
    rows = defaultdict(list)
    for ref, t, loc, qty, desc in M.ENCL["CAB"]["devices"]:
        if loc.isdigit(): rows[loc].append((ref, t, int(qty or 1)))
    ylev = oy + H0 * s - 40
    for loc in sorted(rows):
        x = ox + 15; hmax = 0
        ax.add_patch(Rectangle((ox + 5, ylev - 5), W0 * s - 10, 4, fc="#ccc", ec="none"))     # duct above row
        for ref, t, q in rows[loc]:
            L = M.LIB.get(t) or {"w": 18 if t == "CB_1P" else (22.5 if t == "SAFETY_RLY" else 5.2), "h": 100 if t == "SAFETY_RLY" else (85 if t == "CB_1P" else 50)}
            w = L["w"] * (q if t.startswith("TB") else 1) * s; h = L["h"] * s
            ax.add_patch(Rectangle((x, ylev - 8 - h), w, h, fc="#dfe8f7", ec="#333", lw=0.6)); ax.text(x + w / 2, ylev - 8 - h / 2, ref, fontsize=5, ha="center", rotation=90 if w < 6 else 0)
            x += w + 1; hmax = max(hmax, h)
        ylev -= hmax + 22
    ax.text(ox + W0 * s + 15, 240, "Rows (top to bottom):\n1  power: Q1, F1, KM1, KM2, F2\n2  24 VDC: G1, F10-F13, K10, X10\n3  safety PLC: K1-K5\n4  terminals X1, X3, X5, PE\n5  safety terminals X4\nDoor: H10, H11, S20, Q1 handle\nWire ducts 40 x 80 above every row and both sides", fontsize=7, va="top")

def build():
    global SHEETS
    SHEETS = [("Cover, index, legend, notes", cover), ("480 VAC power distribution", power), ("24 VDC distribution", dc)]
    for r in ("K2", "K3", "K4", "K5", "K10", "KM1", "KM2"):
        SHEETS.append((f"I/O and devices: {r} {M.DEV[r][5][:40]}", module_sheet(r)))
    SHEETS.append(("Console A30 devices (traced)", module_sheet("X31")))
    SHEETS.append(("Terminal strips X1, X3, X5, PE", terminals(["X1", "X3", "X5", "PE"])))
    SHEETS.append(("Terminal strip X4 (safety field I/O)", terminals(["X4"])))
    SHEETS.append(("Terminal strips X31, X41, X42", terminals(["X31", "X41", "X42"])))
    SHEETS.append(("Field cable schedule", cable_sched))
    chunk = 52
    for enc in M.W:
        for part in range((len(M.W[enc]) + chunk - 1) // chunk):
            SHEETS.append((f"Wire list {enc} part {part + 1}", wirelist(enc, part, chunk)))
    SHEETS.append(("Device list / BOM", bom))
    SHEETS.append(("A20 cabinet layout", layout))
    with PdfPages(OUT) as pdf:
        for i, (t, fn) in enumerate(SHEETS):
            fig, ax = plt.subplots(figsize=(16.54, 11.69)); frame(ax, t, i + 1, len(SHEETS)); fn(ax)
            pdf.savefig(fig); plt.close(fig)
    print(OUT, len(SHEETS), "sheets")

if __name__ == "__main__":
    build()
