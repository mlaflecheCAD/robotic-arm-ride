"""Generate OnboardHarness.fs: proxies + pins + guide curves for the onboard cables (W12, W41-44, W51-54), ride frame,
robot in HOME (mastering) pose. Data from measure.json (KUKA / pedestal / gondola / seat bounding boxes)."""
import json

def g2r(p):  # gondola studio (m) -> ride frame (m), HOME pose: X = gy + 1.815, Y = -gx, Z = gz + 3.49
    gx, gy, gz = p; return (round(gy + 1.815, 4), round(-gx, 4), round(gz + 3.49, 4))
def gd(d):
    gx, gy, gz = d; return (gy, -gx, gz)

# ---------------- connectors (Artifact port refs) ----------------
REF = {}   # ref -> dict(body=(lo, hi) box, pins={name: (p, d)}, color)
def box_pins(names, p0, step, d):
    return {n: ((round(p0[0] + step[0] * i, 4), round(p0[1] + step[1] * i, 4), round(p0[2] + step[2] * i, 4)), d) for i, n in enumerate(names)}
# XR on the pedestal column (west face), X1 16 terminals on top, dress pack leaves upward
REF["XR-X1"] = dict(box=((-0.45, -0.135, 0.60), (-0.38, 0.135, 0.62)),
                    pins=box_pins([str(i) for i in range(1, 17)], (-0.415, -0.1238, 0.62), (0, 0.0165, 0), (0, 0, 1)), color="term")
# XG on the gondola backbone front face, under the central lock housing; X1 (dress pack) + X2 (seat cables) on top
REF["XG-X1"] = dict(box=((1.938, -0.09, 3.40), (1.952, 0.09, 3.42)),
                    pins=box_pins([str(i) for i in range(1, 17)], (1.945, -0.0825, 3.42), (0, 0.011, 0), (0, 0, 1)), color="term")
X2 = [str(i) for i in range(1, 13)] + [f"13.{i}" for i in range(1, 5)] + [f"14.{i}" for i in range(1, 9)] + ["PE1", "PE2"]
p2 = box_pins(X2[:13], (1.975, -0.084, 3.42), (0, 0.014, 0), (0, 0, 1)); p2.update(box_pins(X2[13:], (1.995, -0.084, 3.42), (0, 0.014, 0), (0, 0, 1)))
REF["XG-X2"] = dict(box=((1.968, -0.092, 3.40), (2.002, 0.092, 3.42)), pins=p2, color="term")

def m12(ref, end, d, names):
    """cordset / connector head proxy: 16 mm round head 40 mm long ending at `end`, pins on the cable side, axis d (out of the device)"""
    import math
    dd = d; e = end
    tip = tuple(e[i] + dd[i] * 0.04 for i in range(3))
    # pin circle 3 mm around the axis on the tip face
    ax = [abs(x) for x in dd]; u = (0, 0, 1) if ax[2] < 0.9 else (1, 0, 0)
    import numpy as np
    n = np.array(dd, float); u = np.cross(n, u); u /= np.linalg.norm(u); v = np.cross(n, u)
    pins = {}
    for k, nm in enumerate(names):
        a = 2 * math.pi * k / len(names); p = np.array(tip) + 0.003 * (math.cos(a) * u + math.sin(a) * v)
        pins[nm] = (tuple(round(float(x), 4) for x in p), tuple(float(x) for x in dd))
    REF[ref] = dict(cyl=(tuple(round(x, 4) for x in e), tuple(round(x, 4) for x in tip), 0.008), pins=pins, color="conn")

for s, sg in ((1, -1), (2, 1)):       # seat 1 at gondola gx < 0, seat 2 at gx > 0
    m12(f"P-B{s}1", g2r((sg * 0.038, 0.136, 0.423)), gd((0, 0, -1)), ["1", "2", "3", "4"])              # sensor B_1 lower end, cordset hangs down
    m12(f"P-B{s}2", g2r((sg * 0.682, 0.184, 0.555)), gd((sg, 0, 0)), ["1", "2", "3", "4"])              # sensor B_2 outboard end
    m12(f"P-Y{s}1", g2r((sg * 0.052, 0.273, 0.31)), gd((sg, 0, 0)), ["1", "2", "3"])                    # valve plug, gland turned outboard
    m12(f"P-Y{s}2", g2r((sg * 0.645, 0.170, 0.630)), gd((sg, 0, 0)), ["A+", "A-", "B+", "B-"])          # pawl solenoid pair connector

