
/* =====================================================================================================
 * rideGondola : fabricated two-seat ride gondola for the KUKA KR 600 R2830 F flange (purchased robot).
 *   Local frame: origin = robot flange face center, +Y = flange axis into the gondola (rider forward), +Z = up.
 *   S355 weldment: ISO 9409-1-200-11-M12 adapter plate, hub plate, mitered RHS backbone frame + cross member and
 *   posts, mitered RHS seat platform, knee gussets, bent CHS footrest and over-shoulder restraints (bend R = 3 x OD).
 *   FRP seat shells and a themed rocket / space-capsule shell (simple representation).
 *   Gates: KUKA rated payload + payload diagram (Fig. 4-5, digitized), flange loads (operation = warn, E-stop = fail),
 *   11 x M12 12.9 flange screws (EN 1993-1-8 Ft,Rd), adapter fillet weld, platform rail + backbone bending,
 *   shell clearance. Publishes variable "gondola".
 * ===================================================================================================== */

export enum GondolaTheme
{
    annotation { "Name" : "Rocket red" }
    RED,
    annotation { "Name" : "Capsule white" }
    WHITE,
    annotation { "Name" : "Space blue" }
    BLUE,
    annotation { "Name" : "Mars orange" }
    ORANGE
}

/** KUKA KR 600 FORTEC payload diagram (Spez Fig. 4-5), digitized +/- 10 mm: mass kg, Lxy max m, Lz at Lxy max m, Lz at Lxy 0 m. */
const KR_PAYLOAD_CURVES = [[450, 0.47, 0.505, 0.615], [480, 0.43, 0.45, 0.51], [510, 0.40, 0.41, 0.465], [540, 0.38, 0.365, 0.445],
                           [570, 0.37, 0.335, 0.42], [600, 0.35, 0.30, 0.395]];
/** KUKA flange loads (Spez Fig. 4-7): Fa N, Fr N, Mk N.m, Mg N.m - operation, E-stop. */
const KR_FLANGE_OP = [9200, 7900, 4200, 2310];
const KR_FLANGE_ES = [10500, 12500, 9000, 5600];
const G0 = 9.80665;

function gPl(o is Vector, n is Vector, x is Vector) returns Plane
{
    return plane(o * meter, n, x);
}

function gShift(pl is Plane, d is number) returns Plane
{
    return plane(pl.origin + pl.normal * d * meter, pl.normal, pl.x);
}

/** Extrude a closed polygon (plane u,v in m) along the plane normal by depth m; sketch removed. */
function gPrism(context is Context, id is Id, pl is Plane, pts is array, depth is number) returns Query
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    var p2 = [];
    for (var p in pts)
        p2 = append(p2, vector(p[0], p[1]) * meter);
    p2 = append(p2, p2[0]);
    skPolyline(sk, "pl", { "points" : p2 });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : pl.normal,
                "endBound" : BoundingType.BLIND, "endDepth" : depth * meter });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk") });
    return qCreatedBy(id + "ex", EntityType.BODY);
}

function gMap(o is array, s is array, n is array, p is array) returns array
{
    return [o[0] + s[0] * p[0] + n[0] * p[1], o[1] + s[1] * p[0] + n[1] * p[1]];
}

/** Hollow rectangular tube member in a plane: length L along s from o, in-plane width b along n, depth d along the
 *  plane normal, wall t. miter = 45 deg trimmed ends (frame corner), else square cut (butt between members). */
function gMember(context is Context, id is Id, pl is Plane, o is array, s is array, n is array, L is number, b is number,
    t is number, d is number, miter is boolean) returns Query
{
    const r2 = sqrt(2);
    var outer = [[0, 0], [L, 0], [L, b], [0, b]];
    var inner = [[0, t], [L, t], [L, b - t], [0, b - t]];
    if (miter)
    {
        outer = [[0, 0], [L, 0], [L - b, b], [b, b]];
        inner = [[t + t * r2, t], [L - t - t * r2, t], [L - (b - t) - t * r2, b - t], [b - t + t * r2, b - t]];
    }
    var po = [];
    var pi = [];
    for (var p in outer)
        po = append(po, gMap(o, s, n, p));
    for (var p in inner)
        pi = append(pi, gMap(o, s, n, p));
    const qo = gPrism(context, id + "o", pl, po, d);
    const qi = gPrism(context, id + "i", gShift(pl, t), pi, d - 2 * t);
    opBoolean(context, id + "cut", { "tools" : qi, "targets" : qo, "operationType" : BooleanOperationType.SUBTRACTION });
    return qCreatedBy(id + "o", EntityType.BODY);
}

/** Four mitered members of a rectangular frame u0..u1 x v0..v1 in plane pl; returns [bottom, right, top, left]. */
function gFrame(context is Context, id is Id, pl is Plane, u0 is number, v0 is number, u1 is number, v1 is number,
    b is number, t is number, d is number) returns array
{
    return [gMember(context, id + "b", pl, [u0, v0], [1, 0], [0, 1], u1 - u0, b, t, d, true),
            gMember(context, id + "r", pl, [u1, v0], [0, 1], [-1, 0], v1 - v0, b, t, d, true),
            gMember(context, id + "t", pl, [u1, v1], [-1, 0], [0, -1], u1 - u0, b, t, d, true),
            gMember(context, id + "l", pl, [u0, v1], [0, -1], [1, 0], v1 - v0, b, t, d, true)];
}

