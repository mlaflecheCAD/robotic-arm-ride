FeatureScript 3083;
import(path : "onshape/std/geometry.fs", version : "3083.0");

/*
 * 6-AXIS ROBOTIC ARM RIDE - RC-330 SEAT STATION (detail, manufacturable)
 *   rideSeatStation : one rider station of the ride gondola, built in the gondola frame (origin = robot flange face center,
 *                     +Y = flange axis into the gondola, +Z = up) so its parts drop into RC-300 at the identity:
 *     SEAT       molded 6 mm FRP bucket (filleted form, shelled, full-round rims), molded PU cushions with radiused edges,
 *                seat mount pads, secondary belt anchor
 *     RESTRAINT  over-shoulder restraint weldment (bent CHS + keyed pivot collars), PU pads, hollow 42CrMo4 pivot shaft with
 *                end chamfers, rounded-end keyways, DIN 6885 keys, DIN 471 rings, UCP208 pillow blocks + UC208 inserts
 *     LOCK 1     hydraulic lock cylinder: rod-end clevis + pin, gland head, barrel, piston, rod, cap with rear eye, NC poppet
 *                valve manifold + solenoid coil + connector, piston accumulator, 8 x 1 steel tube, welded base clevis
 *     LOCK 2     ratchet: keyed sector with asymmetric teeth, two pawls in a two-plate housing (double-supported pins),
 *                helical compression springs, pull solenoids with plunger links, M18 sensors with hex lock nuts
 *   Parts welded to the gondola backbone are tagged FRAME (they belong to the RC-310 weldment).
 *   Gates: each lock alone holds the inverted rider (E-stop x impact); pins, shaft and arm checks. Publishes "seatStation<n>".
 *
 * CHANGELOG (newest first)
 * v1.0 2026-10-09  rideSeatStation (detail level for RC-330) + Seat Station table.
 */

const SS_G0 = 9.80665;

function ssF(v is number, p is number) returns string
{
    return toString(roundToPrecision(v, p));
}

/** Plane with normal +X at x (u = +Y, v = +Z). */
function ssPX(x is number) returns Plane
{
    return plane(vector(x, 0, 0) * meter, vector(1, 0, 0), vector(0, 1, 0));
}

/** Prism of a closed polygon (u = y, v = z in m) extruded along +X from x by depth. */
function ssPrismX(context is Context, id is Id, x is number, pts is array, depth is number) returns Query
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : ssPX(x) });
    var p2 = [];
    for (var p in pts)
        p2 = append(p2, vector(p[0], p[1]) * meter);
    p2 = append(p2, p2[0]);
    skPolyline(sk, "pl", { "points" : p2 });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : vector(1, 0, 0), "endBound" : BoundingType.BLIND, "endDepth" : depth * meter });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk") });
    return qCreatedBy(id + "ex", EntityType.BODY);
}

function ssBox(context is Context, id is Id, a is Vector, b is Vector) returns Query
{
    fCuboid(context, id, { "corner1" : a * meter, "corner2" : b * meter });
    return qCreatedBy(id, EntityType.BODY);
}

function ssCyl(context is Context, id is Id, a is Vector, b is Vector, r is number) returns Query
{
    fCylinder(context, id, { "bottomCenter" : a * meter, "topCenter" : b * meter, "radius" : r * meter });
    return qCreatedBy(id, EntityType.BODY);
}

/** Tube (annulus) between two points. */
function ssTube(context is Context, id is Id, a is Vector, b is Vector, ro is number, ri is number) returns Query
{
    const q = ssCyl(context, id + "o", a, b, ro);
    if (ri > 0)
    {
        const d = normalize(b - a) * 0.002;
        ssCyl(context, id + "i", a - d, b + d, ri);
        opBoolean(context, id + "s", { "tools" : qCreatedBy(id + "i", EntityType.BODY), "targets" : q, "operationType" : BooleanOperationType.SUBTRACTION });
    }
    return q;
}


/** Plate in the YZ plane, thickness t from x: union of circles [y, z, r] and convex hulls between consecutive circle pairs. */
function ssLink(context is Context, id is Id, x is number, t is number, circles is array) returns Query
{
    var q = [];
    for (var i = 0; i < size(circles); i += 1)
    {
        const c = circles[i];
        q = append(q, ssCyl(context, id + ("c" ~ i), vector(x, c[0], c[1]), vector(x + t, c[0], c[1]), c[2]));
        if (i > 0)
        {
            const a = circles[i - 1];
            const L = sqrt((c[0] - a[0]) ^ 2 + (c[1] - a[1]) ^ 2);
            const d = [(c[0] - a[0]) / L, (c[1] - a[1]) / L];
            const n = [-d[1], d[0]];
            const k = (a[2] - c[2]) / L;
            const m = sqrt(max(0, 1 - k ^ 2));
            var pts = [];
            for (var sgn in [1, -1])
            {
                const u = [d[0] * k + n[0] * m * sgn, d[1] * k + n[1] * m * sgn];
                pts = append(pts, [a[0] + u[0] * a[2], a[1] + u[1] * a[2]]);
                pts = append(pts, [c[0] + u[0] * c[2], c[1] + u[1] * c[2]]);
            }
            q = append(q, ssPrismX(context, id + ("h" ~ i), x, [pts[0], pts[1], pts[3], pts[2]], t));
        }
    }
    opBoolean(context, id + "u", { "tools" : qUnion(q), "operationType" : BooleanOperationType.UNION });
    return qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), vector(x + t / 2, circles[0][0], circles[0][1]) * meter)));
}

/** Holes along X through a plate (y, z, r list). */
function ssHolesX(context is Context, id is Id, target is Query, x0 is number, x1 is number, holes is array)
{
    var tools = [];
    for (var i = 0; i < size(holes); i += 1)
    {
        const h = holes[i];
        tools = append(tools, ssCyl(context, id + ("h" ~ i), vector(min(x0, x1) - 0.002, h[0], h[1]), vector(max(x0, x1) + 0.002, h[0], h[1]), h[2]));
    }
    if (size(tools) > 0)
        opBoolean(context, id + "s", { "tools" : qUnion(tools), "targets" : target, "operationType" : BooleanOperationType.SUBTRACTION });
}

/** Round every sharp (non-smooth) edge of a body; tries the radii in order and returns the radius used (0 = none). */
function ssRoundAll(context is Context, id is Id, body is Query, radii is array) returns number
{
    var sharp = [];
    for (var e in evaluateQuery(context, qOwnedByBody(body, EntityType.EDGE)))
    {
        const cv = try silent(evEdgeConvexity(context, { "edge" : e }));
        if (cv != undefined && cv != EdgeConvexityType.SMOOTH)
            sharp = append(sharp, e);
    }
    if (size(sharp) == 0)
        return 0;
    for (var i = 0; i < size(radii); i += 1)
    {
        var ok = false;
        try silent
        {
            opFillet(context, id + ("f" ~ i), { "entities" : qUnion(sharp), "radius" : radii[i] * meter });
            ok = true;
        }
        if (ok)
            return radii[i];
    }
    return 0;
}

/** Edge-break chamfer on every sharp edge (machined parts); returns true if applied. */
function ssBreakAll(context is Context, id is Id, body is Query, w is number) returns boolean
{
    var ok = false;
    try silent
    {
        opChamfer(context, id, { "entities" : qOwnedByBody(body, EntityType.EDGE), "chamferType" : ChamferType.EQUAL_OFFSETS, "width" : w * meter });
        ok = true;
    }
    return ok;
}

/** Helical compression spring between two points: coil diameter Dm, wire d, pitch p (closed ground ends not modeled). */
function ssSpring(context is Context, id is Id, a is Vector, b is Vector, Dm is number, d is number) returns Query
{
    const ax = normalize(b - a);
    const L = norm(b - a);
    const pitch = max(d * 1.6, L / 6);
    const turns = L / pitch;
    const perp = perpendicularVector(ax);
    const s0 = a + perp * (Dm / 2);
    opHelix(context, id + "hx", { "direction" : ax, "axisStart" : a * meter, "startPoint" : s0 * meter, "interval" : [0, turns], "clockwise" : false,
                "helicalPitch" : pitch * meter, "spiralPitch" : 0 * meter });
    const tng = normalize(cross(ax, perp) * (PI * Dm) + ax * pitch);
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(s0 * meter, tng, perp) });
    skCircle(sk, "c", { "center" : vector(0, 0) * meter, "radius" : d / 2 * meter });
    skSolve(sk);
    opSweep(context, id + "sw", { "profiles" : qSketchRegion(id + "sk"), "path" : qCreatedBy(id + "hx", EntityType.EDGE) });
    opDeleteBodies(context, id + "del", { "entities" : qUnion([qCreatedBy(id + "sk"), qCreatedBy(id + "hx")]) });
    return qCreatedBy(id + "sw", EntityType.BODY);
}

/** Bent round tube through points with bend radius R (straight segments + revolved bends), unioned. */
function ssBentTube(context is Context, id is Id, pts is array, R is number, od is number, w is number) returns Query
{
    const n = size(pts);
    var dirs = [];
    for (var i = 0; i < n - 1; i += 1)
        dirs = append(dirs, normalize(pts[i + 1] - pts[i]));
    var trim = [0];
    for (var i = 1; i < n - 1; i += 1)
    {
        const th = acos(max(-1, min(1, dot(dirs[i - 1], dirs[i])))) / radian;
        trim = append(trim, R * tan(th / 2 * radian));
    }
    trim = append(trim, 0);
    var made = [];
    for (var i = 0; i < n - 1; i += 1)
    {
        const a = pts[i] + dirs[i] * trim[i];
        const b = pts[i + 1] - dirs[i] * trim[i + 1];
        if (norm(b - a) < -1e-9)
            throw regenError("Bent tube segment too short for its bend radius.");
        if (norm(b - a) > 1e-6)
            made = append(made, ssTube(context, id + ("s" ~ i), a, b, od / 2, od / 2 - w));
        if (i < n - 2)
        {
            const d1 = dirs[i];
            const d2 = dirs[i + 1];
            const th = acos(max(-1, min(1, dot(d1, d2)))) / radian;
            if (th > 1e-4)
            {
                const nr = normalize(d2 - d1 * dot(d2, d1));
                const c = b + nr * R;
                const ax = normalize(cross(b - c, d1));
                const sk = newSketchOnPlane(context, id + ("bs" ~ i), { "sketchPlane" : plane(b * meter, d1, nr) });
                skCircle(sk, "o", { "center" : vector(0, 0) * meter, "radius" : od / 2 * meter });
                skCircle(sk, "i", { "center" : vector(0, 0) * meter, "radius" : (od / 2 - w) * meter });
                skSolve(sk);
                opRevolve(context, id + ("b" ~ i), { "entities" : qSketchRegion(id + ("bs" ~ i), true), "axis" : line(c * meter, ax), "angleForward" : th * radian });
                opDeleteBodies(context, id + ("dbs" ~ i), { "entities" : qCreatedBy(id + ("bs" ~ i)) });
                made = append(made, qCreatedBy(id + ("b" ~ i), EntityType.BODY));
            }
        }
    }
    if (size(made) > 1)
        opBoolean(context, id + "u", { "tools" : qUnion(made), "operationType" : BooleanOperationType.UNION });
    const probe = pts[0] + dirs[0] * 0.005 + perpendicularVector(dirs[0]) * (od / 2 - w / 2);
    return qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), probe * meter)));
}

/** 2D helpers in the seat side profile (s forward of the backbone face, h above the seat pan top). */
function ssLerp(a is array, b is array, t is number) returns array
{
    return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
}

/** Unit normal of segment a-b: side +1 = left (-dh, ds), -1 = right. */
function ssNrm(a is array, b is array, side is number) returns array
{
    const L = sqrt((b[0] - a[0]) ^ 2 + (b[1] - a[1]) ^ 2);
    return [-(b[1] - a[1]) / L * side, (b[0] - a[0]) / L * side];
}

function ssSlab(a is array, b is array, t is number, side is number) returns array
{
    const n = ssNrm(a, b, side);
    return [a, b, [b[0] + n[0] * t, b[1] + n[1] * t], [a[0] + n[0] * t, a[1] + n[1] * t]];
}

/** Intersection of line p + t d with line q + u e (2D). */
function ssX(p is array, d is array, q is array, e is array) returns array
{
    const den = d[0] * e[1] - d[1] * e[0];
    const t = ((q[0] - p[0]) * e[1] - (q[1] - p[1]) * e[0]) / den;
    return [p[0] + d[0] * t, p[1] + d[1] * t];
}

/** Hexagon prism along an arbitrary axis (nut): center c of the near face, axis ax, across-flats af, thickness t. */
function ssHexAx(context is Context, id is Id, c is Vector, ax is Vector, af is number, t is number) returns Query
{
    const pl = plane(c * meter, ax, perpendicularVector(ax));
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    const rc = af / 2 / cos(30 * degree);
    var p2 = [];
    for (var i = 0; i <= 6; i += 1)
        p2 = append(p2, vector(rc * cos((30 + 60 * (i % 6)) * degree), rc * sin((30 + 60 * (i % 6)) * degree)) * meter);
    skPolyline(sk, "pl", { "points" : p2 });
    skCircle(sk, "h", { "center" : vector(0, 0) * meter, "radius" : af * 0.33 * meter });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk", true), "direction" : ax, "endBound" : BoundingType.BLIND, "endDepth" : t * meter });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk") });
    return qCreatedBy(id + "ex", EntityType.BODY);
}