# ---------------- guide curves per cable (ride frame, m), From end -> To end as Artifact exports them -------------
G = {}
# W12 dress pack: From XG-X1 ... To XR-X1 (built XR -> XG then reversed)
w12 = [(-0.415, 0.0, 0.72), (-0.415, 0.12, 0.78), (-0.68, 0.12, 1.00), (-0.68, 0.12, 1.45), (-0.66, 0.12, 1.75),
       (-0.60, 0.12, 2.10), (-0.55, 0.0, 2.60), (0.05, -0.35, 2.70), (0.05, -0.35, 3.05), (0.0, -0.75, 3.12),
       (0.0, -0.75, 3.95), (0.45, -0.35, 4.00), (1.40, -0.10, 3.97), (1.68, -0.20, 3.90), (1.78, -0.30, 3.75),
       (1.90, -0.30, 3.72), (1.99, -0.25, 3.62), (1.99, -0.05, 3.50), (1.945, 0.0, 3.48)]
G["W12"] = dict(pts=list(reversed(w12)), d=11.0)
for s, sg in ((1, 1), (2, -1)):      # ride Y sign of seat s
    b = 4 if s == 1 else 5
    y = lambda v: round(sg * v, 4)
    lead = lambda ref: REF[ref]["cyl"][1]
    def past(ref, dist):
        e, t, r = REF[ref]["cyl"]; d = [t[i] - e[i] for i in range(3)]; L = sum(x * x for x in d) ** 0.5
        return tuple(round(t[i] + d[i] / L * dist, 4) for i in range(3))
    G[f"W{b}1"] = dict(pts=[(1.985, y(0.02), 3.48), (1.95, y(0.075), 3.60), (1.951, y(0.072), 3.78), past(f"P-B{s}1", 0.045)], d=5.0)
    G[f"W{b}3"] = dict(pts=[(1.985, y(0.04), 3.48), (2.06, y(0.15), 3.56), (2.088, y(0.20), 3.70), (2.088, y(0.20), 3.80), past(f"P-Y{s}1", 0.05)], d=6.0)   # plug gland turned outboard: cable comes in horizontally (through a cover grommet)
    G[f"W{b}2"] = dict(pts=[(1.985, y(0.06), 3.48), (1.94, y(0.20), 3.56), (1.94, y(0.56), 3.56), (1.94, y(0.56), 3.85),
                            (1.96, y(0.78), 3.93), past(f"P-B{s}2", 0.06)], d=5.0)
    G[f"W{b}4"] = dict(pts=[(1.985, y(0.08), 3.48), (1.935, y(0.22), 3.58), (1.935, y(0.54), 3.58), (1.935, y(0.54), 3.87),
                            (1.96, y(0.75), 3.96), past(f"P-Y{s}2", 0.065)], d=6.0)

DESC = {'W12': 'Dress pack 16 x 0.5 mm2 PUR, torsion rated (XR - XG)', 'W41': 'M12 cordset XZCP1141L2 (XG - B11)', 'W42': 'M12 cordset XZCP1141L2 (XG - B12)', 'W43': '3 x 0.75 mm2 PUR, valve plug (XG - Y11)', 'W44': '4 x 0.75 mm2 PUR (XG - Y12 pawl solenoids)', 'W51': 'M12 cordset XZCP1141L2 (XG - B21)', 'W52': 'M12 cordset XZCP1141L2 (XG - B22)', 'W53': '3 x 0.75 mm2 PUR, valve plug (XG - Y21)', 'W54': '4 x 0.75 mm2 PUR (XG - Y22 pawl solenoids)'}
def fv(t): return "vector(" + ", ".join(f"{x:.4f}" for x in t) + ")"
refs_fs = []
for r, R in REF.items():
    pins = ", ".join(f'"{n}" : [{fv(p)}, {fv(d)}]' for n, (p, d) in R["pins"].items())
    shape = (f'"cub" : [{fv(R["box"][0])}, {fv(R["box"][1])}]' if "box" in R else
             f'"cyl" : [{fv(R["cyl"][0])}, {fv(R["cyl"][1])}, {R["cyl"][2]}]')
    refs_fs.append(f'        "{r}" : {{ {shape}, "pins" : {{ {pins} }} }}')