function gAnnulusSketch(context is Context, id is Id, pl is Plane, od is number, w is number)
{
    const sk = newSketchOnPlane(context, id, { "sketchPlane" : pl });
    skCircle(sk, "o", { "center" : vector(0, 0) * meter, "radius" : od / 2 * meter });
    skCircle(sk, "i", { "center" : vector(0, 0) * meter, "radius" : (od / 2 - w) * meter });
    skSolve(sk);
}

/** Bent CHS tube through points (unitless m Vectors) with bend radius R; straight annulus extrudes + revolved bends,
 *  unioned into one body. Returns the frozen body query. */
function gBentTube(context is Context, id is Id, pts is array, R is number, od is number, w is number) returns Query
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
    for (var i = 0; i < n - 1; i += 1)
    {
        const a = pts[i] + dirs[i] * trim[i];
        const b = pts[i + 1] - dirs[i] * trim[i + 1];
        const L = norm(b - a);
        if (L < -1e-9)
            throw regenError("Bent tube segment too short for its bend radius - reduce the bend radius or lengthen the segment.");
        if (L > 1e-6)
        {
            const pl = gPl(a, dirs[i], perpendicularVector(dirs[i]));
            gAnnulusSketch(context, id + ("s" ~ i), pl, od, w);
            opExtrude(context, id + ("e" ~ i), { "entities" : qSketchRegion(id + ("s" ~ i), true), "direction" : dirs[i],
                        "endBound" : BoundingType.BLIND, "endDepth" : L * meter });
            opDeleteBodies(context, id + ("ds" ~ i), { "entities" : qCreatedBy(id + ("s" ~ i)) });
        }
        if (i < n - 2)
        {
            const d1 = dirs[i];
            const d2 = dirs[i + 1];
            const th = acos(max(-1, min(1, dot(d1, d2)))) / radian;
            if (th > 1e-4)
            {
                const p0 = b;
                const nr = normalize(d2 - d1 * dot(d2, d1));
                const c = p0 + nr * R;
                const ax = normalize(cross(p0 - c, d1));
                gAnnulusSketch(context, id + ("bs" ~ i), gPl(p0, d1, nr), od, w);
                opRevolve(context, id + ("b" ~ i), { "entities" : qSketchRegion(id + ("bs" ~ i), true), "axis" : line(c * meter, ax),
                            "angleForward" : th * radian });
                opDeleteBodies(context, id + ("dbs" ~ i), { "entities" : qCreatedBy(id + ("bs" ~ i)) });
            }
        }
    }
    const all = qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SOLID);
    if (size(evaluateQuery(context, all)) > 1)
        opBoolean(context, id + "u", { "tools" : all, "operationType" : BooleanOperationType.UNION });
    const probe = pts[0] + dirs[0] * 0.005 + perpendicularVector(dirs[0]) * (od / 2 - w / 2);
    return qUnion(evaluateQuery(context, qContainsPoint(qBodyType(qAllModifiableSolidBodies(), BodyType.SOLID), probe * meter)));
}

function gLineX(p is array, d is array, q is array, e is array) returns array
{
    const den = d[0] * e[1] - d[1] * e[0];
    const s = ((q[0] - p[0]) * e[1] - (q[1] - p[1]) * e[0]) / den;
    return [p[0] + d[0] * s, p[1] + d[1] * s];
}

/** Inward offset (by ts) of an open profile that starts and ends on the axis v = 0; interior to the right. */
function gOffsetProfile(Q is array, ts is number) returns array
{
    const n = size(Q);
    var P = [];
    var D = [];
    for (var i = 0; i < n - 1; i += 1)
    {
        const du = Q[i + 1][0] - Q[i][0];
        const dv = Q[i + 1][1] - Q[i][1];
        const L = sqrt(du * du + dv * dv);
        const d = [du / L, dv / L];
        P = append(P, [Q[i][0] + d[1] * ts, Q[i][1] - d[0] * ts]);
        D = append(D, d);
    }
    var out = [gLineX(P[0], D[0], [0, 0], [1, 0])];
    for (var i = 1; i < n - 1; i += 1)
        out = append(out, gLineX(P[i - 1], D[i - 1], P[i], D[i]));
    out = append(out, gLineX(P[n - 2], D[n - 2], [0, 0], [1, 0]));
    return out;
}

function gRevolveY(context is Context, id is Id, prof is array) returns Query
{
    const pl = gPl(vector(0, 0, 0), vector(1, 0, 0), vector(0, 1, 0));
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    var p2 = [];
    for (var p in prof)
        p2 = append(p2, vector(p[0], p[1]) * meter);
    p2 = append(p2, p2[0]);
    skPolyline(sk, "pl", { "points" : p2 });
    skSolve(sk);
    opRevolve(context, id + "rv", { "entities" : qSketchRegion(id + "sk"), "axis" : line(vector(0, 0, 0) * meter, vector(0, 1, 0)),
                "angleForward" : 2 * PI * radian });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk") });
    return qCreatedBy(id + "rv", EntityType.BODY);
}