annotation { "Feature Type Name" : "Ride Seat Station", "Feature Type Description" :
        "One manufacturable rider station for the ride gondola (RC-330): molded FRP seat and cushions, over-shoulder restraint on a keyed pivot shaft in bushed bearing brackets, hydraulic lock 1 and two-pawl ratchet lock 2 with sensors, built in the gondola frame." }
export const rideSeatStation = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Seat number (1 = left / -X)" }
        isInteger(definition.seatNo, { (unitless) : [1, 1, 2] } as IntegerBoundSpec);
        annotation { "Name" : "Build the shared lock cover (once per gondola)", "Default" : true }
        definition.buildCover is boolean;
        annotation { "Group Name" : "Gondola interface (synced from Ride Gondola)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Seats in the gondola" }
            isInteger(definition.seats, { (unitless) : [1, 2, 2] } as IntegerBoundSpec);
            annotation { "Name" : "Seat pitch" }
            isLength(definition.pitch, { (meter) : [0.5, 0.66, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Flange axis above seat pan" }
            isLength(definition.flangeAboveSeat, { (meter) : [0, 0.30, 0.8] } as LengthBoundSpec);
            annotation { "Name" : "Backbone top above seat pan" }
            isLength(definition.backboneTop, { (meter) : [0.4, 0.80, 1.2] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS width" }
            isLength(definition.bb, { (meter) : [0.05, 0.10, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS depth" }
            isLength(definition.bd, { (meter) : [0.04, 0.06, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Adapter plate thickness" }
            isLength(definition.tA, { (meter) : [0.02, 0.03, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Hub plate thickness" }
            isLength(definition.tH, { (meter) : [0.01, 0.016, 0.05] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Restraint and locks" }
        {
            annotation { "Name" : "Restraint open angle (0 = closed and locked)" }
            isAngle(definition.restOpen, { (degree) : [0, 0, 70] } as AngleBoundSpec);
            annotation { "Name" : "Restraint CHS OD", "UIHint" : ["CAN_BE_TOLERANT"] }
            isLength(definition.restOd, { (meter) : [0.03, 0.0483, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Restraint CHS wall" }
            isLength(definition.restWall, { (meter) : [0.002, 0.004, 0.01] } as LengthBoundSpec);
            annotation { "Name" : "Bend radius (x OD)" }
            isReal(definition.bendK, { (unitless) : [1.5, 3, 6] } as RealBoundSpec);
            annotation { "Name" : "Pivot shaft diameter", "UIHint" : ["CAN_BE_TOLERANT"] }
            isLength(definition.shaftDia, { (meter) : [0.03, 0.04, 0.06] } as LengthBoundSpec);
            annotation { "Name" : "Lock 1 cylinder bore", "UIHint" : ["CAN_BE_TOLERANT"] }
            isLength(definition.lockBore, { (meter) : [0.025, 0.04, 0.06] } as LengthBoundSpec);
            annotation { "Name" : "Lock 1 lever arm" }
            isLength(definition.lockLever, { (meter) : [0.07, 0.10, 0.15] } as LengthBoundSpec);
            annotation { "Name" : "Lock 1 rated holding pressure (bar)" }
            isReal(definition.lockPmax, { (unitless) : [50, 250, 400] } as RealBoundSpec);
            annotation { "Name" : "Lock 2 ratchet tooth radius" }
            isLength(definition.ratR, { (meter) : [0.07, 0.09, 0.12] } as LengthBoundSpec);
            annotation { "Name" : "Lock 2 ratchet / pawl thickness", "UIHint" : ["CAN_BE_TOLERANT"] }
            isLength(definition.ratT, { (meter) : [0.01, 0.015, 0.03] } as LengthBoundSpec);
            annotation { "Name" : "Pawl / clevis pin diameter" }
            isLength(definition.pinDia, { (meter) : [0.01, 0.016, 0.03] } as LengthBoundSpec);
            annotation { "Name" : "Alloy steel yield, 42CrMo4 QT (MPa)" }
            isReal(definition.alloyFy, { (unitless) : [300, 650, 1100] } as RealBoundSpec);
        }
        annotation { "Group Name" : "Load case (ASTM F2291 / EN 13814, verify)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Patron mass (kg)" }
            isReal(definition.riderMass, { (unitless) : [50, 136.078, 200] } as RealBoundSpec);
            annotation { "Name" : "E-stop load factor (g)" }
            isReal(definition.nEs, { (unitless) : [1, 2.0, 8] } as RealBoundSpec);
            annotation { "Name" : "Impact factor" }
            isReal(definition.impact, { (unitless) : [1, 1.2, 3] } as RealBoundSpec);
            annotation { "Name" : "Safety factor on yield" }
            isReal(definition.sf, { (unitless) : [1, 1.33, 4] } as RealBoundSpec);
        }
        annotation { "Group Name" : "Manufacturing (MBD)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Add MBD dimensions", "Default" : true }
            definition.doMbd is boolean;
        }
        annotation { "Group Name" : "Design intent (prompt history)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Summary", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptSummary is string;
            annotation { "Name" : "v1 (2026-10-09)", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptV1 is string;
            annotation { "Name" : "v2 (2026-10-09)", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptV2 is string;
        }
    }
    {
        // ---------------- layout (gondola frame, m) ----------------
        const nS = definition.seats;
        const n = min(definition.seatNo, nS);
        const yB = (definition.tA + definition.tH) / meter;
        const yF = yB + definition.bd / meter;
        const zS = -definition.flangeAboveSeat / meter;
        const v1 = zS + definition.backboneTop / meter;
        const xc = (n - 1 - (nS - 1) / 2) * definition.pitch / meter;
        const sgn = (nS == 1 || xc > 0) ? 1 : -1;
        const sR = definition.shaftDia / meter / 2;
        const rOd = definition.restOd / meter;
        const rW = definition.restWall / meter;
        const R = definition.ratR / meter;
        const tR = definition.ratT / meter;
        const pR = definition.pinDia / meter / 2;
        const lev = definition.lockLever / meter;
        const P2 = function(arr) { var o = []; for (var q in arr) o = append(o, [yF + q[0], zS + q[1]]); return o; };
        const V3 = function(x, sh) { return vector(x, yF + sh[0], zS + sh[1]); };
        const at = function(p) { return qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), p * meter))); };
        const S = "Seat " ~ n ~ " - ";
        const Rn = "Restraint " ~ n ~ " - ";
        const L1 = "Lock 1 (seat " ~ n ~ ") - ";
        const L2 = "Lock 2 (seat " ~ n ~ ") - ";
        var parts = [];     // [query, name, kind, group]
        var notes = [];

        // ================= SEAT: molded FRP bucket =================
        const e = 0.0045;
        const hw = 0.25;
        const A = [0.14, 0];
        const B = [0.58, 0.062];
        const D = [0.14 - 0.12 * 0.97 / 0.84, 0.97];   // back line extended: headrest above the P95 head center
        const nPan = ssNrm(A, B, -1);
        const nBk = ssNrm(A, D, 1);
        const dAB = [B[0] - A[0], B[1] - A[1]];
        const dAD = [D[0] - A[0], D[1] - A[1]];
        const pOut = [A[0] + nPan[0] * e, A[1] + nPan[1] * e];
        const bOut = [A[0] + nBk[0] * e, A[1] + nBk[1] * e];
        const corner = ssX(pOut, dAB, bOut, dAD);
        const Do = [D[0] + nBk[0] * e, D[1] + nBk[1] * e];
        const sFr = 0.60;
        const frBot = [sFr, pOut[1] + (sFr - pOut[0]) * dAB[1] / dAB[0]];
        const env = [Do, corner, frBot, [sFr, 0.19], [0.34, 0.21], [0.17, 0.47], [D[0] + 0.015, D[1]]];
        const blk = ssPrismX(context, id + "blk", xc - hw, P2(env), 2 * hw);
        const fq = function(a, b) { const m = ssLerp(a, b, 0.5); return qContainsPoint(qOwnedByBody(blk, EntityType.FACE), V3(xc, m) * meter); };
        const fBack = fq(Do, corner);
        const fPan = fq(corner, frBot);
        const caps = qGeometry(qParallelPlanes(qOwnedByBody(blk, EntityType.FACE), vector(1, 0, 0)), GeometryType.PLANE);
        // outer form radii before shelling: back-to-pan junction R40, side edges R18
        const jn = qIntersection([qAdjacent(fBack, AdjacencyType.EDGE, EntityType.EDGE), qAdjacent(fPan, AdjacencyType.EDGE, EntityType.EDGE)]);
        try silent
        {
            opFillet(context, id + "fj", { "entities" : jn, "radius" : 0.04 * meter });
        }
        const sideE = qIntersection([qAdjacent(caps, AdjacencyType.EDGE, EntityType.EDGE),
                                     qUnion([qAdjacent(fq(Do, corner), AdjacencyType.EDGE, EntityType.EDGE), qAdjacent(fq(corner, frBot), AdjacencyType.EDGE, EntityType.EDGE),
                                             qAdjacent(qGeometry(qOwnedByBody(blk, EntityType.FACE), GeometryType.CYLINDER), AdjacencyType.EDGE, EntityType.EDGE)])]);
        var sideOk = false;
        for (var r in [0.018, 0.012, 0.008])
        {
            if (sideOk)
                break;
            try silent
            {
                opFillet(context, id + ("fs" ~ round(r * 1000)), { "entities" : sideE, "radius" : r * meter });
                sideOk = true;
            }
        }
        // hollow to a 6 mm molded wall, open at the top and front
        const openF = qUnion([fq(frBot, [sFr, 0.19]), fq([sFr, 0.19], [0.34, 0.21]), fq([0.34, 0.21], [0.17, 0.47]), fq([0.17, 0.47], [D[0] + 0.015, D[1]]), fq([D[0] + 0.015, D[1]], Do)]);
        opShell(context, id + "shl", { "entities" : openF, "thickness" : e * meter });
        // headrest tongue: notch the back and side walls above 0.70 outside +/-130 mm (clears the restraint arms)
        var notch = [];
        for (var sd in [-1, 1])
            notch = append(notch, ssBox(context, id + ("nt" ~ (sd + 1)), vector(xc + sd * 0.13, yF - 0.05, zS + 0.70), vector(xc + sd * 0.30, yF + 0.30, zS + 1.2)));
        // belt slot through the pan
        notch = append(notch, ssBox(context, id + "bsl", vector(xc - 0.028, yF + 0.530, zS - 0.03), vector(xc + 0.028, yF + 0.538, zS + 0.03)));
        opBoolean(context, id + "ntS", { "tools" : qUnion(notch), "targets" : blk, "operationType" : BooleanOperationType.SUBTRACTION });
        const rimR = ssRoundAll(context, id + "rim", blk, [0.0028, 0.002, 0.0012]);
        if (rimR == 0)
            notes = append(notes, "seat shell rim round failed");
        parts = append(parts, [blk, S ~ "Bucket shell, molded FRP 4.5 mm, contoured (8 deg pan, 9 deg recline, bolsters, headrest tongue), all edges radiused", "G", "SEAT"]);
        // ---- cushions: molded PU foam (integral skin), marine vinyl, radiused
        const cS = ssPrismX(context, id + "cuS", xc - 0.215, P2(ssSlab(ssLerp(A, B, 0.05), ssLerp(A, B, 0.93), 0.06, 1)), 0.43);
        const sl2 = ssBox(context, id + "bsl2", vector(xc - 0.028, yF + 0.530, zS - 0.03), vector(xc + 0.028, yF + 0.538, zS + 0.10));
        opBoolean(context, id + "cuSs", { "tools" : sl2, "targets" : cS, "operationType" : BooleanOperationType.SUBTRACTION });
        ssRoundAll(context, id + "cuSr", cS, [0.02, 0.012, 0.006, 0.003]);
        parts = append(parts, [cS, S ~ "Seat cushion 60 mm, molded PU foam, marine vinyl, radiused edges", "P", "SEAT"]);
        const bA = ssLerp(A, D, 0.078);
        const bB = ssLerp(A, D, 0.624);
        const cB = ssPrismX(context, id + "cuB", xc - 0.21, P2(ssSlab(bA, bB, 0.05, -1)), 0.42);
        const lumC = ssLerp(A, D, 0.208);
        const nF = ssNrm(A, D, -1);
        const lumP = [lumC[0] + nF[0] * 0.045, lumC[1] + nF[1] * 0.045];
        const lum = ssCyl(context, id + "lum", V3(xc - 0.19, lumP), V3(xc + 0.19, lumP), 0.022);
        opBoolean(context, id + "cuBu", { "tools" : qUnion([cB, lum]), "operationType" : BooleanOperationType.UNION });
        const cBq = at(V3(xc, [ssLerp(bA, bB, 0.5)[0] + nF[0] * 0.025, ssLerp(bA, bB, 0.5)[1] + nF[1] * 0.025]));
        ssRoundAll(context, id + "cuBr", cBq, [0.015, 0.01, 0.006, 0.003]);
        parts = append(parts, [cBq, S ~ "Back cushion 50 mm with lumbar roll, molded PU foam, marine vinyl", "P", "SEAT"]);
        const hA = ssLerp(A, D, 0.68);
        const hB = ssLerp(A, D, 0.985);
        const cH = [ssPrismX(context, id + "cuH", xc - 0.085, P2(ssSlab(hA, hB, 0.06, -1)), 0.17),
                    ssPrismX(context, id + "cuWL", xc - 0.105, P2(ssSlab(hA, hB, 0.10, -1)), 0.02),
                    ssPrismX(context, id + "cuWR", xc + 0.085, P2(ssSlab(hA, hB, 0.10, -1)), 0.02)];
        opBoolean(context, id + "cuHU", { "tools" : qUnion(cH), "operationType" : BooleanOperationType.UNION });
        const cHq = at(V3(xc, [ssLerp(hA, hB, 0.5)[0] + nF[0] * 0.03, ssLerp(hA, hB, 0.5)[1] + nF[1] * 0.03]));
        ssRoundAll(context, id + "cuHr", cHq, [0.012, 0.008, 0.005, 0.003]);
        parts = append(parts, [cHq, S ~ "Headrest with head bolsters, molded PU foam, marine vinyl", "P", "SEAT"]);
        const sbP = [[0.18, 0.075], [0.54, 0.12], [0.54, 0.185], [0.34, 0.205], [0.18, 0.44], [0.115, 0.44]];
        for (var sd in [-1, 1])
        {
            const xs0 = sd < 0 ? xc - hw + e + 0.001 : xc + hw - e - 0.027;
            const q = ssPrismX(context, id + ("cuS" ~ (sd + 1)), xs0, P2(sbP), 0.026);
            ssRoundAll(context, id + ("cuSr" ~ (sd + 1)), q, [0.01, 0.006, 0.003]);
            parts = append(parts, [q, S ~ "Side bolster pad " ~ (sd < 0 ? "L" : "R") ~ ", PU foam, marine vinyl", "P", "SEAT"]);
        }
        // seat mount spacers (4x, molded-in M8 inserts in the shell) on the platform
        const hOut = function(s) { return pOut[1] + (s - pOut[0]) * dAB[1] / dAB[0]; };
        for (var i = 0; i < 4; i += 1)
        {
            const sm = [0.21, 0.50][i % 2];
            const xm = xc + (i < 2 ? -0.17 : 0.17);
            const q = ssPrismX(context, id + ("msp" ~ i), xm - 0.02, P2([[sm - 0.02, -0.012], [sm + 0.02, -0.012], [sm + 0.02, hOut(sm + 0.02) - 0.0005], [sm - 0.02, hOut(sm - 0.02) - 0.0005]]), 0.04);
            ssRoundAll(context, id + ("mspr" ~ i), q, [0.003, 0.0015]);
            parts = append(parts, [q, S ~ "Seat mount spacer 40 x 40, 6061-T6, M8 through to the molded insert", "A", "SEAT"]);
        }
        // secondary belt: lower anchor plate under the pan
        const anc = ssPrismX(context, id + "anc", xc - 0.035, P2([[0.505, hOut(0.505) - 0.004], [0.565, hOut(0.565) - 0.004], [0.565, hOut(0.565) - 0.0005], [0.505, hOut(0.505) - 0.0005]]), 0.07);
        ssHolesX(context, id + "ancH", anc, xc - 0.04, xc + 0.04, []);
        ssRoundAll(context, id + "ancr", anc, [0.0015, 0.001]);
        parts = append(parts, [anc, S ~ "Belt lower anchor plate, 4 mm stainless 1.4301, through-bolted 2 x M8", "S", "SEAT"]);

        // ================= RESTRAINT =================
        const yp = (yB + yF) / 2;
        const zp = v1 + 0.055;
        const Pv = [yp - yF, zp - zS];
        const P1 = [0.22, 0.80];           // path tuned with the Rider Fit check: lap bar meets the thighs first for 1.40 m to P95
        const P2p = [0.50, 0.50];
        const P3 = [0.57, 0.24];
        const xa = 0.16;
        const L01 = sqrt((P1[0] - Pv[0]) ^ 2 + (P1[1] - Pv[1]) ^ 2);
        const P0 = ssLerp(Pv, P1, 0.022 / L01);       // arm ends sit in the torque tube wall (welded)
        const arm = ssBentTube(context, id + "arm", [V3(xc - xa, P0), V3(xc - xa, P1), V3(xc - xa, P2p), V3(xc - xa, P3),
                                                     V3(xc + xa, P3), V3(xc + xa, P2p), V3(xc + xa, P1), V3(xc + xa, P0)], definition.bendK * rOd, rOd, rW);
        var wq = [arm];
        // torque tube 70 x 6 (arms welded on), welded end flanges carrying the bolted lock lever (inboard) and ratchet sector (outboard)
        const tOd = 0.030;
        const xTi = xc - sgn * 0.285;
        const xTo = xc + sgn * 0.260;
        wq = append(wq, ssTube(context, id + "tt", vector(min(xTi, xTo), yp, zp), vector(max(xTi, xTo), yp, zp), tOd, tOd - 0.0045));
        wq = append(wq, ssTube(context, id + "fli", vector(xTi, yp, zp), vector(xTi + sgn * 0.010, yp, zp), 0.06, tOd - 0.0045));
        wq = append(wq, ssTube(context, id + "flo", vector(xTo, yp, zp), vector(xTo - sgn * 0.010, yp, zp), 0.06, tOd - 0.0045));
        // belt tab under the lap bar (webbing slot)
        const tabP = V3(xc, P3);
        const tab = ssBox(context, id + "tab", vector(xc - 0.03, tabP[1] - 0.0025, tabP[2] - 0.075), vector(xc + 0.03, tabP[1] + 0.0025, tabP[2] - rOd / 2 + 0.003));
        wq = append(wq, tab);
        opBoolean(context, id + "wU", { "tools" : qUnion(wq), "operationType" : BooleanOperationType.UNION });
        const weld = at(V3(xc - xa + (rOd - rW) / 2, ssLerp(P1, P2p, 0.5)));
        const tslot = ssBox(context, id + "tsl", vector(xc - 0.026, tabP[1] - 0.004, tabP[2] - 0.068), vector(xc + 0.026, tabP[1] + 0.004, tabP[2] - 0.062));
        // flange bolt pattern: 6 x M10 tapped (8.5) on PCD 96 + 2 x dowel 8 H7
        var fh = [];
        for (var i = 0; i < 8; i += 1)
        {
            const ang = (i < 6 ? 30 + 60 * i : (i == 6 ? 0 : 180)) * degree;
            const r = i < 6 ? 0.00425 : 0.004;
            fh = append(fh, [yp + 0.048 * cos(ang), zp + 0.048 * sin(ang), r]);
        }
        var cut = [tslot];
        for (var i = 0; i < size(fh); i += 1)
        {
            cut = append(cut, ssCyl(context, id + ("fhi" ~ i), vector(xTi - sgn * 0.002, fh[i][0], fh[i][1]), vector(xTi + sgn * 0.012, fh[i][0], fh[i][1]), fh[i][2]));
            cut = append(cut, ssCyl(context, id + ("fho" ~ i), vector(xTo + sgn * 0.002, fh[i][0], fh[i][1]), vector(xTo - sgn * 0.012, fh[i][0], fh[i][1]), fh[i][2]));
        }
        opBoolean(context, id + "wK", { "tools" : qUnion(cut), "targets" : weld, "operationType" : BooleanOperationType.SUBTRACTION });
        ssRoundAll(context, id + "wR", weld, [0.001, 0.0006]);
        parts = append(parts, [weld, Rn ~ "Over-shoulder restraint weldment: " ~ ssF(rOd * 1000, 1) ~ " x " ~ ssF(rW * 1000, 1) ~ " CHS (bend R " ~ ssF(definition.bendK * rOd * 1000, 0) ~ ") on a 60 x 4.5 torque tube, 2 end flanges 120 x 10 (6 x M10 + 2 dowels), belt tab (S355)", "S", "RESTRAINT"]);
        var moving = [weld];
        // pads (PU integral skin, radiused ends); the tube is hollow - remove the core left in its bore
        const padA = ssLerp(Pv, P1, 0.85);
        const padB = ssLerp(P1, P2p, 0.5);
        var pads = [];
        for (var sd in [-1, 1])
        {
            const x = xc + sd * xa;
            const c1 = ssCyl(context, id + ("pa" ~ (sd + 1)), V3(x, padA), V3(x, ssLerp(padA, P1, 1.12)), 0.05);
            const c2 = ssCyl(context, id + ("pb" ~ (sd + 1)), V3(x, ssLerp(padB, P1, 1.1)), V3(x, padB), 0.05);
            opBoolean(context, id + ("pu" ~ (sd + 1)), { "tools" : qUnion([c1, c2]), "operationType" : BooleanOperationType.UNION });
            pads = append(pads, [at(V3(x + 0.037, P1)), "Shoulder yoke pad " ~ (sd < 0 ? "L" : "R"), x + 0.037, P1, x, ssLerp(padA, P1, 0.5)]);
        }
        ssCyl(context, id + "pl", V3(xc - 0.06, P3), V3(xc + 0.06, P3), 0.042);
        pads = append(pads, [qCreatedBy(id + "pl", EntityType.BODY), "Lap bar pad", xc + 0.035, P3, xc + 0.04, P3]);
        for (var i = 0; i < size(pads); i += 1)
        {
            opBoolean(context, id + ("pS" ~ i), { "tools" : weld, "targets" : pads[i][0], "operationType" : BooleanOperationType.SUBTRACTION, "keepTools" : true });
            const core = qContainsPoint(qAllModifiableSolidBodies(), vector(pads[i][4], yF + pads[i][5][0], zS + pads[i][5][1]) * meter);
            const cores = qSubtraction(core, weld);
            if (size(evaluateQuery(context, cores)) > 0)
                opDeleteBodies(context, id + ("pK" ~ i), { "entities" : cores });
            const pq = at(vector(pads[i][2], yF + pads[i][3][0], zS + pads[i][3][1] - (i == 2 ? 0.035 : 0)));
            ssRoundAll(context, id + ("pR" ~ i), pq, [0.015, 0.01, 0.006]);
            parts = append(parts, [pq, Rn ~ pads[i][1] ~ ", molded PU integral skin, radiused ends", "P", "RESTRAINT"]);
            moving = append(moving, pq);
        }
        // belt webbing + buckle
        const ba = [0.534, hOut(0.534) - 0.004];
        const bb2 = [P3[0], P3[1] - 0.065];
        const web = ssPrismX(context, id + "web", xc - 0.025, P2(ssSlab(ba, bb2, 0.003, 1)), 0.05);
        parts = append(parts, [web, Rn ~ "Secondary crotch belt, 50 mm polyester webbing, sewn loops", "B", "RESTRAINT"]);
        const bm = ssLerp(ba, bb2, 0.55);
        const bkl = ssBox(context, id + "bkl", V3(xc - 0.03, [bm[0] - 0.011, bm[1] - 0.035]), V3(xc + 0.03, [bm[0] + 0.011, bm[1] + 0.035]));
        ssRoundAll(context, id + "bklr", bkl, [0.005, 0.003]);
        parts = append(parts, [bkl, Rn ~ "Belt buckle, key release (operator only)", "E", "RESTRAINT"]);

        // ---- split bearing pedestals (welded to the top rail) + bolted caps + 2 flanged composite bushings 70 x 75 each
        const xl = xc - sgn * 0.2925;           // lock 1 lever plane (between the seats)
        const xr = xc + sgn * (0.2605 + definition.ratT / meter / 2);   // lock 2 sector plane (just outboard of the end flange)
        const hro = 0.045;
        const hri = 0.0325;
        var outboardPed = undefined;
        for (var sd in [-1, 1])
        {
            const xb = xc + sd * 0.2135;
            const ring = ssTube(context, id + ("pdr" ~ (sd + 1)), vector(xb - 0.0225, yp, zp), vector(xb + 0.0225, yp, zp), hro, hri);
            const top = ssBox(context, id + ("pdt" ~ (sd + 1)), vector(xb - 0.03, yp - 0.06, zp), vector(xb + 0.03, yp + 0.06, zp + 0.06));
            opBoolean(context, id + ("pdS" ~ (sd + 1)), { "tools" : top, "targets" : ring, "operationType" : BooleanOperationType.SUBTRACTION });
            var lst = [ring, ssBox(context, id + ("pdb" ~ (sd + 1)), vector(xb - 0.0225, yp - 0.055, v1), vector(xb + 0.0225, yp + 0.055, v1 + 0.008))];
            for (var k in [-1, 1])
                lst = append(lst, ssBox(context, id + ("pdl" ~ (sd + 1) ~ (k + 1)), vector(xb - 0.0225, yp + k * 0.035 - (k > 0 ? 0 : 0.02), v1), vector(xb + 0.0225, yp + k * 0.035 + (k > 0 ? 0.02 : 0), zp)));
            if (sd == sgn)
                lst = append(lst, ssPrismX(context, id + "pdP", sd > 0 ? xb + 0.0225 : xb - 0.0325,
                            [[yp - 0.03, v1], [yp + 0.14, v1], [yp + 0.16, zp], [yp + 0.155, zp + 0.07], [yp + 0.10, zp + 0.125], [yp + 0.03, zp + 0.15], [yp - 0.03, zp + 0.10]], 0.010));
            opBoolean(context, id + ("pdU" ~ (sd + 1)), { "tools" : qUnion(lst), "operationType" : BooleanOperationType.UNION });
            const ped = at(vector(xb, yp, v1 + 0.004));
            var bh = [];
            for (var k in [-1, 1])
                bh = append(bh, ssCyl(context, id + ("pdh" ~ (sd + 1) ~ (k + 1)), vector(xb, yp + k * 0.045, v1 + 0.012), vector(xb, yp + k * 0.045, zp + 0.001), 0.00425));
            opBoolean(context, id + ("pdhS" ~ (sd + 1)), { "tools" : qUnion(bh), "targets" : ped, "operationType" : BooleanOperationType.SUBTRACTION });
            if (sd == sgn)
                outboardPed = ped;
            else
            {
                ssRoundAll(context, id + ("pdR" ~ (sd + 1)), ped, [0.002, 0.001]);
                parts = append(parts, [ped, Rn ~ "Inboard bearing pedestal: split housing lower half 100 x 45, base and lugs (2 x M10 tapped), S355, welded to the top rail, bore line-reamed with the cap", "S", "FRAME"]);
            }
            // cap
            const cr = ssTube(context, id + ("cpr" ~ (sd + 1)), vector(xb - 0.0225, yp, zp), vector(xb + 0.0225, yp, zp), hro, hri);
            const bot = ssBox(context, id + ("cpb" ~ (sd + 1)), vector(xb - 0.03, yp - 0.06, zp - 0.06), vector(xb + 0.03, yp + 0.06, zp));
            opBoolean(context, id + ("cpS" ~ (sd + 1)), { "tools" : bot, "targets" : cr, "operationType" : BooleanOperationType.SUBTRACTION });
            var cl = [cr];
            for (var k in [-1, 1])
                cl = append(cl, ssBox(context, id + ("cpl" ~ (sd + 1) ~ (k + 1)), vector(xb - 0.0225, yp + k * 0.035 - (k > 0 ? 0 : 0.02), zp), vector(xb + 0.0225, yp + k * 0.035 + (k > 0 ? 0.02 : 0), zp + 0.016)));
            opBoolean(context, id + ("cpU" ~ (sd + 1)), { "tools" : qUnion(cl), "operationType" : BooleanOperationType.UNION });
            const cq = at(vector(xb, yp, zp + hri + 0.006));
            var ch = [];
            for (var k in [-1, 1])
                ch = append(ch, ssCyl(context, id + ("cph" ~ (sd + 1) ~ (k + 1)), vector(xb, yp + k * 0.045, zp - 0.001), vector(xb, yp + k * 0.045, zp + 0.02), 0.0055));
            opBoolean(context, id + ("cpH" ~ (sd + 1)), { "tools" : qUnion(ch), "targets" : cq, "operationType" : BooleanOperationType.SUBTRACTION });
            ssRoundAll(context, id + ("cpR" ~ (sd + 1)), cq, [0.002, 0.001]);
            parts = append(parts, [cq, Rn ~ "Bearing cap " ~ (sd == sgn ? "outboard" : "inboard") ~ ", S355 machined with its pedestal, 2 x M10 x 45 10.9", "S", "RESTRAINT"]);
            for (var k in [-1, 1])
            {
                const xe = xb + k * 0.0225;
                const bsh = ssTube(context, id + ("bsh" ~ (sd + 1) ~ (k + 1)), vector(xe - k * 0.020, yp, zp), vector(xe, yp, zp), hri, tOd + 0.0001);
                const fl = ssTube(context, id + ("bsf" ~ (sd + 1) ~ (k + 1)), vector(xe, yp, zp), vector(xe + k * 0.0015, yp, zp), hri + 0.0055, tOd + 0.0001);
                opBoolean(context, id + ("bsU" ~ (sd + 1) ~ (k + 1)), { "tools" : qUnion([bsh, fl]), "operationType" : BooleanOperationType.UNION });
                parts = append(parts, [at(vector(xe - k * 0.01, yp, zp + tOd + 0.001)), Rn ~ "Flanged composite bushing 60 x 65 x 20 (steel / bronze / PTFE, maintenance free)", "K", "RESTRAINT"]);
            }
        }

        // ================= LOCK 1: hydraulic lock cylinder (between the seats) =================
        const yc = yp + lev;
        const lv = ssLink(context, id + "lev", xl - 0.0075, 0.015, [[yp, zp, 0.06], [yc, zp, 0.022]]);
        var lvT = [ssCyl(context, id + "lvB", vector(xl - 0.01, yp, zp), vector(xl + 0.01, yp, zp), tOd - 0.008),
                   ssCyl(context, id + "lvP", vector(xl - 0.01, yc, zp), vector(xl + 0.01, yc, zp), pR + 0.0002)];
        for (var i = 0; i < size(fh); i += 1)
            lvT = append(lvT, ssCyl(context, id + ("lvh" ~ i), vector(xl - 0.01, fh[i][0], fh[i][1]), vector(xl + 0.01, fh[i][0], fh[i][1]), i < 6 ? 0.0055 : 0.004));
        opBoolean(context, id + "lvS", { "tools" : qUnion(lvT), "targets" : lv, "operationType" : BooleanOperationType.SUBTRACTION });
        ssBreakAll(context, id + "lvC", lv, 0.0008);
        parts = append(parts, [lv, L1 ~ "Lock lever " ~ ssF(lev * 1000, 0) ~ " mm, 15 mm 42CrMo4 QT, bolted to the inboard flange (6 x M10 x 30 10.9 + 2 dowels), pin hole H8", "K", "RESTRAINT"]);
        moving = append(moving, lv);
        // rod-end clevis DIN 71752 G16 x 32 (fork straddles the lever)
        var rcl = [];
        for (var k in [-1, 1])
            rcl = append(rcl, ssLink(context, id + ("rt" ~ (k + 1)), k < 0 ? xl - 0.0175 : xl + 0.0095, 0.008, [[yc, zp, 0.016], [yc, zp - 0.032, 0.016]]));
        rcl = append(rcl, ssCyl(context, id + "rcb", vector(xl, yc, zp - 0.064), vector(xl, yc, zp - 0.030), 0.0175));
        opBoolean(context, id + "rcU", { "tools" : qUnion(rcl), "operationType" : BooleanOperationType.UNION });
        const rclv = at(vector(xl, yc, zp - 0.05));
        opBoolean(context, id + "rcH", { "tools" : ssCyl(context, id + "rch", vector(xl - 0.03, yc, zp), vector(xl + 0.03, yc, zp), pR + 0.0002), "targets" : rclv, "operationType" : BooleanOperationType.SUBTRACTION });
        ssRoundAll(context, id + "rcR", rclv, [0.002, 0.001]);
        parts = append(parts, [rclv, L1 ~ "Rod-end clevis DIN 71752 G16 x 32, zinc plated (purchased)", "S", "LOCK1"]);
        // clevis pins ISO 2341 B with split pins (lever pin, base pin)
        const pinZ = [zp, zp - 0.32];
        for (var i = 0; i < 2; i += 1)
        {
            const z = pinZ[i];
            const pn = ssCyl(context, id + ("pn" ~ i), vector(xl - 0.022, yc, z), vector(xl + 0.026, yc, z), pR);
            const ph = ssCyl(context, id + ("ph" ~ i), vector(xl - 0.026, yc, z), vector(xl - 0.022, yc, z), pR + 0.004);
            opBoolean(context, id + ("pnU" ~ i), { "tools" : qUnion([pn, ph]), "operationType" : BooleanOperationType.UNION });
            const pq = at(vector(xl, yc, z));
            opBoolean(context, id + ("pnS" ~ i), { "tools" : ssCyl(context, id + ("pnh" ~ i), vector(xl + 0.022, yc, z - 0.01), vector(xl + 0.022, yc, z + 0.01), 0.0017), "targets" : pq, "operationType" : BooleanOperationType.SUBTRACTION });
            ssBreakAll(context, id + ("pnC" ~ i), pq, 0.0006);
            parts = append(parts, [pq, L1 ~ "Clevis pin ISO 2341 B " ~ ssF(2 * pR * 1000, 0) ~ " x 48, " ~ (i == 0 ? "rod end" : "base"), "K", "LOCK1"]);
            parts = append(parts, [ssCyl(context, id + ("sp" ~ i), vector(xl + 0.022, yc, z - 0.016), vector(xl + 0.022, yc, z + 0.016), 0.0015), L1 ~ "Split pin ISO 1234 3.2 x 32, " ~ (i == 0 ? "rod end" : "base"), "K", "LOCK1"]);
        }
        // piston rod, gland head, barrel, piston, cap with rear eye
        const rod = ssCyl(context, id + "rod", vector(xl, yc, zp - 0.245), vector(xl, yc, zp - 0.050), 0.008);
        ssBreakAll(context, id + "rodC", rod, 0.0008);
        parts = append(parts, [rod, L1 ~ "Piston rod 16 mm, 42CrMo4 induction hardened, hard chrome, M12 x 1.25 end", "K", "LOCK1"]);
        const gl = ssCyl(context, id + "gl", vector(xl, yc, zp - 0.130), vector(xl, yc, zp - 0.095), 0.029);
        const glB = ssBox(context, id + "glb", vector(xl - 0.012, yc + 0.02, zp - 0.122), vector(xl + 0.012, yc + 0.04, zp - 0.103));
        opBoolean(context, id + "glU", { "tools" : qUnion([gl, glB]), "operationType" : BooleanOperationType.UNION });
        const glq = at(vector(xl, yc + 0.02, zp - 0.112));
        opBoolean(context, id + "glS", { "tools" : qUnion([ssCyl(context, id + "glr", vector(xl, yc, zp - 0.14), vector(xl, yc, zp - 0.09), 0.0081),
                                                         ssCyl(context, id + "glp", vector(xl, yc + 0.024, zp - 0.1125), vector(xl, yc + 0.045, zp - 0.1125), 0.0055)]), "targets" : glq, "operationType" : BooleanOperationType.SUBTRACTION });
        ssRoundAll(context, id + "glR", glq, [0.0015, 0.0008]);
        parts = append(parts, [glq, L1 ~ "Gland head with rod seal, wiper and G1/4 port (C45 nitrided)", "K", "LOCK1"]);
        parts = append(parts, [ssTube(context, id + "bar", vector(xl, yc, zp - 0.270), vector(xl, yc, zp - 0.130), 0.025, definition.lockBore / meter / 2), L1 ~ "Barrel " ~ ssF(definition.lockBore / millimeter, 0) ~ " H8 x 5, E355 honed tube", "K", "LOCK1"]);
        parts = append(parts, [ssTube(context, id + "pis", vector(xl, yc, zp - 0.245), vector(xl, yc, zp - 0.215), definition.lockBore / meter / 2 - 0.0002, 0.0081), L1 ~ "Piston with PTFE bronze seals (bidirectional)", "K", "LOCK1"]);
        const cap = ssCyl(context, id + "cap", vector(xl, yc, zp - 0.300), vector(xl, yc, zp - 0.270), 0.029);
        const eye = ssLink(context, id + "eye", xl - 0.008, 0.016, [[yc, zp - 0.30, 0.02], [yc, zp - 0.32, 0.02]]);
        opBoolean(context, id + "capU", { "tools" : qUnion([cap, eye]), "operationType" : BooleanOperationType.UNION });
        const capq = at(vector(xl, yc, zp - 0.285));
        opBoolean(context, id + "capS", { "tools" : ssCyl(context, id + "caph", vector(xl - 0.02, yc, zp - 0.32), vector(xl + 0.02, yc, zp - 0.32), pR + 0.0002), "targets" : capq, "operationType" : BooleanOperationType.SUBTRACTION });
        ssRoundAll(context, id + "capR", capq, [0.0015, 0.0008]);
        parts = append(parts, [capq, L1 ~ "Cap end with rear eye and manifold face (C45)", "K", "LOCK1"]);
        // valve manifold (energize-to-open NC poppet), solenoid coil, connector, accumulator, steel tube
        const vb = ssBox(context, id + "vb", vector(xl - 0.0225, yc + 0.029, zp - 0.300), vector(xl + 0.0225, yc + 0.079, zp - 0.250));
        ssRoundAll(context, id + "vbR", vb, [0.002, 0.001]);
        parts = append(parts, [vb, L1 ~ "Valve manifold 6061-T6: NC poppet cartridge (spring closed = locked, energize to open), pilot check, test port", "A", "LOCK1"]);
        const coil = ssCyl(context, id + "coil", vector(xl, yc + 0.079, zp - 0.275), vector(xl, yc + 0.115, zp - 0.275), 0.0175);
        ssRoundAll(context, id + "coilR", coil, [0.002]);
        parts = append(parts, [coil, L1 ~ "Y" ~ n ~ "1 cartridge valve coil 24 VDC, IP65", "E", "LOCK1"]);
        const plug = ssBox(context, id + "plg", vector(xl - 0.014, yc + 0.083, zp - 0.2575), vector(xl + 0.014, yc + 0.111, zp - 0.2325));
        ssRoundAll(context, id + "plgR", plug, [0.002]);
        parts = append(parts, [plug, L1 ~ "Valve plug EN 175301-803 A with LED and suppressor", "E", "LOCK1"]);
        const acc = ssCyl(context, id + "acc", vector(xl, yc + 0.055, zp - 0.372), vector(xl, yc + 0.055, zp - 0.300), 0.016);
        ssRoundAll(context, id + "accR", acc, [0.004, 0.002]);
        parts = append(parts, [acc, L1 ~ "Piston accumulator 0.05 L, 20 bar N2 precharge (rod volume + thermal)", "H", "LOCK1"]);
        const tube = ssBentTube(context, id + "hyd", [vector(xl, yc + 0.040, zp - 0.1125), vector(xl, yc + 0.070, zp - 0.1125), vector(xl, yc + 0.070, zp - 0.2502)], 0.024, 0.008, 0.001);
        parts = append(parts, [tube, L1 ~ "Hydraulic tube 8 x 1 E235+N, 24 deg cone fittings, head port to manifold", "S", "LOCK1"]);
        // base clevis welded to the backbone center post
        const bp = ssBox(context, id + "bcb", vector(xl - 0.035, yF, zp - 0.360), vector(xl + 0.035, yF + 0.012, zp - 0.290));
        var bcl = [bp];
        for (var k in [-1, 1])
            bcl = append(bcl, ssLink(context, id + ("bcf" ~ (k + 1)), k < 0 ? xl - 0.0165 : xl + 0.0085, 0.008, [[yF + 0.03, zp - 0.32, 0.02], [yc, zp - 0.32, 0.02]]));
        opBoolean(context, id + "bcU", { "tools" : qUnion(bcl), "operationType" : BooleanOperationType.UNION });
        const bcq = at(vector(xl, yF + 0.006, zp - 0.33));
        opBoolean(context, id + "bcS", { "tools" : ssCyl(context, id + "bch", vector(xl - 0.03, yc, zp - 0.32), vector(xl + 0.03, yc, zp - 0.32), pR + 0.0002), "targets" : bcq, "operationType" : BooleanOperationType.SUBTRACTION });
        ssRoundAll(context, id + "bcR", bcq, [0.0015, 0.001]);
        parts = append(parts, [bcq, L1 ~ "Cylinder base clevis, laser-cut 8 + 12 mm S355, welded to the backbone center post", "S", "FRAME"]);

        // ================= LOCK 2: ratchet sector + two pawls (outboard) =================
        const t2 = tR / 2;
        var sec = [];
        const nT = 15;                        // 5 deg pitch: lock 2 re-engages within 2.5 deg with the two pawls half a pitch apart
        for (var k = 0; k < nT; k += 1)
        {
            const ph = (40 + 5 * k) * degree;
            sec = append(sec, [yp + (R - 0.006) * sin(ph), zp + (R - 0.006) * cos(ph)]);   // root at the locking face
            sec = append(sec, [yp + R * sin(ph), zp + R * cos(ph)]);                         // tip (radial locking face)
        }
        sec = append(sec, [yp + (R - 0.006) * sin(115 * degree), zp + (R - 0.006) * cos(115 * degree)]);
        sec = append(sec, [yp + 0.03 * sin(115 * degree), zp + 0.03 * cos(115 * degree)]);
        sec = append(sec, [yp + 0.03 * sin(40 * degree), zp + 0.03 * cos(40 * degree)]);
        const fan = ssPrismX(context, id + "fan", xr - t2, sec, tR);
        const hub = ssCyl(context, id + "hub", vector(xr - t2, yp, zp), vector(xr + t2, yp, zp), 0.06);
        opBoolean(context, id + "secU", { "tools" : qUnion([fan, hub]), "operationType" : BooleanOperationType.UNION });
        const secq = at(vector(xr, yp, zp - 0.045));
        var secT = [ssCyl(context, id + "secB", vector(xr - 0.02, yp, zp), vector(xr + 0.02, yp, zp), tOd - 0.008)];
        for (var i = 0; i < size(fh); i += 1)
            secT = append(secT, ssCyl(context, id + ("sch" ~ i), vector(xr - 0.02, fh[i][0], fh[i][1]), vector(xr + 0.02, fh[i][0], fh[i][1]), i < 6 ? 0.0055 : 0.004));
        opBoolean(context, id + "secS", { "tools" : qUnion(secT), "targets" : secq, "operationType" : BooleanOperationType.SUBTRACTION });
        ssBreakAll(context, id + "secC", secq, 0.0005);
        parts = append(parts, [secq, L2 ~ "Ratchet sector, " ~ ssF(tR * 1000, 0) ~ " mm 42CrMo4 QT, 15 asymmetric teeth at 5 deg (radial locking faces) induction hardened, bolted to the outboard flange (6 x M10 + 2 dowels)", "K", "RESTRAINT"]);
        moving = append(moving, secq);
        // outer housing plate (bolted with 3 spacer bushings), pawls, pins, springs, solenoids, sensors
        const xo = xr + sgn * (t2 + 0.002);
        const xo0 = sgn > 0 ? xo : xo - 0.006;
        const ou = ssPrismX(context, id + "op", xo0, [[yp - 0.03, v1 + 0.01], [yp + 0.14, v1 + 0.01], [yp + 0.16, zp], [yp + 0.155, zp + 0.07], [yp + 0.10, zp + 0.125], [yp + 0.03, zp + 0.15], [yp - 0.03, zp + 0.10]], 0.006);
        const xi0 = xr - sgn * (t2 + 0.014);       // outboard face of the inner plate (welded to the outboard pedestal)
        var pawlRows = [];
        var plRows = [];
        var holesO = [];
        const spc = [[yp - 0.01, zp + 0.085], [yp + 0.14, zp + 0.055], [yp + 0.10, zp - 0.035]];
        for (var i = 0; i < 3; i += 1)
        {
            parts = append(parts, [ssTube(context, id + ("spc" ~ i), vector(xi0, spc[i][0], spc[i][1]), vector(xo0 + (sgn > 0 ? 0 : 0.006), spc[i][0], spc[i][1]), 0.009, 0.0045), L2 ~ "Housing spacer bushing 18 x 9, S355 (M8 through bolt)", "S", "LOCK2"]);
            holesO = append(holesO, [spc[i][0], spc[i][1], 0.0045]);
        }
        for (var k = 0; k < 2; k += 1)
        {
            // nose sits just below a radial locking face; the pivot lies ahead of the nose in the opening direction (decreasing
            // angle), so the tooth load drives the nose deeper into the notch and puts the pawl in compression
            const phn = [64, 97.5][k] * degree;    // A in a notch; B rides the ramp half a pitch behind
            const nose = [yp + (R - (k == 0 ? 0.003 : 0.0022)) * sin(phn), zp + (R - (k == 0 ? 0.003 : 0.0022)) * cos(phn)];
            const php = phn - 12 * degree;
            const piv = [yp + (R + 0.035) * sin(php), zp + (R + 0.035) * cos(php)];
            const tail = [piv[0] + (piv[0] - nose[0]) * 0.35, piv[1] + (piv[1] - nose[1]) * 0.35];
            const pw = ssLink(context, id + ("pw" ~ k), xr - t2, tR, [[nose[0], nose[1], 0.006], [piv[0], piv[1], pR + 0.008], [tail[0], tail[1], 0.008]]);
            opBoolean(context, id + ("pwS" ~ k), { "tools" : qUnion([ssCyl(context, id + ("pwh" ~ k), vector(xr - 0.02, piv[0], piv[1]), vector(xr + 0.02, piv[0], piv[1]), pR + 0.0002),
                                                                   ssCyl(context, id + ("pwt" ~ k), vector(xr - 0.02, tail[0], tail[1]), vector(xr + 0.02, tail[0], tail[1]), 0.0031)]), "targets" : pw, "operationType" : BooleanOperationType.SUBTRACTION });
            ssBreakAll(context, id + ("pwC" ~ k), pw, 0.0005);
            parts = append(parts, [pw, L2 ~ "Pawl " ~ (k == 0 ? "A" : "B") ~ ", 42CrMo4 QT induction hardened nose, bronze-bushed pivot (each pawl holds the full load)", "K", "LOCK2"]);
            // pawl pin: through inner plate, pawl and outer plate (double shear), head outboard, E-clip inboard
            const xa0 = xi0 - sgn * 0.010;
            const xa1 = xo0 + (sgn > 0 ? 0.006 : 0);
            const pp = ssCyl(context, id + ("pp" ~ k), vector(min(xa0 - sgn * 0.005, xa1), piv[0], piv[1]), vector(max(xa0 - sgn * 0.005, xa1), piv[0], piv[1]), pR);
            const phd = ssCyl(context, id + ("phd" ~ k), vector(xa1, piv[0], piv[1]), vector(xa1 + sgn * 0.004, piv[0], piv[1]), pR + 0.004);
            opBoolean(context, id + ("ppU" ~ k), { "tools" : qUnion([pp, phd]), "operationType" : BooleanOperationType.UNION });
            ssBreakAll(context, id + ("ppC" ~ k), at(vector(xr, piv[0], piv[1])), 0.0005);
            parts = append(parts, [at(vector(xr, piv[0], piv[1])), L2 ~ "Pawl pin " ~ ssF(2 * pR * 1000, 0) ~ " g6 with head, 42CrMo4 QT (double shear)", "K", "LOCK2"]);
            parts = append(parts, [ssTube(context, id + ("ec" ~ k), vector(xa0 - sgn * 0.0032, piv[0], piv[1]), vector(xa0 - sgn * 0.002, piv[0], piv[1]), pR + 0.006, pR - 0.0008), L2 ~ "Retaining washer DIN 6799 (E-clip), pawl pin " ~ (k == 0 ? "A" : "B"), "K", "LOCK2"]);
            holesO = append(holesO, [piv[0], piv[1], pR + 0.0002]);
            parts = append(parts, [ssTube(context, id + ("psl" ~ k), vector(xi0, piv[0], piv[1]), vector(xr - sgn * t2, piv[0], piv[1]), pR + 0.005, pR + 0.0002), L2 ~ "Pawl spacer sleeve " ~ (k == 0 ? "A" : "B") ~ ", 26 x 16 x 12, C45", "K", "LOCK2"]);
            // compression spring: radial, from a seat tab welded to the inner plate onto the pawl nose
            const rad = [sin(phn), cos(phn)];
            const s1 = [nose[0] + rad[0] * 0.012 + cos(phn) * 0.004, nose[1] + rad[1] * 0.012 - sin(phn) * 0.004];
            const s2 = [nose[0] + rad[0] * 0.040 + cos(phn) * 0.004, nose[1] + rad[1] * 0.040 - sin(phn) * 0.004];
            const spr = try silent(ssSpring(context, id + ("spr" ~ k), vector(xr, s1[0], s1[1]), vector(xr, s2[0], s2[1]), 0.008, 0.0012));
            if (spr != undefined)
                parts = append(parts, [spr, L2 ~ "Pawl spring, compression, 1.2 x 8 x 28, EN 10270-3 stainless", "K", "LOCK2"]);
            else
                notes = append(notes, "pawl spring sweep failed");
            pawlRows = append(pawlRows, [nose, piv, tail, s2, phn]);
            // pull solenoid on the outer plate, plunger link to the pawl tail (slot in the outer plate)
            const tg = normalize(vector(0, -(tail[1] - piv[1]), tail[0] - piv[0]));
            const sc = [tail[0] + tg[1] * 0.040, tail[1] + tg[2] * 0.040];
            const xs1 = sgn > 0 ? xo0 + 0.006 : xo0;
            const bodyPts = [[sc[0] - tg[1] * 0.02 - tg[2] * 0.0125, sc[1] - tg[2] * 0.02 + tg[1] * 0.0125], [sc[0] + tg[1] * 0.02 - tg[2] * 0.0125, sc[1] + tg[2] * 0.02 + tg[1] * 0.0125],
                             [sc[0] + tg[1] * 0.02 + tg[2] * 0.0125, sc[1] + tg[2] * 0.02 - tg[1] * 0.0125], [sc[0] - tg[1] * 0.02 + tg[2] * 0.0125, sc[1] - tg[2] * 0.02 - tg[1] * 0.0125]];
            const sol = ssPrismX(context, id + ("sol" ~ k), sgn > 0 ? xs1 : xs1 - 0.025, bodyPts, 0.025);
            ssRoundAll(context, id + ("solR" ~ k), sol, [0.003, 0.0015]);
            parts = append(parts, [sol, L2 ~ "Pawl " ~ (k == 0 ? "A" : "B") ~ " release solenoid (Y" ~ n ~ "2), box-frame pull type 24 VDC, energize to release (station power only)", "E", "LOCK2"]);
            const xlnk = sgn > 0 ? xs1 + 0.0125 : xs1 - 0.0125;
            const pl = ssCyl(context, id + ("plg" ~ k), vector(xlnk, sc[0] - tg[1] * 0.02, sc[1] - tg[2] * 0.02), vector(xlnk, tail[0], tail[1]), 0.003);
            parts = append(parts, [pl, L2 ~ "Solenoid plunger rod 6 mm with clevis, pawl " ~ (k == 0 ? "A" : "B"), "K", "LOCK2"]);
            plRows = append(plRows, [xlnk, tail, tg]);
            parts = append(parts, [ssCyl(context, id + ("lp" ~ k), vector(xr - sgn * t2, tail[0], tail[1]), vector(xlnk + sgn * 0.004, tail[0], tail[1]), 0.0029), L2 ~ "Link pin 6 mm, pawl tail to plunger, through the outer plate slot", "K", "LOCK2"]);
            holesO = append(holesO, [tail[0], tail[1], 0.006]);
        }
        holesO = append(holesO, [yp, zp, 0.065]);           // access to the sector bolts
        ssHolesX(context, id + "opH", ou, xo0, xo0 + 0.006, holesO);
        ssRoundAll(context, id + "opR", ou, [0.003, 0.0015]);
        parts = append(parts, [ou, L2 ~ "Pawl housing outer plate, laser-cut 6 mm S355, bolted on 3 spacer bushings", "S", "LOCK2"]);
        // spring seat tabs + pin holes in the inner plate (outboard bracket)
        const ib = outboardPed;
        var tabs = [];
        var holesI = [];
        for (var k = 0; k < 2; k += 1)
        {
            const r = pawlRows[k];
            const rad = [sin(r[4]), cos(r[4])];
            const tc = [r[3][0] + rad[0] * 0.005, r[3][1] + rad[1] * 0.005];
            const tw = [cos(r[4]), -sin(r[4])];
            tabs = append(tabs, ssPrismX(context, id + ("tb" ~ k), sgn > 0 ? xi0 - 0.001 : xr - t2,
                        [[tc[0] - tw[0] * 0.007 - rad[0] * 0.005, tc[1] - tw[1] * 0.007 - rad[1] * 0.005], [tc[0] + tw[0] * 0.007 - rad[0] * 0.005, tc[1] + tw[1] * 0.007 - rad[1] * 0.005],
                         [tc[0] + tw[0] * 0.007 + rad[0] * 0.005, tc[1] + tw[1] * 0.007 + rad[1] * 0.005], [tc[0] - tw[0] * 0.007 + rad[0] * 0.005, tc[1] - tw[1] * 0.007 + rad[1] * 0.005]],
                        abs((sgn > 0 ? xr + t2 : xi0 + 0.001) - (sgn > 0 ? xi0 - 0.001 : xr - t2))));
            holesI = append(holesI, [r[1][0], r[1][1], pR + 0.0002]);
        }
        for (var i = 0; i < 3; i += 1)
            holesI = append(holesI, [spc[i][0], spc[i][1], 0.0045]);
        holesI = append(holesI, [yp, zp, 0.045]);          // torque tube + bushing flange clearance
        opBoolean(context, id + "tbU", { "tools" : qUnion(append(tabs, ib)), "operationType" : BooleanOperationType.UNION });
        const ib2 = at(vector(xc + sgn * 0.2135, yp, v1 + 0.004));
        ssHolesX(context, id + "ibH", ib2, xi0 - sgn * 0.02, xi0 + sgn * 0.002, holesI);
        ssRoundAll(context, id + "ibR", ib2, [0.002, 0.001]);
        parts = append(parts, [ib2, Rn ~ "Outboard bearing pedestal + pawl housing inner plate 10 mm + spring seat tabs: split housing lower half, S355, welded to the top rail", "S", "FRAME"]);
        // sensors: B.2 pawls engaged (M18 in the outer plate at pawl B), B.1 restraint closed (under the lock lever)
        {
            const r = pawlRows[1];
            const sp = [r[1][0] + (r[0][0] - r[1][0]) * 0.45, r[1][1] + (r[0][1] - r[1][1]) * 0.45];
            const xs0 = sgn > 0 ? xo0 : xo0 + 0.006;
            ssHolesX(context, id + "opS", ou, xo0, xo0 + 0.006, [[sp[0], sp[1], 0.009]]);
            const bodyS = ssCyl(context, id + "s2", vector(xs0, sp[0], sp[1]), vector(xs0 + sgn * 0.06, sp[0], sp[1]), 0.009);
            const con = ssCyl(context, id + "s2c", vector(xs0 + sgn * 0.06, sp[0], sp[1]), vector(xs0 + sgn * 0.072, sp[0], sp[1]), 0.0075);
            opBoolean(context, id + "s2U", { "tools" : qUnion([bodyS, con]), "operationType" : BooleanOperationType.UNION });
            parts = append(parts, [at(vector(xs0 + sgn * 0.03, sp[0], sp[1])), L2 ~ "Sensor B" ~ n ~ "2 pawls engaged, M18 safety inductive, 2 x OSSD, M12 A 4-pin (PL e)", "E", "LOCK2"]);
            parts = append(parts, [ssHexAx(context, id + "s2n", vector(xs0 + sgn * 0.0085, sp[0], sp[1]), vector(sgn, 0, 0), 0.024, 0.004), L2 ~ "Hex lock nut M18 x 1, sensor B" ~ n ~ "2", "K", "LOCK2"]);
        }
        {
            const ys = yp + 0.06;
            const zt = zp - 0.03;
            const brk = [ssBox(context, id + "b1v", vector(xl - 0.016, yF, v1 - 0.05), vector(xl + 0.016, yF + 0.004, v1 - 0.016)),
                         ssBox(context, id + "b1h", vector(xl - 0.016, yF, v1 - 0.020), vector(xl + 0.016, ys + 0.016, v1 - 0.016))];
            opBoolean(context, id + "b1U", { "tools" : qUnion(brk), "operationType" : BooleanOperationType.UNION });
            const b1 = at(vector(xl, yF + 0.002, v1 - 0.03));
            opBoolean(context, id + "b1S", { "tools" : ssCyl(context, id + "b1h0", vector(xl, ys, v1 - 0.03), vector(xl, ys, v1), 0.009), "targets" : b1, "operationType" : BooleanOperationType.SUBTRACTION });
            ssRoundAll(context, id + "b1R", b1, [0.0015, 0.001]);
            parts = append(parts, [b1, L1 ~ "Sensor B" ~ n ~ "1 bracket, 4 mm bent angle, welded to the top rail", "S", "FRAME"]);
            const s1b = ssCyl(context, id + "s1", vector(xl, ys, v1 - 0.065), vector(xl, ys, zt), 0.009);
            const s1c = ssCyl(context, id + "s1c", vector(xl, ys, v1 - 0.077), vector(xl, ys, v1 - 0.065), 0.0075);
            opBoolean(context, id + "s1U", { "tools" : qUnion([s1b, s1c]), "operationType" : BooleanOperationType.UNION });
            parts = append(parts, [at(vector(xl, ys, v1 - 0.04)), L1 ~ "Sensor B" ~ n ~ "1 restraint closed (senses the lock lever), M18 safety inductive, 2 x OSSD, M12 A 4-pin (PL e)", "E", "LOCK1"]);
            parts = append(parts, [ssHexAx(context, id + "s1n0", vector(xl, ys, v1 - 0.016), vector(0, 0, 1), 0.024, 0.004), L1 ~ "Hex lock nut M18 x 1, sensor B" ~ n ~ "1 (upper)", "K", "LOCK1"]);
            parts = append(parts, [ssHexAx(context, id + "s1n1", vector(xl, ys, v1 - 0.024), vector(0, 0, 1), 0.024, 0.004), L1 ~ "Hex lock nut M18 x 1, sensor B" ~ n ~ "1 (lower)", "K", "LOCK1"]);
        }

        // ================= shared lock cover (FRP, between the seats) =================
        if (definition.buildCover && (n == 1 || nS == 1))
        {
            const xc0 = nS == 2 ? 0 : xl;
            const hwc = nS == 2 ? 0.078 : 0.045;
            const cov = ssBox(context, id + "cov", vector(xc0 - hwc, yF, zp - 0.41), vector(xc0 + hwc, yc + 0.13, zp + 0.07));
            ssRoundAll(context, id + "covR", cov, [0.02, 0.012]);
            const back = qContainsPoint(qOwnedByBody(cov, EntityType.FACE), vector(xc0, yF, zp - 0.17) * meter);
            opShell(context, id + "covS", { "entities" : back, "thickness" : 0.003 * meter });
            ssRoundAll(context, id + "covr", cov, [0.0014, 0.001]);
            parts = append(parts, [cov, "Seat lock housing cover, FRP 3 mm, removable (4 x M6 into rivnuts), keeps hands out of both lock 1 units", "G", "COVER"]);
        }

        // ================= open position (loading): rotate the restraint and the parts carried by it =================
        if (definition.restOpen > 0 * degree)
            opTransform(context, id + "open", { "bodies" : qUnion(moving), "transform" : rotationAround(line(vector(xc, yp, zp) * meter, vector(1, 0, 0)), definition.restOpen) });

        // ================= names, materials, mass, groups =================
        const KIND = { "S" : [7850, material("S355J2 structural steel", 7850 * kilogram / meter ^ 3), color(0.55, 0.57, 0.60)],
                       "K" : [7850, material("Alloy / machined steel (42CrMo4 QT, C45, spring steel)", 7850 * kilogram / meter ^ 3), color(0.33, 0.34, 0.36)],
                       "G" : [1850, material("GRP / FRP laminate", 1850 * kilogram / meter ^ 3), color(0.15, 0.15, 0.17)],
                       "P" : [120, material("PU foam 60 kg/m3 + marine vinyl", 120 * kilogram / meter ^ 3), color(0.09, 0.10, 0.13)],
                       "A" : [2700, material("Aluminum 6061-T6", 2700 * kilogram / meter ^ 3), color(0.80, 0.81, 0.83)],
                       "H" : [3500, material("Hydraulic component (steel, oil filled, effective)", 3500 * kilogram / meter ^ 3), color(0.78, 0.79, 0.80)],
                       "E" : [2500, material("Electrical component (effective)", 2500 * kilogram / meter ^ 3), color(0.12, 0.12, 0.12)],
                       "B" : [1100, material("Polyester webbing", 1100 * kilogram / meter ^ 3), color(0.05, 0.05, 0.06)] };
        var mTot = 0;
        var mom = vector(0, 0, 0);
        var groups = {};
        var empty = [];
        var multi = [];
        for (var p in parts)
        {
            const cnt = size(evaluateQuery(context, p[0]));
            if (cnt == 0)
            {
                empty = append(empty, p[1]);
                continue;
            }
            if (cnt > 1)
                multi = append(multi, p[1]);
            const kd = KIND[p[2]];
            setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.NAME, "value" : p[1] });
            setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.MATERIAL, "value" : kd[1] });
            setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.APPEARANCE, "value" : kd[2] });
            setAttribute(context, { "entities" : p[0], "name" : "rcGroup", "attribute" : { "group" : p[3], "seat" : n } });
            const v = evVolume(context, { "entities" : p[0] }) / meter ^ 3;
            const c = evApproximateCentroid(context, { "entities" : p[0] }) / meter;
            mTot += v * kd[0];
            mom += c * v * kd[0];
            groups[p[3]] = (groups[p[3]] == undefined ? 0 : groups[p[3]]) + v * kd[0];
        }
        if (size(empty) > 0)
            throw regenError("Seat station parts not found (geometry lookup failed): " ~ toString(empty));

        // ================= mate connectors (2026-10-13): one co-directional pair per joint so the detail sub-assemblies
        // RC-33n-1..4 can carry working mates (restraint revolute, lock 1 lever / cylinder loop, lock 2 sector, pawls, plungers).
        // Pivot-axis connectors all sit at the station origin on the restraint axis (xc, yp, zp), +Z along +X.
        const own = function(key)
            {
                for (var p in parts)
                    if (match(p[1], ".*" ~ key ~ ".*").hasMatch && size(evaluateQuery(context, p[0])) > 0)
                        return qNthElement(p[0], 0);
                return undefined;
            };
        const openRot = rotationAround(line(vector(xc, yp, zp) * meter, vector(1, 0, 0)), definition.restOpen);
        const axX = function(o) { return coordSystem(o * meter, vector(0, 1, 0), vector(1, 0, 0)); };
        const mcs = [
            ["mcStnSeat", "Bucket shell", axX(vector(xc, yp, zp))],
            ["mcStnRest", "Bearing cap inboard", axX(vector(xc, yp, zp))],
            ["mcRestPiv", "Over-shoulder restraint weldment", axX(vector(xc, yp, zp))],
            ["mcStnL1", "x 48, base", axX(vector(xc, yp, zp))],
            ["mcL1Lever", "Lock lever", axX(vector(xc, yp, zp))],
            ["mcL1RodL", "Lock lever", axX(openRot * (vector(xl, yc, zp) * meter) / meter)],
            ["mcL1RodC", "Rod-end clevis", axX(vector(xl, yc, zp))],
            ["mcL1BaseP", "x 48, base", axX(vector(xl, yc, zp - 0.32))],
            ["mcL1BaseC", "Cap end with rear eye", axX(vector(xl, yc, zp - 0.32))],
            ["mcL1Bar", "Barrel ", coordSystem(vector(xl, yc, zp - 0.2) * meter, vector(1, 0, 0), vector(0, 0, 1))],
            ["mcL1Rod", "Piston rod", coordSystem(vector(xl, yc, zp - 0.2) * meter, vector(1, 0, 0), vector(0, 0, 1))],
            ["mcStnL2", "Pawl housing outer plate", axX(vector(xc, yp, zp))],
            ["mcL2Sector", "Ratchet sector", axX(vector(xc, yp, zp))]];
        var mcList = mcs;
        for (var k = 0; k < size(pawlRows); k += 1)
        {
            const AB = k == 0 ? "A" : "B";
            const piv = pawlRows[k][1];
            mcList = append(mcList, ["mcPawl" ~ AB ~ "G", "Pawl housing outer plate", axX(vector(xr, piv[0], piv[1]))]);
            mcList = append(mcList, ["mcPawl" ~ AB ~ "M", "Pawl " ~ AB ~ ", 42CrMo4", axX(vector(xr, piv[0], piv[1]))]);
            if (k < size(plRows))
            {
                const r = plRows[k];
                const cs = coordSystem(vector(r[0], r[1][0], r[1][1]) * meter, vector(1, 0, 0), vector(0, r[2][1], r[2][2]));
                mcList = append(mcList, ["mcSol" ~ AB ~ "G", "Pawl " ~ AB ~ " release solenoid", cs]);
                mcList = append(mcList, ["mcSol" ~ AB ~ "M", "plunger rod 6 mm with clevis, pawl " ~ AB, cs]);
            }
        }
        var mcMissing = [];
        for (var m in mcList)
        {
            const o = own(m[1]);
            if (o == undefined)
            {
                mcMissing = append(mcMissing, m[0]);
                continue;
            }
            try silent
            {
                opMateConnector(context, id + m[0], { "coordSystem" : m[2], "owner" : o });
            }
            catch
            {
                mcMissing = append(mcMissing, m[0]);
            }
        }
        if (size(mcMissing) > 0)
            notes = append(notes, "mate connectors not created: " ~ toString(mcMissing));
        if (size(multi) > 0)
            notes = append(notes, "parts with more than one body: " ~ toString(multi));
        const cg = mom / mTot;

        // ================= gates: each lock alone holds the inverted rider (E-stop x impact, load at the lap bar) =================
        const Lr = sqrt((P3[0] - Pv[0]) ^ 2 + (P3[1] - Pv[1]) ^ 2);
        const Tr = definition.riderMass * SS_G0 * definition.nEs * definition.impact * Lr;
        const fyK = definition.alloyFy * 1e6 / definition.sf;
        const fyS = 355e6 / definition.sf;
        const Fcyl = Tr / lev;
        const pCyl = Fcyl / (PI / 4 * (definition.lockBore / meter) ^ 2) / 1e5;
        const Ftooth = Tr / R;
        const tauTooth = Ftooth / (tR * R * (5 * degree / radian));
        const Dt = 2 * tOd;
        const dt = Dt - 0.009;
        const tauTube = 16 * Tr * Dt / (PI * (Dt ^ 4 - dt ^ 4));
        const sArm = (Tr / 2) / (PI * (rOd ^ 4 - (rOd - 2 * rW) ^ 4) / (32 * rOd));
        const tauPin1 = Fcyl / (2 * PI * pR ^ 2);
        const tauPin2 = Ftooth / (2 * PI * pR ^ 2);
        const Fbolt = Tr / (6 * 0.048);
        const FboltR = 0.6 * 1000e6 * 58e-6 / 1.25;     // M10 10.9 shear, threads excluded (EN 1993-1-8)
        const gates = [
                ["Lock 1 alone: hydraulic holding pressure", pCyl, definition.lockPmax, "bar", pCyl <= definition.lockPmax],
                ["Lock 2 alone: ratchet tooth shear, ONE pawl", tauTooth / 1e6, 0.577 * fyK / 1e6, "MPa", tauTooth <= 0.577 * fyK],
                ["Lock 1 rod-end and base pins, double shear", tauPin1 / 1e6, 0.577 * fyK / 1e6, "MPa", tauPin1 <= 0.577 * fyK],
                ["Lock 2 pawl pin, double shear", tauPin2 / 1e6, 0.577 * fyK / 1e6, "MPa", tauPin2 <= 0.577 * fyK],
                ["Flange bolts 6 x M10 10.9 shear (lever / sector)", Fbolt / 1000, FboltR / 1000, "kN", Fbolt <= FboltR],
                ["Torque tube 60 x 4.5 torsion", tauTube / 1e6, 0.577 * fyS / 1e6, "MPa", tauTube <= 0.577 * fyS],
                ["Restraint arm bending at the torque tube (2 arms)", sArm / 1e6, fyS / 1e6, "MPa", sArm <= fyS]];
        var fails = 0;
        for (var g in gates)
            if (!g[4])
            {
                fails += 1;
                reportFeatureWarning(context, id, "Seat station gate FAILED: " ~ g[0] ~ " = " ~ ssF(g[1], 1) ~ " " ~ g[3] ~ " (limit " ~ ssF(g[2], 1) ~ ")");
            }

        // ================= MBD (single-part, planar or cylindrical anchors only) =================
        if (definition.doMbd)
        {
            var missed = [];
            const dim = function(pid, qs, t) {
                var ok = false;
                if (size(evaluateQuery(context, qUnion(qs))) == size(qs))
                {
                    try silent
                    {
                        setDimensionedEntities(context, { "parameterId" : pid, "queries" : qs, "dimensionType" : t });
                        ok = true;
                    }
                }
                return ok;
            };
            // restraint tube OD: first cylindrical face of radius rOd / 2 on the weldment
            var cylF = undefined;
            for (var f in evaluateQuery(context, qGeometry(qOwnedByBody(weld, EntityType.FACE), GeometryType.CYLINDER)))
            {
                const cy = evSurfaceDefinition(context, { "face" : f });
                if (abs(cy.radius / meter - rOd / 2) < 1e-6)
                {
                    cylF = f;
                    break;
                }
            }
            if (cylF == undefined || !dim("restOd", [cylF], FeatureDimensionType.DIAMETER))
                missed = append(missed, "restraint OD");
            // ratchet thickness: the two side faces of the sector
            var sf = [];
            for (var f in evaluateQuery(context, qGeometry(qOwnedByBody(secq, EntityType.FACE), GeometryType.PLANE)))
            {
                const pl = evPlane(context, { "face" : f });
                if (abs(abs(pl.normal[0]) - 1) < 1e-6 && abs(abs(pl.origin[0] / meter - xr) - t2) < 1e-6)
                    sf = append(sf, f);
            }
            if (size(sf) != 2 || !dim("ratT", sf, FeatureDimensionType.DISTANCE))
                missed = append(missed, "ratchet thickness");
            // cylinder bore: inner face of the barrel
            var bf = undefined;
            const barrel = qCreatedBy(id + "bar" + "o", EntityType.BODY);
            for (var f in evaluateQuery(context, qGeometry(qOwnedByBody(barrel, EntityType.FACE), GeometryType.CYLINDER)))
            {
                const cy = evSurfaceDefinition(context, { "face" : f });
                if (abs(cy.radius / meter - definition.lockBore / meter / 2) < 1e-6)
                    bf = f;
            }
            if (bf == undefined || !dim("lockBore", [bf], FeatureDimensionType.DIAMETER))
                missed = append(missed, "cylinder bore");
            if (size(missed) > 0)
                notes = append(notes, "MBD not attached: " ~ toString(missed));
        }

        setVariable(context, "seatStation" ~ n, { "mass" : mTot, "cg" : cg, "groups" : groups, "gates" : gates, "fails" : fails, "torque" : Tr, "notes" : notes, "parts" : size(parts) });
        if (fails == 0)
            reportFeatureInfo(context, id, "Seat station " ~ n ~ ": " ~ size(parts) ~ " parts, " ~ ssF(mTot, 1) ~ " kg, all " ~ size(gates) ~ " gates pass" ~ (size(notes) > 0 ? " (" ~ toString(notes) ~ ")" : ""));
    }, {
        "seatNo" : 1, "buildCover" : true, "seats" : 2, "pitch" : 0.66 * meter, "flangeAboveSeat" : 0.30 * meter, "backboneTop" : 0.80 * meter,
        "bb" : 0.10 * meter, "bd" : 0.06 * meter, "tA" : 0.03 * meter, "tH" : 0.016 * meter,
        "restOpen" : 0 * degree, "restOd" : 0.0483 * meter, "restWall" : 0.004 * meter, "bendK" : 3, "shaftDia" : 0.04 * meter, "lockBore" : 0.04 * meter,
        "lockLever" : 0.10 * meter, "lockPmax" : 250, "ratR" : 0.09 * meter, "ratT" : 0.018 * meter, "pinDia" : 0.016 * meter, "alloyFy" : 650,
        "riderMass" : 136.078, "nEs" : 2.0, "impact" : 1.2, "sf" : 1.33, "doMbd" : true,
        "promptSummary" : "Manufacturable rider station for the 6-Axis Robotic Arm Ride gondola (RC-330): molded FRP bucket with radiused edges, molded cushions, over-shoulder restraint on a torque tube in split bushed pedestals, hydraulic lock 1 and two-pawl ratchet lock 2 with real hardware, sensors and gates.",
        "promptV1" : "Greatly improve the seats (best comfort options); the shoulder bars need a latching mechanism - ensure they lock so a person cannot fall out.",
        "promptV2" : "Another level of detail: own part studio and sub-assembly for the seat; manufacturable, no sharp edges on the seats; the locks and mechanisms were very basic - make them manufacturable."
    });


// ============================== RIDER FIT CHECK ==============================
/** Anthropometric sets (m, kg). Seated dimensions after Pheasant & Haslegrave "Bodyspace" (British adults 19-65) - verify
 *  against ISO 7250 / the ride's published rider size range. MINH = 1.40 m minimum-height rider (scaled from P5F).
 *  XL = 136 kg patron (ASTM F2291 design mass) with a P95 frame and a large abdomen. */
const SS_RIDERS = {
    "P5F" : { "label" : "5th percentile female", "sit" : 0.795, "sho" : 0.505, "thigh" : 0.125, "bk" : 0.520, "pop" : 0.355, "bid" : 0.355, "hip" : 0.310, "chest" : 0.210, "abd" : 0.205, "hl" : 0.165, "hb" : 0.135, "chb" : 0.270, "mass" : 45 },
    "MINH" : { "label" : "1.40 m minimum-height rider", "sit" : 0.735, "sho" : 0.465, "thigh" : 0.115, "bk" : 0.480, "pop" : 0.330, "bid" : 0.320, "hip" : 0.280, "chest" : 0.190, "abd" : 0.185, "hl" : 0.160, "hb" : 0.130, "chb" : 0.245, "mass" : 35 },
    "P50M" : { "label" : "50th percentile male", "sit" : 0.910, "sho" : 0.595, "thigh" : 0.160, "bk" : 0.595, "pop" : 0.440, "bid" : 0.465, "hip" : 0.360, "chest" : 0.250, "abd" : 0.270, "hl" : 0.195, "hb" : 0.155, "chb" : 0.330, "mass" : 75 },
    "P95M" : { "label" : "95th percentile male", "sit" : 0.965, "sho" : 0.645, "thigh" : 0.185, "bk" : 0.645, "pop" : 0.490, "bid" : 0.510, "hip" : 0.405, "chest" : 0.280, "abd" : 0.325, "hl" : 0.205, "hb" : 0.165, "chb" : 0.365, "mass" : 98 },
    "XL" : { "label" : "136 kg patron (ASTM F2291 mass)", "sit" : 0.965, "sho" : 0.645, "thigh" : 0.210, "bk" : 0.665, "pop" : 0.490, "bid" : 0.540, "hip" : 0.460, "chest" : 0.330, "abd" : 0.400, "hl" : 0.205, "hb" : 0.165, "chb" : 0.410, "mass" : 136 } };

export enum RiderSet
{
    annotation { "Name" : "5th percentile female" }
    P5F,
    annotation { "Name" : "1.40 m minimum-height rider" }
    MINH,
    annotation { "Name" : "50th percentile male" }
    P50M,
    annotation { "Name" : "95th percentile male" }
    P95M,
    annotation { "Name" : "136 kg patron" }
    XL
}


function ssPtSeg(p is array, a is array, b is array) returns number
{
    const ab = [b[0] - a[0], b[1] - a[1], b[2] - a[2]];
    const ap = [p[0] - a[0], p[1] - a[1], p[2] - a[2]];
    const L2 = ab[0] ^ 2 + ab[1] ^ 2 + ab[2] ^ 2;
    const t = L2 < 1e-12 ? 0 : max(0, min(1, (ap[0] * ab[0] + ap[1] * ab[1] + ap[2] * ab[2]) / L2));
    return sqrt((ap[0] - ab[0] * t) ^ 2 + (ap[1] - ab[1] * t) ^ 2 + (ap[2] - ab[2] * t) ^ 2);
}

/** Manikin capsules [name, a (x, s, h), b (x, s, h), r] seated in the station's cushions. */
function ssManikin(r is map, xc is number) returns array
{
    const A = [0.14, 0];
    const B = [0.58, 0.062];
    const D = [0.02, 0.84];
    const us = [(B[0] - A[0]) / 0.4443, (B[1] - A[1]) / 0.4443];
    const Lb = sqrt((D[0] - A[0]) ^ 2 + (D[1] - A[1]) ^ 2);
    const ub = [(D[0] - A[0]) / Lb, (D[1] - A[1]) / Lb];
    const nUp = [-us[1], us[0]];
    const nF = [ub[1], -ub[0]];
    // seat reference point: seat cushion top (pan + 60) meets back cushion front (back + 50)
    const SRP = ssX([A[0] + nUp[0] * 0.06, A[1] + nUp[1] * 0.06], us, [A[0] + nF[0] * 0.05, A[1] + nF[1] * 0.05], ub);
    const P = function(a, b, c) { return [SRP[0] + us[0] * a + ub[0] * b + nF[0] * c, SRP[1] + us[1] * a + ub[1] * b + nF[1] * c]; };
    const cosR = ub[1];
    var caps = [];
    const rP = r.abd * 0.42;
    const pc = P(rP * 0.6, rP * 0.9, 0);
    caps = append(caps, ["pelvis", [xc - r.hip / 2 + rP, pc[0], pc[1]], [xc + r.hip / 2 - rP, pc[0], pc[1]], rP]);
    for (var sd in [-1, 1])
    {
        const x = xc + sd * r.hip / 4;
        const t0 = [SRP[0] + us[0] * 0.10 + nUp[0] * r.thigh / 2, SRP[1] + us[1] * 0.10 + nUp[1] * r.thigh / 2];
        const kn = [SRP[0] + us[0] * (r.bk - r.thigh / 2) + nUp[0] * r.thigh / 2, SRP[1] + us[1] * (r.bk - r.thigh / 2) + nUp[1] * r.thigh / 2];
        caps = append(caps, ["thigh " ~ (sd < 0 ? "L" : "R"), [x, t0[0], t0[1]], [x, kn[0], kn[1]], r.thigh / 2]);
        const an = [kn[0] + 0.12, kn[1] - (r.pop - 0.07)];
        caps = append(caps, ["shank " ~ (sd < 0 ? "L" : "R"), [x, kn[0], kn[1]], [x, an[0], an[1]], r.thigh * 0.33]);
        caps = append(caps, ["foot " ~ (sd < 0 ? "L" : "R"), [x, an[0] - 0.02, an[1] - 0.04], [x, an[0] + 0.17, an[1] - 0.05], 0.04]);
    }
    const levels = [[0.20 / cosR, r.abd / 2, r.hip], [0.38 / cosR, r.chest / 2, r.chb], [(r.sho - 0.10) / cosR, r.chest / 2 * 0.9, r.bid * 0.85]];
    for (var i = 0; i < 3; i += 1)
    {
        const L = levels[i];
        const c = P(0, L[0], L[1]);
        caps = append(caps, [["abdomen", "chest", "upper chest"][i], [xc - L[2] / 2 + L[1], c[0], c[1]], [xc + L[2] / 2 - L[1], c[0], c[1]], L[1]]);
    }
    const rs = 0.05 * r.bid / 0.465;
    const sc = P(0, (r.sho - rs) / cosR, r.chest * 0.45);
    caps = append(caps, ["shoulders", [xc - r.bid / 2 + rs, sc[0], sc[1]], [xc + r.bid / 2 - rs, sc[0], sc[1]], rs]);
    // head: back of the head on the headrest (back + 60), crown at the sitting height
    const hr = r.hb / 2;
    const h0 = P(0, (r.sit - r.hl * 1.15 + hr) / cosR, 0.06 + r.hl / 2 - 0.05);
    const h1 = P(0, (r.sit - hr) / cosR, 0.06 + r.hl / 2 - 0.05);
    caps = append(caps, ["neck", [xc, sc[0], sc[1]], [xc, h0[0], h0[1]], 0.055 * r.hb / 0.155]);
    caps = append(caps, ["head", [xc, h0[0], h0[1]], [xc, h1[0], h1[1]], hr]);
    return caps;
}

/** Restraint sample points [x, s, h, radius] at the modeled (closed) position. */
function ssRestraintSamples(xc is number, Pv is array) returns array
{
    const P1 = [0.22, 0.80];
    const P2p = [0.50, 0.50];
    const P3 = [0.57, 0.24];
    const xa = 0.16;
    var pts = [];
    for (var sd in [-1, 1])
    {
        const x = xc + sd * xa;
        const path = [[Pv, P1], [P1, P2p], [P2p, P3]];
        for (var k = 0; k < 3; k += 1)
            for (var i = 0; i <= 20; i += 1)
            {
                const p = ssLerp(path[k][0], path[k][1], i / 20);
                const padded = (k == 0 && i >= 17) || (k == 1 && i <= 10);
                pts = append(pts, [x, p[0], p[1], padded ? 0.05 : 0.024, padded ? "shoulder pad" : "restraint arm"]);
            }
    }
    for (var i = 0; i <= 20; i += 1)
    {
        const x = xc - xa + 2 * xa * i / 20;
        pts = append(pts, [x, P3[0], P3[1], abs(x - xc) <= 0.06 ? 0.042 : 0.024, "lap bar"]);
    }
    return pts;
}

annotation { "Feature Type Name" : "Rider Fit Check", "Feature Type Description" :
        "Seats an anthropometric manikin in a seat station (reference only, excluded from the BOM) and checks every rider size against the restraint: contact angle, lock range, lap and shoulder gaps, head support and clearance, hip width, footrest reach." }
export const riderFitCheck = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Seat number" }
        isInteger(definition.seatNo, { (unitless) : [1, 1, 2] } as IntegerBoundSpec);
        annotation { "Name" : "Manikin shown" }
        definition.rider is RiderSet;
        annotation { "Group Name" : "Interface (synced)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Seats in the gondola" }
            isInteger(definition.seats, { (unitless) : [1, 2, 2] } as IntegerBoundSpec);
            annotation { "Name" : "Seat pitch" }
            isLength(definition.pitch, { (meter) : [0.5, 0.66, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Flange axis above seat pan" }
            isLength(definition.flangeAboveSeat, { (meter) : [0, 0.30, 0.8] } as LengthBoundSpec);
            annotation { "Name" : "Backbone top above seat pan" }
            isLength(definition.backboneTop, { (meter) : [0.4, 0.80, 1.2] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS depth" }
            isLength(definition.bd, { (meter) : [0.04, 0.06, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Adapter plate thickness" }
            isLength(definition.tA, { (meter) : [0.02, 0.03, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Hub plate thickness" }
            isLength(definition.tH, { (meter) : [0.01, 0.016, 0.05] } as LengthBoundSpec);
            annotation { "Name" : "Footrest top below seat pan" }
            isLength(definition.footDrop, { (meter) : [0.1, 0.45, 0.8] } as LengthBoundSpec);
            annotation { "Name" : "Footrest forward of the backbone face" }
            isLength(definition.footFwd, { (meter) : [0.3, 0.825, 1.2] } as LengthBoundSpec);
            annotation { "Name" : "Headrest top above seat pan" }
            isLength(definition.headTop, { (meter) : [0.6, 0.83, 1.1] } as LengthBoundSpec);
            annotation { "Name" : "Lock range closed limit (deg, cylinder stroke)" }
            isReal(definition.closeLimit, { (unitless) : [-40, -14, 0] } as RealBoundSpec);
        }
    }
    {
        const nS = definition.seats;
        const n = min(definition.seatNo, nS);
        const yB = (definition.tA + definition.tH) / meter;
        const yF = yB + definition.bd / meter;
        const zS = -definition.flangeAboveSeat / meter;
        const v1 = zS + definition.backboneTop / meter;
        const xc = (n - 1 - (nS - 1) / 2) * definition.pitch / meter;
        const Pv = [(yB + yF) / 2 - yF, v1 + 0.055 - zS];
        const rest = ssRestraintSamples(xc, Pv);
        const tubeA = [xc - 0.30, Pv[0], Pv[1]];
        const tubeB = [xc + 0.30, Pv[0], Pv[1]];
        var rows = [];
        var worst = 0;
        for (var key in ["MINH", "P5F", "P50M", "P95M", "XL"])
        {
            const rr = SS_RIDERS[key];
            const caps = ssManikin(rr, xc);
            // close the restraint from 70 deg open until it first touches the rider
            var thC = undefined;
            var who = "";
            for (var th = 70; th >= -40; th -= 0.25)
            {
                const c = cos(th * degree);
                const s = sin(th * degree);
                var minc = 1;
                var mw = "";
                for (var p in rest)
                {
                    const dy = p[1] - Pv[0];
                    const dz = p[2] - Pv[1];
                    const q = [p[0], Pv[0] + dy * c - dz * s, Pv[1] + dy * s + dz * c];
                    for (var cp in caps)
                    {
                        const d = ssPtSeg(q, cp[1], cp[2]) - cp[3] - p[3];
                        if (d < minc)
                        {
                            minc = d;
                            mw = p[4] ~ " on " ~ cp[0];
                        }
                    }
                }
                if (minc <= 0)
                {
                    thC = th;
                    who = mw;
                    break;
                }
            }
            // gaps at the contact angle: lap bar to thighs / pelvis, shoulder pads to shoulders
            var lapGap = 1;
            var shGap = 1;
            var headTube = 1;
            if (thC != undefined)
            {
                const c = cos(thC * degree);
                const s = sin(thC * degree);
                for (var p in rest)
                {
                    const dy = p[1] - Pv[0];
                    const dz = p[2] - Pv[1];
                    const q = [p[0], Pv[0] + dy * c - dz * s, Pv[1] + dy * s + dz * c];
                    for (var cp in caps)
                    {
                        const d = ssPtSeg(q, cp[1], cp[2]) - cp[3] - p[3];
                        if (p[4] == "lap bar" && (cp[0] == "thigh L" || cp[0] == "thigh R" || cp[0] == "pelvis" || cp[0] == "abdomen"))
                            lapGap = min(lapGap, d);
                        if (p[4] == "shoulder pad" && (cp[0] == "shoulders" || cp[0] == "upper chest"))
                            shGap = min(shGap, d);
                        if (cp[0] == "head")
                            headTube = min(headTube, d);
                    }
                }
            }
            for (var cp in caps)
                if (cp[0] == "head")
                    headTube = min(headTube, min(ssPtSeg(tubeA, cp[1], cp[2]), ssPtSeg(tubeB, cp[1], cp[2])) - cp[3] - 0.03);
            // head support: headrest top vs head center height
            var headC = 0;
            for (var cp in caps)
                if (cp[0] == "head")
                    headC = (cp[1][2] + cp[2][2]) / 2;
            const headOk = definition.headTop / meter >= headC - 0.02;
            const hipOk = rr.hip <= 2 * (0.25 - 0.005 - 0.026);
            // foot reach: sole of the foot vs the footrest top
            var foot = 0;
            for (var cp in caps)
                if (cp[0] == "foot L")
                    foot = min(cp[1][2], cp[2][2]) - 0.04;
            const footGap = foot - (-definition.footDrop / meter);
            const lockOk = thC != undefined && thC >= definition.closeLimit;
            const st = !lockOk ? "FAIL" : ((!headOk || !hipOk || lapGap > 0.10 || headTube < 0.02) ? "WARN" : "PASS");
            if (st == "FAIL")
                worst = 2;
            else if (st == "WARN" && worst < 1)
                worst = 1;
            rows = append(rows, { "set" : key, "label" : rr.label, "thC" : thC, "who" : who, "lap" : lapGap, "sh" : shGap, "headTube" : headTube, "headC" : headC, "headOk" : headOk,
                        "hip" : 2 * (0.25 - 0.005 - 0.026) - rr.hip, "foot" : footGap, "status" : st });
        }
        // the shown manikin (reference geometry, excluded from the BOM)
        const shown = SS_RIDERS[toString(definition.rider)];
        const caps = ssManikin(shown, xc);
        var made = [];
        for (var i = 0; i < size(caps); i += 1)
        {
            const cp = caps[i];
            const a = vector(cp[1][0], yF + cp[1][1], zS + cp[1][2]);
            const b = vector(cp[2][0], yF + cp[2][1], zS + cp[2][2]);
            const q = ssCyl(context, id + ("m" ~ i), norm(b - a) < 1e-4 ? a - vector(0.001, 0, 0) : a, b, cp[3]);
            try silent
            {
                opFillet(context, id + ("mf" ~ i), { "entities" : qGeometry(qOwnedByBody(q, EntityType.EDGE), GeometryType.CIRCLE), "radius" : cp[3] * 0.97 * meter });
            }
            setProperty(context, { "entities" : q, "propertyType" : PropertyType.NAME, "value" : "Manikin " ~ shown.label ~ " - " ~ cp[0] ~ " (reference, seat " ~ n ~ ")" });
            setProperty(context, { "entities" : q, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.93, 0.72, 0.58, 0.45) });
            try silent
            {
                setProperty(context, { "entities" : q, "propertyType" : PropertyType.EXCLUDE_FROM_BOM, "value" : true });
            }
            made = append(made, q);
        }
        setVariable(context, "riderFit" ~ n, rows);
        if (worst == 2)
            reportFeatureWarning(context, id, "Rider fit: at least one rider size cannot be locked within the restraint's range - see the Rider Fit table.");
        else
            reportFeatureInfo(context, id, "Rider fit, seat " ~ n ~ ": " ~ size(rows) ~ " rider sizes checked" ~ (worst == 1 ? " (warnings - see the Rider Fit table)" : ", all pass"));
    }, { "seatNo" : 1, "rider" : RiderSet.P95M, "seats" : 2, "pitch" : 0.66 * meter, "flangeAboveSeat" : 0.30 * meter, "backboneTop" : 0.80 * meter, "bd" : 0.06 * meter,
         "tA" : 0.03 * meter, "tH" : 0.016 * meter, "footDrop" : 0.30 * meter, "footFwd" : 0.825 * meter, "headTop" : 0.96 * meter, "closeLimit" : -14 });