guides_fs = []
for c, g in G.items():
    guides_fs.append(f'        "{c}" : {{ "d" : {g["d"]}, "desc" : "{DESC[c]}", "pts" : [' + ", ".join(fv(p) for p in g["pts"]) + "] }")

EXTRA = r'''
function onbProxy(context is Context, bid is Id, r is string, R is map, label is string)
{
    if (R.cub != undefined)
        fCuboid(context, bid, { "corner1" : R.cub[0] * meter, "corner2" : R.cub[1] * meter });
    else
        fCylinder(context, bid, { "topCenter" : R.cyl[1] * meter, "bottomCenter" : R.cyl[0] * meter, "radius" : R.cyl[2] * meter });
    const qb = qCreatedBy(bid, EntityType.BODY);
    setProperty(context, { "entities" : qb, "propertyType" : PropertyType.NAME, "value" : r ~ label });
    setProperty(context, { "entities" : qb, "propertyType" : PropertyType.APPEARANCE, "value" : R.cub != undefined ? color(0.55, 0.58, 0.62) : color(0.10, 0.10, 0.12) });
    setProperty(context, { "entities" : qb, "propertyType" : PropertyType.EXCLUDE_FROM_BOM, "value" : true });
}

annotation { "Feature Type Name" : "Onboard Harness parts (for assemblies)", "Feature Type Description" : "Place at the END, after the routing library's routes: sweeps each routed cable at its outer diameter as a normal solid part named with the routing library's routed length, plus connector proxies, so the harness can be inserted in RC-300 / RC-000 (the routing library's composites cannot be inserted over REST)." }
export const rideOnboardHarnessParts = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Prompt", "Default" : "I merged, but I do not see how the gondola harness shows up in the top level assemblies: make the routed onboard harness insertable parts." }
        definition.prompt is string;
    }
    {
        var routed = {};
        try silent
        {
            const route = getAttribute(context, { "entity" : qOrigin(EntityType.BODY), "name" : "route" });
            for (var k, v in route.wires)
                if (k != "order")
                {
                    const c = splitByRegexp(k, "\\.")[0];
                    const L = v.length / meter;
                    if (routed[c] == undefined || L > routed[c])
                        routed[c] = L;
                }
        }
        var n = 0;
        for (var c, Gd in ONB_GUIDES)
        {
            n += 1;
            var mm = [];
            for (var p in Gd.pts)
                mm = append(mm, p * 1000);
            const pts = onbRounded(mm, max(50, 8 * Gd.d));
            var wpts = [];
            for (var p in pts)
                wpts = append(wpts, p * millimeter);
            const sid = id + ("c" ~ n);
            opFitSpline(context, sid + "path", { "points" : wpts });
            const t0 = normalize(pts[1] - pts[0]);
            const sk = newSketchOnPlane(context, sid + "prof", { "sketchPlane" : plane(pts[0] * millimeter, t0, perpendicularVector(t0)) });
            skCircle(sk, "o", { "center" : vector(0, 0) * millimeter, "radius" : Gd.d / 2 * millimeter });
            skSolve(sk);
            opSweep(context, sid + "sw", { "profiles" : qSketchRegion(sid + "prof"), "path" : qCreatedBy(sid + "path", EntityType.EDGE) });
            opDeleteBodies(context, sid + "clean", { "entities" : qUnion([qCreatedBy(sid + "prof", EntityType.BODY), qCreatedBy(sid + "path", EntityType.BODY)]) });
            const qb = qCreatedBy(sid + "sw", EntityType.BODY);
            const Ltxt = routed[c] == undefined ? "not routed" : ("routed " ~ toString(roundToPrecision(routed[c], 3)) ~ " m");
            setProperty(context, { "entities" : qb, "propertyType" : PropertyType.NAME, "value" : c ~ " " ~ Gd.desc ~ " - " ~ Ltxt });
            setProperty(context, { "entities" : qb, "propertyType" : PropertyType.APPEARANCE, "value" : c == "W12" ? color(0.12, 0.12, 0.13) : color(0.20, 0.22, 0.26) });
            setAttribute(context, { "entities" : qb, "name" : "onbCable", "attribute" : c });
        }
        var k = 0;
        for (var r, R in ONB_REFS)
        {
            k += 1;
            onbProxy(context, id + ("p" ~ k), r, R, R.cub != undefined ? " terminal strip (proxy)" : " connector (proxy)");
            setAttribute(context, { "entities" : qCreatedBy(id + ("p" ~ k), EntityType.BODY), "name" : "onbCable", "attribute" : r });
        }
        setVariable(context, "onbRouted", routed);
        reportFeatureInfo(context, id, size(ONB_GUIDES) ~ " cable parts + " ~ size(ONB_REFS) ~ " connector proxies");
    });
'''
PROMPT = ("Build the Onshape side of the Artifact 3D CAD Bridge for the onboard cables: new Artifact design Gondola Onboard Harness (Onshape), "
          "one harness Onboard Harness (W12 dress pack XR-XG through A1-A6 plus seat cables W41-W44 / W51-W54), linked to Onshape on a "
          "branch of the ride document; redo the harness in Onshape with public wire routing wire routing so routed lengths sync back to Artifact.")