function gBox(context is Context, id is Id, a is Vector, b is Vector) returns Query
{
    fCuboid(context, id, { "corner1" : a * meter, "corner2" : b * meter });
    return qCreatedBy(id, EntityType.BODY);
}

/** RHS elastic section modulus, bending with h in the load direction. */
function gZrhs(b is number, h is number, t is number) returns number
{
    return (b * h ^ 3 - (b - 2 * t) * (h - 2 * t) ^ 3) / (6 * h);
}

function gThemeColor(theme is GondolaTheme) returns Color
{
    if (theme == GondolaTheme.WHITE)
        return color(0.93, 0.93, 0.95);
    if (theme == GondolaTheme.BLUE)
        return color(0.10, 0.25, 0.70);
    if (theme == GondolaTheme.ORANGE)
        return color(0.90, 0.40, 0.10);
    return color(0.80, 0.08, 0.10);
}

/** Allowed Lz (m) on the payload diagram for mass m and radial offset Lxy; -1 when outside every curve. */
function gPayloadLzAllow(m is number, lxy is number) returns number
{
    for (var c in KR_PAYLOAD_CURVES)
    {
        if (m <= c[0] + 1e-9)
        {
            if (lxy > c[1])
                return -1;
            return c[3] - (c[3] - c[2]) * lxy / c[1];
        }
    }
    return -1;
}


