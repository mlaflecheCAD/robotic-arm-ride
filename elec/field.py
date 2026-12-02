"""Field layout (meters, robot axis A1 = origin, floor z = 0): enclosure placement, field devices with pins, floor cable
trench network, and the trench route of every field cable (shortest path). Used by gen_panels.py."""
import heapq, math, json, os, model as M

# ---- layout follows the RC-500 safety fence: every control station stays outside the guard (fence_extents.json is written
# by build_fence.py; MARGIN = clear distance from the fence line to a station footprint) ----
_FX = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "data", "fence_extents.json")
FENCE = json.load(open(_FX)) if os.path.exists(_FX) else {"x0": -5.6, "x1": 5.6, "y0": -5.8, "y1": 5.5,
         "gates": [{"label": "Gate 1", "side": "North", "latch": [2.76, 5.5]}, {"label": "Gate 2", "side": "South", "latch": [3.84, -5.8]}]}
MARGIN = 0.45
X0, X1, Y0, Y1 = FENCE["x0"], FENCE["x1"], FENCE["y0"], FENCE["y1"]
DW = min(0.0, (X0 - MARGIN) - (-5.30))          # west cluster (site supply, KR C5, cabinet): cabinet east edge at -5.30 before
DC = min(0.0, (X0 - MARGIN) - (-5.46))          # operator console pedestal east edge at -5.46 before
XES = X1 + MARGIN + 0.14                         # E-stop enclosure back face; post + base plate sit behind it (west)
LATCH = {g["side"]: g["latch"] for g in FENCE["gates"]}
G1 = LATCH.get("North", [2.76, Y1]); G2 = LATCH.get("South", [3.84, Y0])
PLACE = {   # enc: (x, y, z, rotZ deg, minH in, minW in) - library origin = enclosure back-left-bottom
    "CAB": (-6.5 + DW, -4.0, 0.10, 0, 78.74, 47.24),      # front faces -y, outside the west fence
    "CON": (-5.6 + DC, 3.3, 0.92, -90, 24, 20),           # door faces -x: operator stands west (outside), looks east at the ride
    "ES1": (XES, -2.50, 0.85, 90, 16, 12),                # door faces +x: operator outside the east fence
    "ES2": (XES, 2.50, 0.85, 90, 16, 12),
}
TZ = -0.08    # cables lie in the trench at this height (trench 300 wide x 150 deep, checker plate covers)
XT = XES - 0.30                                   # east trench, between the fence and the E-stop posts
NODES = {"SITE": (-8.0 + DW, -4.25), "KUKA": (-7.2 + DW, -4.25), "CABN": (-5.9 + DW, -4.25), "CON0": (-5.0, -4.25), "J1": (-1.0, -4.25),
         "J2": (XT, -4.25), "E1": (XT, -2.35), "E2": (XT, 2.65), "G0": (XT, Y1 + 0.40), "GATE": (G1[0], Y1 + 0.40),
         "S0": (XT, Y0 - 0.40), "GATE2": (G2[0], Y0 - 0.40),
         "PED": (-1.0, 0.0), "CON1": (-5.0, 3.05), "CONN": (-5.7 + DC, 3.05)}
EDGES = [("SITE", "KUKA"), ("KUKA", "CABN"), ("CABN", "CON0"), ("CON0", "J1"), ("J1", "J2"), ("J1", "PED"), ("J2", "E1"),
         ("E1", "E2"), ("E2", "G0"), ("G0", "GATE"), ("J2", "S0"), ("S0", "GATE2"), ("CON0", "CON1"), ("CON1", "CONN")]
ENC_NODE = {"CAB": "CABN", "CON": "CONN", "ES1": "E1", "ES2": "E2"}
# geometry offsets for the field feature (A10, SITE, wall shift with the cabinet; console pedestal / HMI with the console)
LAYOUT = {"dW": DW, "dC": DC, "es": [["ES1", XES - 0.04, -2.50 + 0.1525], ["ES2", XES - 0.04, 2.50 + 0.1525]],
          "gates": [["B1", G1[0], Y1, 1], ["B2", G2[0], Y0, -1]]}