fs = f'''FeatureScript 3083;
import(path : "onshape/std/common.fs", version : "3083.0");

// =============================================================================
// Onboard Harness (Artifact bridge) - GENERATED by onboard/gen_fs.py (do not hand edit).
// Ride frame (robot axis A1 = origin, floor z = 0, meters), robot in the HOME (mastering) pose and the gondola on the
// flange as in RC-000. Makes the connector proxies Artifact exports as refs (XR-X1, XG-X1, XG-X2, P-B11 ... P-Y22,
// elecRef), every pin as a mate connector (elecPin REF/PIN), and one guide curve per cable (rcGuide = cable ref) that
// the routing library's Wire route follows. Guides were clearance-checked against part bounding boxes only.
// CHANGELOG
//   2026-11-03  v0.18 first version (onboard harness for the Artifact 3D CAD Bridge).
// =============================================================================

export const ONB_REFS = {{
{(","+chr(10)).join(refs_fs)}
}};

export const ONB_GUIDES = {{
{(","+chr(10)).join(guides_fs)}
}};

function onbRounded(pts0 is array, r is number) returns array
{{
    var pts = [pts0[0]];
    for (var i = 1; i < size(pts0); i += 1)
        if (norm(pts0[i] - pts[size(pts) - 1]) > 1)
            pts = append(pts, pts0[i]);
    var out = [pts[0]];
    for (var i = 1; i < size(pts) - 1; i += 1)
    {{
        const a = pts[i - 1];
        const b = pts[i];
        const c = pts[i + 1];
        const rr = min(r, min(norm(b - a), norm(c - b)) * 0.45);
        const p0 = b + normalize(a - b) * rr;
        const p2 = b + normalize(c - b) * rr;
        for (var k = 0; k <= 6; k += 1)
        {{
            const t = k / 6;
            out = append(out, p0 * (1 - t) * (1 - t) + b * 2 * t * (1 - t) + p2 * t * t);
        }}
    }}
    out = append(out, pts[size(pts) - 1]);
    var clean = [out[0]];
    for (var i = 1; i < size(out); i += 1)
        if (norm(out[i] - clean[size(clean) - 1]) > 1)
            clean = append(clean, out[i]);
    return clean;
}}

annotation {{ "Feature Type Name" : "Onboard Harness (Artifact bridge)", "Feature Type Description" : "Connector proxies, pins and guide curves for the 6-Axis Robotic Arm Ride onboard cables, routed by the routing library's Wire route; lengths sync to Artifact." }}
export const rideOnboardHarness = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {{
        annotation {{ "Name" : "Prompt", "Default" : "{PROMPT}" }}
        definition.prompt is string;
    }}
    {{
        const term = color(0.55, 0.58, 0.62);
        const conn = color(0.10, 0.10, 0.12);
        var k = 0;
        for (var r, R in ONB_REFS)
        {{
            k += 1;
            const bid = id + ("ref" ~ k);
            if (R.cub != undefined)
                fCuboid(context, bid, {{ "corner1" : R.cub[0] * meter, "corner2" : R.cub[1] * meter }});
            else
                fCylinder(context, bid, {{ "topCenter" : R.cyl[1] * meter, "bottomCenter" : R.cyl[0] * meter, "radius" : R.cyl[2] * meter }});
            const qb = qCreatedBy(bid, EntityType.BODY);
            setProperty(context, {{ "entities" : qb, "propertyType" : PropertyType.NAME, "value" : r ~ " (onboard harness connector proxy)" }});
            setProperty(context, {{ "entities" : qb, "propertyType" : PropertyType.APPEARANCE, "value" : R.cub != undefined ? term : conn }});
            setProperty(context, {{ "entities" : qb, "propertyType" : PropertyType.EXCLUDE_FROM_BOM, "value" : true }});
            setAttribute(context, {{ "entities" : qb, "name" : "elecRef", "attribute" : r }});
            var j = 0;
            for (var pn, pd in R.pins)
            {{
                j += 1;
                const pid = id + ("pin" ~ k ~ "_" ~ j);
                const d = normalize(pd[1]);
                opMateConnector(context, pid, {{ "coordSystem" : coordSystem(pd[0] * meter, perpendicularVector(d), d), "owner" : qNothing() }});
                const qp = qCreatedBy(pid, EntityType.BODY);
                setProperty(context, {{ "entities" : qp, "propertyType" : PropertyType.NAME, "value" : r ~ "/" ~ pn }});
                setAttribute(context, {{ "entities" : qp, "name" : "elecPin", "attribute" : r ~ "/" ~ pn }});
            }}
        }}
        var lens = {{}};
        for (var c, Gd in ONB_GUIDES)
        {{
            var mm = [];
            for (var p in Gd.pts)
                mm = append(mm, p * 1000);
            var wpts = [];
            for (var p in onbRounded(mm, max(50, 8 * Gd.d)))
                wpts = append(wpts, p * millimeter);
            const gid = id + ("g" ~ c);
            opFitSpline(context, gid, {{ "points" : wpts }});
            const qg = qCreatedBy(gid, EntityType.BODY);
            setProperty(context, {{ "entities" : qg, "propertyType" : PropertyType.NAME, "value" : "Guide " ~ c }});
            setAttribute(context, {{ "entities" : qg, "name" : "rcGuide", "attribute" : c }});
            lens[c] = roundToPrecision(evLength(context, {{ "entities" : qCreatedBy(gid, EntityType.EDGE) }}) / meter, 3);
        }}
        // the routing library's Wire data reads only IEC (BN, WH) or full color names; Artifact exports 3-letter codes (BRN, WHT), which
        // fail its color lookup. Map the routing library's color column to a header that does not exist so the Color column is ignored
        // (wires draw gray) and Artifact's own CSV stays the live source for the bridge.
        setVariable(context, "wireColor", "color (not mapped - Artifact codes)");
        setVariable(context, "onbGuideLengths", lens);
        reportFeatureInfo(context, id, size(ONB_REFS) ~ " connector refs, " ~ size(ONB_GUIDES) ~ " cable guides");
    }});
'''
fs += EXTRA
open("OnboardHarness.fs", "w").write(fs)
json.dump({"refs": {r: {k: v for k, v in R.items()} for r, R in REF.items()}, "guides": G}, open("geometry.json", "w"), indent=0, default=list)
print(len(fs), "chars;", sum(len(R["pins"]) for R in REF.values()), "pins")