function gondolaBody(context is Context, id is Id, definition is map, st is box)
    {
        const nS = definition.seats;
        const pitch = definition.pitch / meter;
        const bb = definition.bb / meter;
        const bd = definition.bd / meter;
        const bt = definition.bt / meter;
        const pb = definition.pb / meter;
        const pt = definition.pt / meter;
        const Dp = definition.platDepth / meter;
        const tA = definition.tA / meter;
        const tH = definition.tH / meter;
        const tg = definition.tg / meter;
        const Rs = definition.shellR / meter;
        const ts = definition.shellT / meter;
        if (bt * 2 >= min(bb, bd) || pt * 2 >= pb)
            throw regenError("Tube wall is too thick for the section - reduce the wall or enlarge the section.");
        st[] = "layout (m): flange face y = 0, flange";
        // layout (m): flange face y = 0, flange axis z = 0
        const yB = tA + tH;                 // backbone back face
        const yF = yB + bd;                 // backbone front face = seat back
        const zS = -definition.flangeAboveSeat / meter;   // seat pan top
        const panT = 0.03;
        const zPt = zS - panT;              // platform top
        const W = nS * pitch + bb;
        const u0 = -W / 2;
        const u1 = W / 2;
        const v0 = zPt - pb;
        const v1 = zS + definition.backboneTop / meter;
        if (v1 - v0 < 3 * bb)
            throw regenError("Backbone frame is too short for its tube width - raise the backbone top.");
        if (bb / 2 > v1 - bb || -bb / 2 < v0 + bb)
            throw regenError("The flange axis must lie inside the backbone frame - adjust the flange height or backbone top.");
        var parts = [];   // [query, name, kind] kind: S steel, F FRP shell, G FRP seat
        st[] = "adapter plate + hub plate";
        // adapter plate + hub plate
        const adR = 0.13;
        fCylinder(context, id + "adapter", { "bottomCenter" : vector(0, 0, 0) * meter, "topCenter" : vector(0, tA, 0) * meter, "radius" : adR * meter });
        var tools = [];
        for (var i = 0; i < 12; i += 1)
        {
            const a = (15 + 30 * i) * degree;
            const r = i == 11 ? 0.006 : 0.00675;     // 11 x 13.5 clearance holes + 12 H7 locating pin hole at Xm
            const c = vector(0.1 * cos(a), 0, 0.1 * sin(a));
            fCylinder(context, id + ("h" ~ i), { "bottomCenter" : (c - vector(0, 0.01, 0)) * meter, "topCenter" : (c + vector(0, tA + 0.01, 0)) * meter, "radius" : r * meter });
            tools = append(tools, qCreatedBy(id + ("h" ~ i), EntityType.BODY));
        }
        opBoolean(context, id + "adHoles", { "tools" : qUnion(tools), "targets" : qCreatedBy(id + "adapter", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        const qAdapter = qCreatedBy(id + "adapter", EntityType.BODY);
        parts = append(parts, [qAdapter, "Gondola - Adapter plate ISO 9409-1-200-11-M12", "S"]);
        const hubH = 0.18;
        st[] = "hub";
        parts = append(parts, [gBox(context, id + "hub", vector(-hubH, tA, -hubH), vector(hubH, yB, hubH)), "Gondola - Hub plate", "S"]);
        st[] = "backbone frame in the XZ plane (plane";
        // backbone frame in the XZ plane (plane normal -Y from the front face, v = +Z)
        const plB = gPl(vector(0, yF, 0), vector(0, -1, 0), vector(1, 0, 0));
        const fr = gFrame(context, id + "bk", plB, u0, v0, u1, v1, bb, bt, bd);
        const frN = ["bottom rail", "right post", "top rail", "left post"];
        for (var i = 0; i < 4; i += 1)
            parts = append(parts, [fr[i], "Gondola - Backbone " ~ frN[i] ~ " RHS", "S"]);
        parts = append(parts, [gMember(context, id + "bkX", plB, [u0 + bb, -bb / 2], [1, 0], [0, 1], W - 2 * bb, bb, bt, bd, false), "Gondola - Backbone cross member RHS", "S"]);
        if (nS == 2)
        {
            parts = append(parts, [gMember(context, id + "bkP0", plB, [-bb / 2, v0 + bb], [0, 1], [1, 0], -bb / 2 - (v0 + bb), bb, bt, bd, false), "Gondola - Backbone center post lower RHS", "S"]);
            parts = append(parts, [gMember(context, id + "bkP1", plB, [-bb / 2, bb / 2], [0, 1], [1, 0], v1 - bb - bb / 2, bb, bt, bd, false), "Gondola - Backbone center post upper RHS", "S"]);
        }
        st[] = "seat platform in the XY plane (normal";
        // seat platform in the XY plane (normal +Z, v = +Y), from the backbone front face forward
        const plP = gPl(vector(0, 0, v0), vector(0, 0, 1), vector(1, 0, 0));
        const pf = gFrame(context, id + "pl", plP, u0, yF, u1, yF + Dp, pb, pt, pb);
        const pfN = ["back rail", "right rail", "front rail", "left rail"];
        for (var i = 0; i < 4; i += 1)
            parts = append(parts, [pf[i], "Gondola - Seat platform " ~ pfN[i] ~ " SHS", "S"]);
        if (nS == 2)
            parts = append(parts, [gMember(context, id + "plC", plP, [-pb / 2, yF + pb], [0, 1], [1, 0], Dp - 2 * pb, pb, pt, pb, false), "Gondola - Seat platform center rail SHS", "S"]);
        st[] = "knee gussets (YZ plane) on the platfo";
        // knee gussets (YZ plane) on the platform rails against the backbone face
        const gs = min(0.25, Dp * 0.45);
        var gx = [u0 + pb / 2, u1 - pb / 2];
        if (nS == 2)
            gx = append(gx, 0);
        for (var i = 0; i < size(gx); i += 1)
        {
            const plG = gPl(vector(gx[i] - tg / 2, 0, 0), vector(1, 0, 0), vector(0, 1, 0));
            parts = append(parts, [gPrism(context, id + ("gu" ~ i), plG, [[yF, zPt], [yF + gs, zPt], [yF, zPt + gs]], tg), "Gondola - Knee gusset " ~ (i + 1), "S"]);
        }
        st[] = "FRP seat shells";
        // FRP seat shells
        var seatX = [];
        for (var i = 0; i < nS; i += 1)
            seatX = append(seatX, (i - (nS - 1) / 2) * pitch);
        for (var i = 0; i < nS; i += 1)
        {
            const xc = seatX[i];
            const qa = gBox(context, id + ("sp" ~ i), vector(xc - 0.23, yF + 0.03, zPt), vector(xc + 0.23, yF + 0.03 + 0.46, zS));
            const qb = gBox(context, id + ("sb" ~ i), vector(xc - 0.23, yF, zPt), vector(xc + 0.23, yF + 0.03, zS + 0.70));
            opBoolean(context, id + ("su" ~ i), { "tools" : qUnion([qa, qb]), "operationType" : BooleanOperationType.UNION });
            parts = append(parts, [qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), vector(xc, yF + 0.015, zS + 0.3) * meter))), "Gondola - Seat shell " ~ (i + 1) ~ " (FRP)", "G"]);
        }
        st[] = "bent-tube footrest and over-shoulder ";
        // bent-tube footrest and over-shoulder restraints
        const fOd = definition.footOd / meter;
        const rOd = definition.restOd / meter;
        const K = definition.bendK;
        const xs = max(0.2, nS * pitch / 2 - 0.2);
        const yFr = yF + Dp - pb / 2;
        const zFoot = zS - 0.45;
        parts = append(parts, [gBentTube(context, id + "foot", [vector(-xs, yFr, v0), vector(-xs, yFr, v0 - 0.10), vector(-xs, yFr + 0.30, zFoot),
                            vector(xs, yFr + 0.30, zFoot), vector(xs, yFr, v0 - 0.10), vector(xs, yFr, v0)], K * fOd, fOd, 0.004), "Gondola - Footrest bent CHS", "S"]);
        const zR = v1 - bb / 2;
        for (var i = 0; i < nS; i += 1)
        {
            const x1 = seatX[i] - 0.17;
            const x2 = seatX[i] + 0.17;
            parts = append(parts, [gBentTube(context, id + ("rest" ~ i), [vector(x1, yF, zR), vector(x1, yF + 0.25, zR), vector(x1, yF + 0.38, zS + 0.22),
                                vector(x2, yF + 0.38, zS + 0.22), vector(x2, yF + 0.25, zR), vector(x2, yF, zR)], K * rOd, rOd, 0.0032),
                        "Gondola - Over-shoulder restraint " ~ (i + 1) ~ " bent CHS", "S"]);
        }
        st[] = "themed capsule shell (FRP): revolved ";
        // themed capsule shell (FRP): revolved about the flange axis, aft wall clears the robot flange
        const ya = 0.002;
        const yN = yF + Dp + 0.35;
        const yT = yN + definition.noseL / meter;
        const rT = min(definition.noseTip / meter, Rs * 0.9);
        const prof = [[ya, 0], [ya, 0.85 * Rs], [ya + 0.10, Rs], [yN, Rs], [yT, rT], [yT, 0]];
        const qShell = gRevolveY(context, id + "shO", prof);
        const qIn = gRevolveY(context, id + "shI", gOffsetProfile(prof, ts));
        opBoolean(context, id + "shCut", { "tools" : qIn, "targets" : qShell, "operationType" : BooleanOperationType.SUBTRACTION });
        const qHole = gBox(context, id + "shHole", vector(-0.2, -0.01, -0.2), vector(0.2, ya + ts + 0.05, 0.2));
        const qPit = gBox(context, id + "shPit", vector(-0.95 * Rs, yF - 0.05, zS + definition.sill / meter), vector(0.95 * Rs, yF + Dp + 0.10, Rs + 0.1));
        opBoolean(context, id + "shOpen", { "tools" : qUnion([qHole, qPit]), "targets" : qShell, "operationType" : BooleanOperationType.SUBTRACTION });
        if (definition.fins)
        {
            var fq = [];
            const fs = definition.finSpan / meter;
            for (var k = 0; k < 3; k += 1)
            {
                const ph = [0, 180, 270][k] * degree;
                const e = vector(cos(ph), 0, sin(ph));
                const nrm = cross(vector(0, 1, 0), e);
                const plF = gPl(nrm * -0.003, nrm, vector(0, 1, 0));
                fq = append(fq, gPrism(context, id + ("fin" ~ k), plF, [[ya + 0.10, Rs - ts / 2], [ya + 0.60, Rs - ts / 2], [ya + 0.35, Rs + fs], [ya + 0.10, Rs + fs]], 0.006));
            }
            opBoolean(context, id + "finU", { "tools" : qUnion(append(fq, qShell)), "operationType" : BooleanOperationType.UNION });
        }
        parts = append(parts, [qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), vector(0, (ya + 0.10 + yN) / 2, -(Rs - ts / 2)) * meter))),
                    "Gondola - Capsule shell (FRP, themed)", "F"]);
        st[] = "materials, names, appearance; mass pr";
        // materials, names, appearance; mass properties
        const matS = material("S355J2 structural steel", 7850 * kilogram / meter ^ 3);
        const matF = material("GRP / FRP laminate", 1850 * kilogram / meter ^ 3);
        var mTot = 0;
        var mSteel = 0;
        var mFrp = 0;
        var mom = vector(0, 0, 0);
        var names = [];
        for (var p in parts)
        {
            const isS = p[2] == "S";
            const rho = isS ? 7850 : 1850;
            var ok = false;
            try silent
            {
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.NAME, "value" : p[1] });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.MATERIAL, "value" : isS ? matS : matF });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.APPEARANCE,
                                       "value" : p[2] == "F" ? gThemeColor(definition.theme) : (p[2] == "G" ? color(0.15, 0.15, 0.17) : color(0.55, 0.57, 0.6)) });
                ok = true;
            }
            if (!ok)
                reportFeatureWarning(context, id, "Could not name or color " ~ p[1] ~ ". Geometry unaffected.");
            const v = evVolume(context, { "entities" : p[0] }) / meter ^ 3;
            const c = evApproximateCentroid(context, { "entities" : p[0] }) / meter;
            mTot += v * rho;
            mom += c * v * rho;
            if (isS)
                mSteel += v * rho;
            else
                mFrp += v * rho;
            names = append(names, p[1]);
        }
        const mStruct = mTot;
        for (var xc in seatX)
        {
            mTot += definition.riderMass;
            mom += vector(xc, yF + 0.03 + definition.riderCgFwd / meter, zS + definition.riderCgUp / meter) * definition.riderMass;
        }
        const cg = mom / mTot;
        const Lz = cg[1];
        const Lxy = sqrt(cg[0] ^ 2 + cg[2] ^ 2);
        const r = sqrt(Lz ^ 2 + Lxy ^ 2);
        st[] = "flange loads: resultant load factor n";
        // flange loads: resultant load factor n in the worst direction
        const lo = [mTot * G0 * definition.nOp, mTot * G0 * definition.nOp, mTot * G0 * definition.nOp * r, mTot * G0 * definition.nOp * Lxy];
        const le = [mTot * G0 * definition.nEs, mTot * G0 * definition.nEs, mTot * G0 * definition.nEs * r, mTot * G0 * definition.nEs * Lxy];
        const lzA = gPayloadLzAllow(mTot, Lxy);
        st[] = "flange screws 11 x M12 12.9 on PCD 20";
        // flange screws 11 x M12 12.9 on PCD 200 (EN 1993-1-8 Ft,Rd = 0.9 fub As / 1.25)
        const boltT = 4 * le[2] / (11 * 0.2) + le[0] / 11;
        const boltR = 0.9 * 1200e6 * 84.3e-6 / 1.25;
        st[] = "adapter-to-hub fillet weld ring (fvw,";
        // adapter-to-hub fillet weld ring (fvw,d = fu / (sqrt3 beta gM2), S355)
        const aw = definition.weldA / meter;
        const tauW = le[2] / (PI * adR ^ 2 * aw) + le[0] / (2 * PI * adR * aw);
        const fvw = 470e6 / (sqrt(3) * 0.9 * 1.25);
        st[] = "members";
        // members
        const fyA = 355e6 / definition.sf;
        const P = nS * definition.riderMass * G0 * definition.nEs * definition.impact;
        const railM = P / (nS == 2 ? 2 : 2) * (0.03 + definition.riderCgFwd / meter);
        const sRail = railM / gZrhs(pb, pb, pt);
        const crossM = (mTot / 2) * G0 * definition.nEs * definition.impact * (nS == 2 ? pitch / 2 : W / 4);
        const sCross = crossM / gZrhs(bd, bb, bt);
        st[] = "clearance to the shell inner surface ";
        // clearance to the shell inner surface (frame corners, footrest)
        const rIn = Rs - ts;
        const dFrame = max(sqrt(u1 ^ 2 + v1 ^ 2), sqrt(u1 ^ 2 + v0 ^ 2));
        const dFoot = sqrt((xs + fOd / 2) ^ 2 + (zFoot - fOd / 2) ^ 2);
        const clr = rIn - max(dFrame, dFoot);
        const gates = [
                ["Payload mass (KUKA rated 600 kg)", mTot, 600, "kg", mTot <= 600 ? "PASS" : "FAIL"],
                ["Payload diagram Lz at Lxy " ~ krF(Lxy * 1000, 0) ~ " mm", Lz * 1000, lzA * 1000, "mm", (lzA > 0 && Lz <= lzA) ? "PASS" : "FAIL"],
                ["Flange Fa, operation / E-stop", lo[0] / 1000, KR_FLANGE_OP[0] / 1000, "kN", le[0] > KR_FLANGE_ES[0] ? "FAIL" : (lo[0] > KR_FLANGE_OP[0] ? "WARN" : "PASS")],
                ["Flange Fr, operation / E-stop", lo[1] / 1000, KR_FLANGE_OP[1] / 1000, "kN", le[1] > KR_FLANGE_ES[1] ? "FAIL" : (lo[1] > KR_FLANGE_OP[1] ? "WARN" : "PASS")],
                ["Flange Mk tilting, operation / E-stop", lo[2] / 1000, KR_FLANGE_OP[2] / 1000, "kN.m", le[2] > KR_FLANGE_ES[2] ? "FAIL" : (lo[2] > KR_FLANGE_OP[2] ? "WARN" : "PASS")],
                ["Flange Mg torsion, operation / E-stop", lo[3] / 1000, KR_FLANGE_OP[3] / 1000, "kN.m", le[3] > KR_FLANGE_ES[3] ? "FAIL" : (lo[3] > KR_FLANGE_OP[3] ? "WARN" : "PASS")],
                ["Flange screw tension, 11 x M12 12.9 (E-stop)", boltT / 1000, boltR / 1000, "kN", boltT <= boltR ? "PASS" : "FAIL"],
                ["Adapter fillet weld a" ~ krF(aw * 1000, 0) ~ " shear (E-stop)", tauW / 1e6, fvw / 1e6, "MPa", tauW <= fvw ? "PASS" : "FAIL"],
                ["Platform rail bending (E-stop x impact)", sRail / 1e6, fyA / 1e6, "MPa", sRail <= fyA ? "PASS" : "FAIL"],
                ["Backbone cross member bending (E-stop x impact)", sCross / 1e6, fyA / 1e6, "MPa", sCross <= fyA ? "PASS" : "FAIL"],
                ["Shell clearance to frame / footrest", clr * 1000, 15, "mm", clr * 1000 >= 15 ? "PASS" : "FAIL"]];
        var nFail = 0;
        for (var g in gates)
        {
            if (g[4] == "FAIL")
            {
                nFail += 1;
                reportFeatureWarning(context, id, "Gondola gate FAILED: " ~ g[0] ~ " = " ~ krF(g[1], 2) ~ " " ~ g[3] ~ " (limit " ~ krF(g[2], 2) ~ ").");
            }
        }
        st[] = "EE_MOUNT: Z along the flange axis int";
        // EE_MOUNT: Z along the flange axis into the gondola, X down (matches KUKA TOOL_FLANGE)
        opMateConnector(context, id + "mcEE", { "coordSystem" : coordSystem(vector(0, 0, 0) * meter, vector(0, 0, -1), vector(0, 1, 0)), "owner" : qAdapter });
        setProperty(context, { "entities" : qCreatedBy(id + "mcEE", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "EE_MOUNT" });
        setVariable(context, "gondola", { "mass" : mTot, "structureMass" : mStruct, "steelMass" : mSteel, "frpMass" : mFrp, "riders" : nS,
                        "cg" : cg, "Lz" : Lz, "Lxy" : Lxy, "loadsOp" : lo, "loadsEs" : le, "gates" : gates, "fails" : nFail, "parts" : names });
        if (nFail == 0)
            reportFeatureInfo(context, id, "Gondola " ~ krF(mTot, 0) ~ " kg incl. " ~ nS ~ " riders (structure " ~ krF(mStruct, 0) ~ " kg), CG Lz " ~ krF(Lz * 1000, 0) ~ " mm, Lxy " ~ krF(Lxy * 1000, 0) ~ " mm - all gates pass.");
}