# field devices: body boxes (corner, size m), cable entry node, lead-in point (jacket ends) and pins (pos, dir)
def pins_row(ref, names, p0, step, d):
    return {n: ((p0[0] + step[0] * i, p0[1] + step[1] * i, p0[2] + step[2] * i), d) for i, n in enumerate(names)}
def gate_dev(ref, g, side, label):
    yb = g[1] + side * 0.035                      # connection box on the latch post's outer face
    return dict(name=f"{ref} - {label} interlock connection box (switch RC-533 on the fence)", node="GATE" if side > 0 else "GATE2",
                lead=(g[0], yb + side * 0.03, 0.70),
                pins=pins_row(ref, ["11", "12", "21", "22", "13", "14", "A1", "A2"], (g[0] - 0.028, yb + side * 0.03, 0.86), (0.008, 0, 0), (0, 0, -1)))
FIELDDEV = {
    "A10": dict(name="A10 - KUKA KR C5 robot controller", node="KUKA", lead=(-6.70 + DW, -4.30, 0.10),
                pins={**pins_row("A10", ["L1", "L2", "L3", "PE"], (-6.80 + DW, -4.38, 0.30), (0, 0.014, 0), (1, 0, 0)),
                      **pins_row("A10", ["X11.1", "X11.2", "X11.3", "X11.4"], (-6.80 + DW, -4.20, 0.30), (0, 0.010, 0), (1, 0, 0))}),
    "B1": gate_dev("B1", G1, 1, "Fence gate 1 (exit)"),
    "B2": gate_dev("B2", G2, -1, "Fence gate 2 (entrance)"),
    "XR": dict(name="XR - Robot base junction box (seat sensors / lock 1 valves / lock 2 solenoids via dress pack)", node="PED", lead=(-0.43, 0.0, 0.36),
               pins=pins_row("XR", [str(i) for i in range(1, 17)], (-0.43, -0.12, 0.50), (0, 0.016, 0), (0, 0, -1))),
    "SITE": dict(name="SITE - Site supply disconnect 480 VAC (by others)", node="SITE", lead=(-8.0 + DW, -4.55, 0.70),
                 pins=pins_row("SITE", ["L1", "L2", "L3", "PE"], (-8.03 + DW, -4.55, 0.80), (0.02, 0, 0), (0, 0, -1))),
}

def shortest(a, b):
    g = {}
    for u, v in EDGES:
        d = math.dist(NODES[u], NODES[v]); g.setdefault(u, []).append((v, d)); g.setdefault(v, []).append((u, d))
    pq, prev, dist = [(0, a)], {}, {a: 0}
    while pq:
        d, u = heapq.heappop(pq)
        if u == b: break
        for v, w in g[u]:
            if d + w < dist.get(v, 1e9): dist[v] = d + w; prev[v] = u; heapq.heappush(pq, (d + w, v))
    path = [b]
    while path[-1] != a: path.append(prev[path[-1]])
    return [NODES[n] for n in reversed(path)]

def end_of(ref):
    enc = M.DEV[ref][0]
    return ("ENC", enc) if enc != "FIELD" else ("FIELD", ref)

def cable_routes():
    """cable -> dict(a=(kind, name), b=(kind, name), trench=[(x, y, TZ)...], first=(fromRef, fromPin, toRef, toPin))."""
    out = {}
    for cid, cb in M.CABLES.items():
        if not cb["cores"] or cb.get("onboard"): continue
        n, fr, fp, tr, tp, sig = cb["cores"][0]
        a, b = end_of(fr), end_of(tr)
        na = ENC_NODE[a[1]] if a[0] == "ENC" else FIELDDEV[a[1]]["node"]
        nb = ENC_NODE[b[1]] if b[0] == "ENC" else FIELDDEV[b[1]]["node"]
        out[cid] = dict(a=a, b=b, trench=[(x, y, TZ) for x, y in shortest(na, nb)], first=(fr, fp, tr, tp))
    return out

def trench_segments():
    return [(NODES[u], NODES[v]) for u, v in EDGES]