annotation { "Feature Type Name" : "Ride Gondola", "Feature Type Description" :
        "Fabricated two-seat ride gondola for the KUKA KR 600 R2830 F flange: S355 mitered-RHS and bent-tube weldment, ISO 9409-1-200-11-M12 adapter, FRP seats and a themed space-capsule shell, gated against the KUKA payload diagram, flange loads, screws, welds and member bending." }
export const rideGondola = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Riders and loads" }
        {
            annotation { "Name" : "Seats (side by side)" }
            isInteger(definition.seats, { (unitless) : [1, 2, 2] } as IntegerBoundSpec);
            annotation { "Name" : "Seat pitch" }
            isLength(definition.pitch, { (meter) : [0.5, 0.66, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Patron mass, ASTM F2291 strength (kg)" }
            isReal(definition.riderMass, { (unitless) : [50, 136.078, 200] } as RealBoundSpec);
            annotation { "Name" : "Rider CG forward of seat back" }
            isLength(definition.riderCgFwd, { (meter) : [0.05, 0.20, 0.5] } as LengthBoundSpec);
            annotation { "Name" : "Rider CG above seat pan" }
            isLength(definition.riderCgUp, { (meter) : [0.05, 0.25, 0.6] } as LengthBoundSpec);
            annotation { "Name" : "Operating load factor (g, MuJoCo peak)" }
            isReal(definition.nOp, { (unitless) : [1, 1.7, 6] } as RealBoundSpec);
            annotation { "Name" : "E-stop load factor (g, verify with KUKA brake data)" }
            isReal(definition.nEs, { (unitless) : [1, 2.5, 8] } as RealBoundSpec);
            annotation { "Name" : "Impact factor (F2291)" }
            isReal(definition.impact, { (unitless) : [1, 1.2, 3] } as RealBoundSpec);
            annotation { "Name" : "Safety factor on yield" }
            isReal(definition.sf, { (unitless) : [1, 1.33, 4] } as RealBoundSpec);
        }
        annotation { "Group Name" : "Weldment (S355)" }
        {
            annotation { "Name" : "Flange axis above seat pan" }
            isLength(definition.flangeAboveSeat, { (meter) : [0, 0.30, 0.8] } as LengthBoundSpec);
            annotation { "Name" : "Backbone top above seat pan" }
            isLength(definition.backboneTop, { (meter) : [0.4, 0.80, 1.2] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS width (in plane)" }
            isLength(definition.bb, { (meter) : [0.05, 0.12, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS depth" }
            isLength(definition.bd, { (meter) : [0.04, 0.08, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS wall" }
            isLength(definition.bt, { (meter) : [0.003, 0.006, 0.02] } as LengthBoundSpec);
            annotation { "Name" : "Platform SHS size" }
            isLength(definition.pb, { (meter) : [0.04, 0.08, 0.2] } as LengthBoundSpec);
            annotation { "Name" : "Platform SHS wall" }
            isLength(definition.pt, { (meter) : [0.003, 0.005, 0.016] } as LengthBoundSpec);
            annotation { "Name" : "Seat platform depth" }
            isLength(definition.platDepth, { (meter) : [0.4, 0.55, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Adapter plate thickness" }
            isLength(definition.tA, { (meter) : [0.02, 0.04, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Hub plate thickness" }
            isLength(definition.tH, { (meter) : [0.01, 0.02, 0.05] } as LengthBoundSpec);
            annotation { "Name" : "Gusset thickness" }
            isLength(definition.tg, { (meter) : [0.006, 0.010, 0.03] } as LengthBoundSpec);
            annotation { "Name" : "Adapter fillet weld throat" }
            isLength(definition.weldA, { (meter) : [0.003, 0.008, 0.02] } as LengthBoundSpec);
            annotation { "Name" : "Footrest CHS OD" }
            isLength(definition.footOd, { (meter) : [0.02, 0.0483, 0.1] } as LengthBoundSpec);
            annotation { "Name" : "Restraint CHS OD" }
            isLength(definition.restOd, { (meter) : [0.02, 0.0424, 0.1] } as LengthBoundSpec);
            annotation { "Name" : "Bend radius (x OD)" }
            isReal(definition.bendK, { (unitless) : [1.5, 3, 6] } as RealBoundSpec);
        }
        annotation { "Group Name" : "Theme shell (FRP)" }
        {
            annotation { "Name" : "Theme color" }
            definition.theme is GondolaTheme;
            annotation { "Name" : "Capsule radius" }
            isLength(definition.shellR, { (meter) : [0.7, 1.0, 1.5] } as LengthBoundSpec);
            annotation { "Name" : "Nose length" }
            isLength(definition.noseL, { (meter) : [0.1, 0.5, 1.5] } as LengthBoundSpec);
            annotation { "Name" : "Nose tip radius" }
            isLength(definition.noseTip, { (meter) : [0.05, 0.35, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Shell thickness" }
            isLength(definition.shellT, { (meter) : [0.002, 0.004, 0.012] } as LengthBoundSpec);
            annotation { "Name" : "Cockpit sill above seat pan" }
            isLength(definition.sill, { (meter) : [0.05, 0.18, 0.5] } as LengthBoundSpec);
            annotation { "Name" : "Fins" }
            definition.fins is boolean;
            annotation { "Name" : "Fin span" }
            isLength(definition.finSpan, { (meter) : [0.1, 0.35, 0.8] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Design intent (prompt history)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Summary", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptSummary is string;
            annotation { "Name" : "v1 (2026-10-08)", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptV1 is string;
        }
    }
    {
        var err = undefined;
        var st = new box("start");
        try
        {
            gondolaBody(context, id, definition, st);
        }
        catch (e)
        {
            err = e;
        }
        if (err != undefined)
        {
            setVariable(context, "gondolaErr", st[] ~ " : " ~ toString(err));
            reportFeatureWarning(context, id, "DEBUG: " ~ toString(err));
        }
    }, {
        "seats" : 2, "pitch" : 0.66 * meter, "riderMass" : 136.078, "riderCgFwd" : 0.20 * meter, "riderCgUp" : 0.25 * meter,
        "nOp" : 1.7, "nEs" : 2.5, "impact" : 1.2, "sf" : 1.33,
        "flangeAboveSeat" : 0.30 * meter, "backboneTop" : 0.80 * meter, "bb" : 0.12 * meter, "bd" : 0.08 * meter, "bt" : 0.006 * meter,
        "pb" : 0.08 * meter, "pt" : 0.005 * meter, "platDepth" : 0.55 * meter, "tA" : 0.04 * meter, "tH" : 0.02 * meter, "tg" : 0.010 * meter,
        "weldA" : 0.008 * meter, "footOd" : 0.0483 * meter, "restOd" : 0.0424 * meter, "bendK" : 3,
        "theme" : GondolaTheme.RED, "shellR" : 1.0 * meter, "noseL" : 0.5 * meter, "noseTip" : 0.35 * meter, "shellT" : 0.004 * meter,
        "sill" : 0.18 * meter, "fins" : true, "finSpan" : 0.35 * meter,
        "promptSummary" : "Structurally sound fabricated ride gondola on the real KUKA flange: welded mitered RHS + bent tube, ISO 9409 adapter, simple themed rocket/space-capsule shell, gated against KUKA payload diagram and flange loads.",
        "promptV1" : "The ride needs to be structurally sound, welded frames with trimmed corners or bent tube, fabricated construction; the rider shell can be a simple representation; rides are heavily themed (rocket / space capsule)."
    });

annotation { "Table Type Name" : "Ride Gondola Gates" }
export const gondolaTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        const g = try silent(getVariable(context, "gondola"));
        if (g == undefined)
            return table("Ride Gondola - add the Ride Gondola feature", [tableColumnDefinition("n", "Status")], []);
        var rows = [];
        for (var r in g.gates)
        {
            var row = { "n" : r[0], "v" : krF(r[1], 2) ~ " " ~ r[3], "l" : krF(r[2], 2) ~ " " ~ r[3], "s" : r[4] };
            if (r[4] == "FAIL")
                rows = append(rows, tableRow(row, { "s" : tableCellError("s", "Exceeds limit") }));
            else
                rows = append(rows, tableRow(row));
        }
        rows = append(rows, tableRow({ "n" : "Mass: structure / steel / FRP", "v" : krF(g.structureMass, 0) ~ " / " ~ krF(g.steelMass, 0) ~ " / " ~ krF(g.frpMass, 0) ~ " kg", "l" : "", "s" : "INFO" }));
        return table("Ride Gondola - " ~ krF(g.mass, 0) ~ " kg payload, " ~ (g.fails == 0 ? "all gates pass" : g.fails ~ " gate(s) FAIL"),
            [tableColumnDefinition("n", "Check"), tableColumnDefinition("v", "Value"), tableColumnDefinition("l", "Limit"), tableColumnDefinition("s", "Result")], rows);
    });
