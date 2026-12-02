FeatureScript 3083;
import(path : "onshape/std/geometry.fs", version : "3083.0");

/*
 * 6-AXIS ROBOTIC ARM RIDE - PURCHASED AND FABRICATED ITEMS
 *   kukaRobotLinks : groups the imported KUKA KR 600 R2830 F STEP bodies (mastering pose) into 7 closed
 *                    composite links with J1-J6 joint connectors, KUKA axis data and a mass-matched density.
 * Source model: public Onshape doc "KUKA - KR 600 R2830 F" (CAE Tech Limited), copied in 2026-10-08.
 * KUKA data: Spez KR 600 FORTEC V5 (02.10.2017), copied in as a tab - motion range p24-25, envelope p26,
 * flange ISO 9409-1-200-11-M12 (12.9), machine-frame mounting p101 (8 x M24, 2 x pin 20 H7, mounting face 1100).
 *
 * CHANGELOG (newest first)
 * v0.6.3 2026-10-08  J1-J5 mates turn opposite to the KUKA axis direction: limits = sign x (KUKA range - mastering)
 *                    (A2 / A3 were mirrored: the arm could fold 110 deg backward and not reach forward).
 * v0.6.2 2026-10-08  Imported surface bodies (base housing 305 faces, arm motor housing) enclosed to solids
 *                    (thicken 3 mm fallback) so the base frame comes through as a part.
 * v0.6.1 2026-10-08  One unioned solid per link instead of closed composites (REST cannot insert closed
 *                    composites into assemblies); non-touching pieces kept and tagged kukaLink.
 * v0.6 2026-10-08  kukaRobotLinks.
 */

const KR_LINK_NAMES = ["KR600 R2830 F - A0 Base frame", "KR600 R2830 F - A1 Rotating column", "KR600 R2830 F - A2 Link arm",
                       "KR600 R2830 F - A3 Arm", "KR600 R2830 F - A4 Forearm", "KR600 R2830 F - A5 In-line wrist", "KR600 R2830 F - A6 Mounting flange"];
/** KUKA A1-A6: min deg, max deg, speed deg/s, mastering angle deg (Spez p24-25). */
/** Positive mate angle = this sign x KUKA axis direction (verified on the assembly 2026-10-08). */
const KR_SIGN = [-1, -1, -1, -1, -1, 1];
const KR_AXES = [[-185, 185, 80, 0], [-130, 20, 75, -90], [-100, 144, 70, 90], [-350, 350, 70, 0], [-120, 120, 70, 0], [-350, 350, 110, 0]];

function krF(v is number, p is number) returns string
{
    return toString(roundToPrecision(v, p));
}

/** Link index of a body from its centroid (m), robot in mastering pose (A2 -90, A3 +90), forward = +x. */
function krLinkOf(c is Vector, g is map) returns number
{
    const x = c[0];
    const z = c[2];
    if (z < g.zBase)
        return 0;
    if (z >= g.zArm)
    {
        if (x < g.xForearm)
            return 3;
        if (x < g.xWrist)
            return 4;
        if (x > g.xFlange)
            return 6;
        return 5;
    }
    if (x > g.xUpper0 && x < g.xUpper1 && z >= g.zUpper)
        return 2;
    return 1;
}

/** Union many thin plates: one try for all, else chunks of 16 (failing chunks fall back to pairwise), then the chunk results. */
function krUnionChunks(context is Context, id is Id, qs is array)
{
    var ok = false;
    try silent
    {
        opBoolean(context, id + "all", { "tools" : qUnion(qs), "operationType" : BooleanOperationType.UNION });
        ok = true;
    }
    if (ok)
        return;
    // remember one face per chunk to find the chunk body after its union
    var keys = [];
    var c = 0;
    for (var s = 0; s < size(qs); s += 16)
    {
        var chunk = [];
        for (var k = s; k < min(s + 16, size(qs)); k += 1)
            chunk = append(chunk, qs[k]);
        const key = evaluateQuery(context, qOwnedByBody(qUnion(chunk), EntityType.FACE))[0];
        var cok = false;
        try silent
        {
            opBoolean(context, id + ("c" ~ c), { "tools" : qUnion(chunk), "operationType" : BooleanOperationType.UNION });
            cok = true;
        }
        if (!cok)
        {
            for (var k = 1; k < size(chunk); k += 1)
                try silent
                {
                    opBoolean(context, id + ("c" ~ c ~ "p" ~ k), { "tools" : qUnion([qOwnerBody(key), chunk[k]]), "operationType" : BooleanOperationType.UNION });
                }
        }
        keys = append(keys, key);
        c += 1;
    }
    for (var k = 1; k < size(keys); k += 1)
        try silent
        {
            opBoolean(context, id + ("m" ~ k), { "tools" : qUnion([qOwnerBody(keys[0]), qOwnerBody(keys[k])]), "operationType" : BooleanOperationType.UNION });
        }
}

annotation { "Feature Type Name" : "KUKA Robot Links", "Feature Type Description" :
        "Groups the imported KUKA KR 600 R2830 F bodies into seven link parts (purchased item) with J1-J6 mate connectors, KUKA axis ranges and speeds as attributes, and a density matched to the 2650 kg robot weight." }
export const kukaRobotLinks = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Link sorting (mastering pose)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Base frame below z" }
            isLength(definition.zBase, { (meter) : [0, 0.55, 3] } as LengthBoundSpec);
            annotation { "Name" : "Arm / wrist region above z" }
            isLength(definition.zArm, { (meter) : [0, 2.0, 4] } as LengthBoundSpec);
            annotation { "Name" : "Link arm region above z" }
            isLength(definition.zUpper, { (meter) : [0, 1.2, 4] } as LengthBoundSpec);
            annotation { "Name" : "Link arm x from" }
            isLength(definition.xUpper0, { (meter) : [-2, 0.3, 3] } as LengthBoundSpec);
            annotation { "Name" : "Link arm x to" }
            isLength(definition.xUpper1, { (meter) : [-2, 0.7, 3] } as LengthBoundSpec);
            annotation { "Name" : "Forearm starts at x" }
            isLength(definition.xForearm, { (meter) : [-2, 0.75, 4] } as LengthBoundSpec);
            annotation { "Name" : "Wrist starts at x" }
            isLength(definition.xWrist, { (meter) : [-2, 1.42, 4] } as LengthBoundSpec);
            annotation { "Name" : "Flange starts at x" }
            isLength(definition.xFlange, { (meter) : [-2, 1.70, 4] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "KUKA geometry (Spez KR 600 FORTEC)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "A2 offset from A1 (500 mm)" }
            isLength(definition.a1, { (meter) : [0, 0.5, 2] } as LengthBoundSpec);
            annotation { "Name" : "A2 height above mounting face (1045 mm)" }
            isLength(definition.h2, { (meter) : [0, 1.045, 3] } as LengthBoundSpec);
            annotation { "Name" : "Link arm A2 to A3 (1300 mm)" }
            isLength(definition.l2, { (meter) : [0, 1.3, 3] } as LengthBoundSpec);
            annotation { "Name" : "Arm axis below A3 (55 mm)" }
            isLength(definition.a3, { (meter) : [-1, 0.055, 1] } as LengthBoundSpec);
            annotation { "Name" : "A3 to wrist center (1025 mm)" }
            isLength(definition.l3, { (meter) : [0, 1.025, 3] } as LengthBoundSpec);
            annotation { "Name" : "Wrist center to flange face (290 mm)" }
            isLength(definition.d6, { (meter) : [0, 0.29, 1] } as LengthBoundSpec);
            annotation { "Name" : "Robot weight (kg)" }
            isReal(definition.robotMass, { (unitless) : [100, 2650, 10000] } as RealBoundSpec);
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
        const g = { "zBase" : definition.zBase / meter, "zArm" : definition.zArm / meter, "zUpper" : definition.zUpper / meter,
                    "xUpper0" : definition.xUpper0 / meter, "xUpper1" : definition.xUpper1 / meter, "xForearm" : definition.xForearm / meter,
                    "xWrist" : definition.xWrist / meter, "xFlange" : definition.xFlange / meter };
        // imported surface bodies (base housing, arm motor housing, small panels) -> solids: enclose, else thicken 3 mm
        var nEnc = 0;
        var nThk = 0;
        var nSkip = 0;
        const sheets = evaluateQuery(context, qBodyType(qEverything(EntityType.BODY), BodyType.SHEET));
        for (var i = 0; i < size(sheets); i += 1)
        {
            const sh = sheets[i];
            const bx = evBox3d(context, { "topology" : sh });
            const ext = norm(bx.maxCorner - bx.minCorner) / meter;
            const ctr = norm((bx.maxCorner + bx.minCorner) / 2) / meter;
            if (ext < 0.25 && ctr < 0.01)
                continue; // origin reference squares from the STEP file
            var ok = false;
            try silent
            {
                opEnclose(context, id + ("enc" ~ i), { "entities" : sh });
                ok = size(evaluateQuery(context, qBodyType(qCreatedBy(id + ("enc" ~ i), EntityType.BODY), BodyType.SOLID))) > 0;
            }
            if (ok)
                nEnc += 1;
            else
            {
                try silent
                {
                    opThicken(context, id + ("thk" ~ i), { "entities" : qOwnedByBody(sh, EntityType.FACE), "thickness1" : 3 * millimeter, "thickness2" : 0 * meter });
                    ok = size(evaluateQuery(context, qBodyType(qCreatedBy(id + ("thk" ~ i), EntityType.BODY), BodyType.SOLID))) > 0;
                }
                if (!ok)
                {
                    // face-by-face thicken, then union the plates into one solid housing
                    const fcs = evaluateQuery(context, qOwnedByBody(sh, EntityType.FACE));
                    var got = [];
                    for (var f = 0; f < size(fcs); f += 1)
                    {
                        const fid = id + ("tf" ~ i ~ "_" ~ f);
                        try silent
                        {
                            opThicken(context, fid, { "entities" : fcs[f], "thickness1" : 3 * millimeter, "thickness2" : 1 * millimeter });
                            got = append(got, qBodyType(qCreatedBy(fid, EntityType.BODY), BodyType.SOLID));
                        }
                    }
                    if (size(got) > 0)
                    {
                        krUnionChunks(context, id + ("tu" ~ i), got);
                        ok = true;
                        if (size(got) < size(fcs))
                            reportFeatureInfo(context, id, (size(fcs) - size(got)) ~ " of " ~ size(fcs) ~ " faces of an imported surface could not be thickened.");
                    }
                }
                if (ok)
                    nThk += 1;
                else
                    nSkip += 1;
            }
            if (ok)
                try silent
                {
                    opDeleteBodies(context, id + ("dsh" ~ i), { "entities" : sh });
                }
        }
        try silent
        {
            opDeleteBodies(context, id + "dshLeft", { "entities" : qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SHEET) });
        }
        if (nSkip > 0)
            reportFeatureWarning(context, id, nSkip ~ " imported surface bodies could not be made solid and are left out of the links.");
        setVariable(context, "kuka_sheetFix", [nEnc, nThk, nSkip]);
        const bodies = evaluateQuery(context, qBodyType(qAllModifiableSolidBodies(), BodyType.SOLID));
        if (size(bodies) == 0)
            throw regenError("No imported robot bodies found - this feature must follow the KUKA import in the same Part Studio.");
        var groups = [[], [], [], [], [], [], []];
        var vol = [0, 0, 0, 0, 0, 0, 0];
        var total = 0;
        for (var b in bodies)
        {
            const k = krLinkOf(evApproximateCentroid(context, { "entities" : b }) / meter, g);
            const v = evVolume(context, { "entities" : b }) / meter ^ 3;
            groups[k] = append(groups[k], b);
            vol[k] += v;
            total += v;
        }
        for (var k = 0; k < 7; k += 1)
            if (size(groups[k]) == 0)
                throw regenError("Link sorting left " ~ KR_LINK_NAMES[k] ~ " empty - check the sorting boundaries.");
        const rho = definition.robotMass / total;
        const mat = material("KUKA KR 600 cast (density matched to " ~ krF(definition.robotMass, 0) ~ " kg)", rho * kilogram / meter ^ 3);
        // one solid part per link: union the link's bodies (closed composites cannot be inserted into assemblies by REST);
        // pieces that do not touch stay separate and are listed so the assembly can group them with their link
        var comps = [];
        var extras = [];
        for (var k = 0; k < 7; k += 1)
        {
            setProperty(context, { "entities" : qUnion(groups[k]), "propertyType" : PropertyType.MATERIAL, "value" : mat });
            if (size(groups[k]) > 1)
            {
                try silent
                {
                    opBoolean(context, id + ("union" ~ k), { "tools" : qUnion(groups[k]), "operationType" : BooleanOperationType.UNION });
                }
            }
            var left = evaluateQuery(context, qUnion(groups[k]));
            var big = left[0];
            var bigV = -1;
            for (var b in left)
            {
                const v = evVolume(context, { "entities" : b }) / meter ^ 3;
                if (v > bigV)
                {
                    bigV = v;
                    big = b;
                }
            }
            var n = 0;
            for (var b in left)
            {
                const isMain = b == big;
                n += isMain ? 0 : 1;
                setProperty(context, { "entities" : b, "propertyType" : PropertyType.NAME, "value" : isMain ? KR_LINK_NAMES[k] : (KR_LINK_NAMES[k] ~ " - detail " ~ n) });
                setProperty(context, { "entities" : b, "propertyType" : PropertyType.DESCRIPTION,
                                       "value" : "Purchased: KUKA KR 600 R2830 F industrial robot, " ~ KR_LINK_NAMES[k] });
                setAttribute(context, { "entities" : b, "name" : "kukaLink", "attribute" : { "link" : k, "main" : isMain } });
                if (!isMain)
                    extras = append(extras, k);
            }
            comps = append(comps, qUnion([big]));
        }
        // joint axes in the mastering pose (A2 -90: link arm vertical; A3 +90: arm horizontal along +x)
        const a1 = definition.a1 / meter;
        const zA2 = definition.h2 / meter;
        const zA3 = zA2 + definition.l2 / meter;
        const zArm = zA3 - definition.a3 / meter;
        const xW = a1 + definition.l3 / meter;
        const xF = xW + definition.d6 / meter;
        const V = function(x, y, z) { return vector(x, y, z) * meter; };
        const ax = [[V(0, 0, g.zBase), vector(0, 0, 1), vector(1, 0, 0)], [V(a1, 0, zA2), vector(0, 1, 0), vector(0, 0, 1)],
                    [V(a1, 0, zA3), vector(0, 1, 0), vector(1, 0, 0)], [V(g.xForearm, 0, zArm), vector(1, 0, 0), vector(0, 0, 1)],
                    [V(xW, 0, zArm), vector(0, 1, 0), vector(1, 0, 0)], [V(g.xFlange, 0, zArm), vector(1, 0, 0), vector(0, 0, 1)]];
        for (var j = 0; j < 6; j += 1)
        {
            for (var side in [0, 1])
            {
                const mid = id + ("mcJ" ~ (j + 1) ~ "s" ~ side);
                opMateConnector(context, mid, { "coordSystem" : coordSystem(ax[j][0], ax[j][2], ax[j][1]), "owner" : comps[j + side] });
                const mq = qCreatedBy(mid, EntityType.BODY);
                setProperty(context, { "entities" : mq, "propertyType" : PropertyType.NAME, "value" : side == 0 ? ("J" ~ (j + 1)) : ("J" ~ (j + 1) ~ "_C") });
                if (side == 0)
                {
                    const a = KR_AXES[j];
                    // mate angle 0 = mastering pose; mate = sign x (KUKA angle - mastering), limits follow
                    setAttribute(context, { "entities" : mq, "name" : "rcJoint", "attribute" : {
                                    "joint" : "J" ~ (j + 1), "kukaAxis" : "A" ~ (j + 1), "parent" : KR_LINK_NAMES[j], "child" : KR_LINK_NAMES[j + 1],
                                    "minDeg" : min(KR_SIGN[j] * (a[0] - a[3]), KR_SIGN[j] * (a[1] - a[3])), "maxDeg" : max(KR_SIGN[j] * (a[0] - a[3]), KR_SIGN[j] * (a[1] - a[3])), "sign" : KR_SIGN[j], "kukaMinDeg" : a[0], "kukaMaxDeg" : a[1],
                                    "masteringDeg" : a[3], "speedDegS" : a[2] } });
                }
            }
        }
        opMateConnector(context, id + "mcBase", { "coordSystem" : coordSystem(V(0, 0, 0), vector(1, 0, 0), vector(0, 0, 1)), "owner" : comps[0] });
        setProperty(context, { "entities" : qCreatedBy(id + "mcBase", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "ROBOT_BASE" });
        opMateConnector(context, id + "mcFlange", { "coordSystem" : coordSystem(V(xF, 0, zArm), vector(0, 0, -1), vector(1, 0, 0)), "owner" : comps[6] });
        setProperty(context, { "entities" : qCreatedBy(id + "mcFlange", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "TOOL_FLANGE" });
        var rows = [];
        for (var k = 0; k < 7; k += 1)
            rows = append(rows, { "name" : KR_LINK_NAMES[k], "bodies" : size(groups[k]), "mass" : vol[k] * rho });
        setVariable(context, "kuka_links", rows);
        setVariable(context, "kuka_extraPieces", size(extras));
        setVariable(context, "kuka_flangeCS", coordSystem(V(xF, 0, zArm), vector(0, 0, -1), vector(1, 0, 0)));
        reportFeatureInfo(context, id, size(bodies) ~ " bodies -> 7 link parts + " ~ size(extras) ~ " detail pieces, density " ~ krF(rho, 0) ~ " kg/m3, robot " ~ krF(definition.robotMass, 0) ~ " kg");
    }, {
        "zBase" : 0.55 * meter, "zArm" : 2.0 * meter, "zUpper" : 1.2 * meter, "xUpper0" : 0.3 * meter, "xUpper1" : 0.7 * meter,
        "xForearm" : 0.75 * meter, "xWrist" : 1.42 * meter, "xFlange" : 1.70 * meter,
        "a1" : 0.5 * meter, "h2" : 1.045 * meter, "l2" : 1.3 * meter, "a3" : 0.055 * meter, "l3" : 1.025 * meter, "d6" : 0.29 * meter,
        "robotMass" : 2650,
        "promptSummary" : "Purchased KUKA KR 600 R2830 F: imported STEP bodies grouped into 7 closed composite links with J1-J6 connectors, KUKA axis data and mass-matched density, for the ride assembly.",
        "promptV1" : "Robot must match a real KUKA; import the downloadable model, mate it up in the assembly, keep the massing model simple in the part studio since it is a purchased item."
    });


/* =====================================================================================================
 * rideGondola : fabricated two-seat ride gondola for the KUKA KR 600 R2830 F flange (purchased robot).
 *   Local frame: origin = robot flange face center, +Y = flange axis into the gondola (rider forward), +Z = up.
 *   Bolted ISO 9409-1-200-11-M12 adapter flange (M12 from the tool side, 8 x M16 to the gondola), S355 weldment: hub plate, mitered RHS backbone frame + cross member and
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
/** Quad on segment a-b (2D seat profile: s forward, h up), thickness t to the left (+1, normal (-dh, ds)) or right (-1) side. */
function gSlab(a is array, b is array, t is number, side is number) returns array
{
    const d = [b[0] - a[0], b[1] - a[1]];
    const L = sqrt(d[0] ^ 2 + d[1] ^ 2);
    const n = [-d[1] / L * side, d[0] / L * side];
    return [a, b, [b[0] + n[0] * t, b[1] + n[1] * t], [a[0] + n[0] * t, a[1] + n[1] * t]];
}

function gLerp(a is array, b is array, t is number) returns array
{
    return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
}

/** Point offset from segment a-b at fraction t by distance d to the given side (same convention as gSlab). */
function gOff(a is array, b is array, t is number, d is number, side is number) returns array
{
    const p = gLerp(a, b, t);
    const L = sqrt((b[0] - a[0]) ^ 2 + (b[1] - a[1]) ^ 2);
    return [p[0] - (b[1] - a[1]) / L * side * d, p[1] + (b[0] - a[0]) / L * side * d];
}

/** Tube (annulus cylinder) along X. */
function gTubeX(context is Context, id is Id, x0 is number, x1 is number, y is number, z is number, ro is number, ri is number) returns Query
{
    fCylinder(context, id + "o", { "bottomCenter" : vector(x0, y, z) * meter, "topCenter" : vector(x1, y, z) * meter, "radius" : ro * meter });
    if (ri > 0)
    {
        fCylinder(context, id + "i", { "bottomCenter" : vector(x0 - 0.01, y, z) * meter, "topCenter" : vector(x1 + 0.01, y, z) * meter, "radius" : ri * meter });
        opBoolean(context, id + "b", { "tools" : qCreatedBy(id + "i", EntityType.BODY), "targets" : qCreatedBy(id + "o", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
    }
    return qCreatedBy(id + "o", EntityType.BODY);
}

/**
 * One seat station: contoured FRP bucket (8 deg pan, ~9 deg back recline, hip / torso bolsters), molded PU cushions
 * (seat, back, headrest with head bolsters, side bolsters), and an individual over-shoulder restraint on its own pivot
 * shaft with two independent, diverse locks: a hydraulic lock cylinder (normally closed valve, infinitely variable)
 * and a mechanical ratchet with two spring-applied pawls; secondary crotch belt; two monitored sensors.
 * Seat profile coordinates: s = y - yF (forward of the backbone face), h = z - zS (above the seat pan top).
 * Returns [[query, name, kind], ...]; kinds as in rideGondola (S steel, K alloy steel, G FRP, P foam / vinyl,
 * H hydraulic, E electrical, B belt). g: xc, sgn (outboard side), n (seat number), yF, yB, zS, v1, K, rOd, rW,
 * open (deg), lever, ratR, ratT, shaftR, xPost (inner face of the outboard backbone post).
 */
function gSeatStation(context is Context, id is Id, g is map) returns array
{
    var parts = [];
    const xc = g.xc;
    const sgn = g.sgn;
    const yF = g.yF;
    const zS = g.zS;
    const nm = "Gondola - Seat " ~ g.n ~ " - ";
    const rn = "Gondola - Restraint " ~ g.n ~ " - ";
    const PL = function(x) { return gPl(vector(x, 0, 0), vector(1, 0, 0), vector(0, 1, 0)); };
    const P2 = function(arr) { var o = []; for (var q in arr) o = append(o, [yF + q[0], zS + q[1]]); return o; };
    const V3 = function(x, sh) { return vector(x, yF + sh[0], zS + sh[1]); };
    const inside = function(x, sh) { return qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), V3(x, sh) * meter))); };
    // ---- FRP bucket: pan, back, waterfall lip, side walls (hip + torso bolsters)
    const A = [0.14, 0];
    const B = [0.58, 0.062];
    const C = [0.615, -0.03];
    const D = [0.02, 0.84];
    const e = 0.006;
    const hw = 0.25;
    const sw = [A, [0.56, 0.059], [0.56, 0.19], [0.34, 0.21], [0.17, 0.47], [0.069, 0.50]];
    const shellQ = [gPrism(context, id + "pan", PL(xc - hw), P2(gSlab(gLerp(A, B, -0.03), gLerp(A, B, 1.02), e, -1)), 2 * hw),
                    gPrism(context, id + "bck", PL(xc - hw), P2(gSlab(gLerp(A, D, -0.015), gLerp(A, D, 0.83), e, 1)), 2 * hw),
                    gPrism(context, id + "tng", PL(xc - 0.13), P2(gSlab(gLerp(A, D, 0.80), D, e, 1)), 0.26),
                    gPrism(context, id + "lip", PL(xc - hw), P2(gSlab(B, C, e, 1)), 2 * hw),
                    gPrism(context, id + "swL", PL(xc - hw), P2(sw), e),
                    gPrism(context, id + "swR", PL(xc + hw - e), P2(sw), e)];
    opBoolean(context, id + "shU", { "tools" : qUnion(shellQ), "operationType" : BooleanOperationType.UNION });
    parts = append(parts, [inside(xc, gOff(A, B, 0.4, e / 2, -1)), nm ~ "FRP bucket shell, contoured (8 deg pan, 9 deg recline, hip and torso bolsters, headrest tongue)", "G"]);
    // ---- cushions: molded PU foam, marine-grade vinyl cover
    const cS = gPrism(context, id + "cuS", PL(xc - 0.215), P2(gSlab(gLerp(A, B, 0.05), gLerp(A, B, 0.93), 0.06, 1)), 0.43);
    parts = append(parts, [cS, nm ~ "Seat cushion 60 mm molded PU foam, marine vinyl", "P"]);
    const cB = gPrism(context, id + "cuB", PL(xc - 0.21), P2(gSlab(gLerp(A, D, 0.09), gLerp(A, D, 0.72), 0.05, -1)), 0.42);
    parts = append(parts, [cB, nm ~ "Back cushion 50 mm with lumbar, molded PU foam, marine vinyl", "P"]);
    const hA = gLerp(A, D, 0.76);
    const hB = gLerp(A, D, 0.99);
    const cH = [gPrism(context, id + "cuH", PL(xc - 0.085), P2(gSlab(hA, hB, 0.06, -1)), 0.17),
                gPrism(context, id + "cuWL", PL(xc - 0.115), P2(gSlab(hA, hB, 0.10, -1)), 0.03),
                gPrism(context, id + "cuWR", PL(xc + 0.085), P2(gSlab(hA, hB, 0.10, -1)), 0.03)];
    opBoolean(context, id + "cuHU", { "tools" : qUnion(cH), "operationType" : BooleanOperationType.UNION });
    parts = append(parts, [inside(xc, gOff(hA, hB, 0.5, 0.03, -1)), nm ~ "Headrest with head bolsters, molded PU foam, marine vinyl", "P"]);
    const sbP = [[0.18, 0.075], [0.54, 0.12], [0.54, 0.185], [0.34, 0.205], [0.18, 0.44], [0.115, 0.44]];
    parts = append(parts, [gPrism(context, id + "cuSL", PL(xc - hw + e), P2(sbP), 0.026), nm ~ "Side bolster pad L, PU foam, marine vinyl", "P"]);
    parts = append(parts, [gPrism(context, id + "cuSR", PL(xc + hw - e - 0.026), P2(sbP), 0.026), nm ~ "Side bolster pad R, PU foam, marine vinyl", "P"]);

    // ---- restraint: individual pivot above and behind the head
    const yp = (g.yB + yF) / 2;
    const zp = g.v1 + 0.055;
    const Pv = [yp - yF, zp - zS];
    const P1 = [0.16, 0.72];
    const P2p = [0.40, 0.46];
    const P3 = [0.45, 0.28];
    const xa = 0.16;
    const L01 = sqrt((P1[0] - Pv[0]) ^ 2 + (P1[1] - Pv[1]) ^ 2);
    const P0 = gLerp(Pv, P1, 0.03 / L01);
    const arm = gBentTube(context, id + "arm", [V3(xc - xa, P0), V3(xc - xa, P1), V3(xc - xa, P2p), V3(xc - xa, P3),
                                                V3(xc + xa, P3), V3(xc + xa, P2p), V3(xc + xa, P1), V3(xc + xa, P0)], g.K * g.rOd, g.rOd, g.rW);
    const armT = qUnion(evaluateQuery(context, arm));
    const sR = g.shaftR;
    var col = [armT];
    for (var sd in [-1, 1])
        col = append(col, gTubeX(context, id + ("col" ~ (sd + 1)), xc + sd * xa - 0.025, xc + sd * xa + 0.025, yp, zp, 0.035, sR + 0.0005));
    opBoolean(context, id + "armU", { "tools" : qUnion(col), "operationType" : BooleanOperationType.UNION });
    const weld = inside(xc - xa + (g.rOd - g.rW) / 2, gLerp(P1, P2p, 0.5));
    var moving = [weld];
    parts = append(parts, [weld, rn ~ "Over-shoulder restraint weldment, " ~ krF(g.rOd * 1000, 1) ~ " x " ~ krF(g.rW * 1000, 1) ~ " CHS + pivot collars (S355)", "S"]);
    // padding: shoulder yokes and lap bar (PU integral skin over the tube)
    var pads = [];
    for (var sd in [-1, 1])
    {
        const x = xc + sd * xa;
        const a = gLerp(Pv, P1, 0.85);
        const b = gLerp(P1, P2p, 0.5);
        fCylinder(context, id + ("pdA" ~ (sd + 1)), { "bottomCenter" : V3(x, a) * meter, "topCenter" : V3(x, gLerp(a, P1, 1.12)) * meter, "radius" : 0.05 * meter });
        fCylinder(context, id + ("pdB" ~ (sd + 1)), { "bottomCenter" : V3(x, gLerp(b, P1, 1.1)) * meter, "topCenter" : V3(x, b) * meter, "radius" : 0.05 * meter });
        opBoolean(context, id + ("pdU" ~ (sd + 1)), { "tools" : qUnion([qCreatedBy(id + ("pdA" ~ (sd + 1)), EntityType.BODY), qCreatedBy(id + ("pdB" ~ (sd + 1)), EntityType.BODY)]),
                    "operationType" : BooleanOperationType.UNION });
        pads = append(pads, [inside(x + 0.037, P1), "Shoulder yoke pad " ~ (sd < 0 ? "L" : "R") ~ ", PU integral skin", x + 0.037, P1, x, gLerp(a, P1, 0.5)]);
    }
    fCylinder(context, id + "pdL", { "bottomCenter" : V3(xc - 0.06, P3) * meter, "topCenter" : V3(xc + 0.06, P3) * meter, "radius" : 0.042 * meter });
    pads = append(pads, [qCreatedBy(id + "pdL", EntityType.BODY), "Lap bar pad with grab grips, PU integral skin", xc, [P3[0], P3[1] - 0.035], xc, P3]);
    for (var i = 0; i < size(pads); i += 1)
    {
        opBoolean(context, id + ("pdS" ~ i), { "tools" : weld, "targets" : pads[i][0], "operationType" : BooleanOperationType.SUBTRACTION, "keepTools" : true });
        // the tube is hollow: the pad core left inside its bore is removed
        const core = qContainsPoint(qAllModifiableSolidBodies(), V3(pads[i][4], pads[i][5]) * meter);
        if (size(evaluateQuery(context, core)) > 0)
            opDeleteBodies(context, id + ("pdK" ~ i), { "entities" : core });
        const pq = inside(pads[i][2], pads[i][3]);
        parts = append(parts, [pq, rn ~ pads[i][1], "P"]);
        moving = append(moving, pq);
    }
    // pivot shaft + two flanged bearings on the backbone top rail
    const xIn = xc - sgn * 0.298;      // inboard end (lock 1 lever, between the seats)
    const xOut = xc + sgn * 0.262;     // outboard end (lock 2 ratchet)
    const shaft = gTubeX(context, id + "shaft", min(xIn, xOut), max(xIn, xOut), yp, zp, sR, 0.6 * sR);
    parts = append(parts, [shaft, rn ~ "Pivot shaft dia " ~ krF(2 * sR * 1000, 0) ~ " x " ~ krF(0.4 * sR * 1000, 0) ~ " wall (hollow), 42CrMo4 QT, keyed to the collars", "K"]);
    moving = append(moving, shaft);
    for (var sd in [-1, 1])
    {
        const x = xc + sd * 0.21;
        const bq = gBox(context, id + ("brg" ~ (sd + 1)), vector(x - 0.022, yp - 0.035, g.v1), vector(x + 0.022, yp + 0.035, zp + 0.035));
        fCylinder(context, id + ("brgB" ~ (sd + 1)), { "bottomCenter" : vector(x - 0.03, yp, zp) * meter, "topCenter" : vector(x + 0.03, yp, zp) * meter, "radius" : (sR + 0.0005) * meter });
        opBoolean(context, id + ("brgS" ~ (sd + 1)), { "tools" : qCreatedBy(id + ("brgB" ~ (sd + 1)), EntityType.BODY), "targets" : bq, "operationType" : BooleanOperationType.SUBTRACTION });
        parts = append(parts, [bq, rn ~ "Pivot bearing " ~ (sd < 0 ? "L" : "R") ~ ", flanged block, sealed (bolted to the top rail)", "S"]);
    }
    // ---- lock 1 (primary): hydraulic lock cylinder between the seats, lever forward, cylinder hanging in front of the center post
    const xl = xIn + sgn * 0.008;
    const lev = gPrism(context, id + "lev", PL(xl - 0.006), [[yp - 0.03, zp - 0.03], [yp - 0.03, zp + 0.03], [yp + g.lever + 0.02, zp + 0.02], [yp + g.lever + 0.02, zp - 0.02]], 0.012);
    parts = append(parts, [lev, rn ~ "Lock lever " ~ krF(g.lever * 1000, 0) ~ " mm, 12 mm plate, keyed to the shaft", "K"]);
    moving = append(moving, lev);
    const yc = yp + g.lever;
    fCylinder(context, id + "rod", { "bottomCenter" : vector(xl, yc, zp - 0.13) * meter, "topCenter" : vector(xl, yc, zp - 0.005) * meter, "radius" : 0.008 * meter });
    parts = append(parts, [qCreatedBy(id + "rod", EntityType.BODY), rn ~ "Lock cylinder rod 16 mm, chrome, rod eye to lever", "H"]);
    fCylinder(context, id + "cyl", { "bottomCenter" : vector(xl, yc, zp - 0.36) * meter, "topCenter" : vector(xl, yc, zp - 0.13) * meter, "radius" : 0.025 * meter });
    parts = append(parts, [qCreatedBy(id + "cyl", EntityType.BODY), rn ~ "LOCK 1 Hydraulic lock cylinder 40/16, closed circuit, normally closed poppet valve (spring closed = locked), 250 bar", "H"]);
    const cb = gBox(context, id + "cbr", vector(xl - 0.02, yF - 0.002, zp - 0.372), vector(xl + 0.02, yc + 0.03, zp - 0.36));
    parts = append(parts, [cb, rn ~ "Lock cylinder base clevis plate 12 mm, welded to the backbone center post", "S"]);
    // ---- lock 2 (redundant, diverse): ratchet sector at the outboard end (teeth forward / up) + two spring-applied pawls
    const xr = xOut - sgn * 0.006;
    var sec = [[yp, zp]];
    const nT = 10;
    for (var i = 0; i <= nT; i += 1)
    {
        const a1 = (40 + i * 80 / nT) * degree;     // teeth arc 40..120 deg from up toward forward: clears the shell when open
        const rr = (i % 2 == 0) ? g.ratR : g.ratR - 0.008;
        sec = append(sec, [yp + rr * sin(a1), zp + rr * cos(a1)]);
    }
    const sector = gPrism(context, id + "rat", PL(xr - g.ratT / 2), sec, g.ratT);
    parts = append(parts, [sector, rn ~ "LOCK 2 Ratchet sector " ~ krF(g.ratT * 1000, 0) ~ " mm, 42CrMo4 QT, induction hardened teeth", "K"]);
    moving = append(moving, sector);
    const xb = xr + sgn * (g.ratT / 2 + 0.004);
    const bracket = gPrism(context, id + "pbr", PL(xb - 0.004), [[yp + 0.04, g.v1], [yp + g.ratR + 0.05, g.v1], [yp + g.ratR + 0.05, zp + g.ratR + 0.03], [yp + 0.04, zp + g.ratR + 0.03]], 0.008);
    parts = append(parts, [bracket, rn ~ "Pawl and sensor bracket, welded to the top rail", "S"]);
    for (var k = 0; k < 2; k += 1)
    {
        const ang = [62, 102][k] * degree;
        const c0 = [yp + (g.ratR + 0.006) * sin(ang), zp + (g.ratR + 0.006) * cos(ang)];
        const t0 = [cos(ang), -sin(ang)];     // tangent along the arc
        const r0 = [sin(ang), cos(ang)];      // radial out
        const pw = [[c0[0] - t0[0] * 0.02 - r0[0] * 0.006, c0[1] - t0[1] * 0.02 - r0[1] * 0.006], [c0[0] + t0[0] * 0.02 - r0[0] * 0.006, c0[1] + t0[1] * 0.02 - r0[1] * 0.006],
                    [c0[0] + t0[0] * 0.02 + r0[0] * 0.012, c0[1] + t0[1] * 0.02 + r0[1] * 0.012], [c0[0] - t0[0] * 0.02 + r0[0] * 0.012, c0[1] - t0[1] * 0.02 + r0[1] * 0.012]];
        parts = append(parts, [gPrism(context, id + ("paw" ~ k), PL(xr - g.ratT / 2), pw, g.ratT), rn ~ "LOCK 2 Pawl " ~ (k == 0 ? "A" : "B") ~ ", spring applied, independent (each holds the full load)", "K"]);
        const sp = [c0[0] + r0[0] * 0.03, c0[1] + r0[1] * 0.03];
        fCylinder(context, id + ("sol" ~ k), { "bottomCenter" : vector(xb + sgn * 0.004, sp[0], sp[1]) * meter, "topCenter" : vector(xb + sgn * 0.034, sp[0], sp[1]) * meter, "radius" : 0.0125 * meter });
        parts = append(parts, [qCreatedBy(id + ("sol" ~ k), EntityType.BODY), rn ~ "Pawl " ~ (k == 0 ? "A" : "B") ~ " release solenoid, energize-to-release (24 V from the station only)", "E"]);
    }
    // ---- monitoring: two M18 inductive sensors, 2-channel to the safety PLC
    const sens = [[[yp + 0.05, zp + 0.025], "Sensor B" ~ g.n ~ ".1 restraint closed (M18 inductive on the sector)"],
                  [[yp + (g.ratR + 0.04) * sin(82 * degree), zp + (g.ratR + 0.04) * cos(82 * degree)], "Sensor B" ~ g.n ~ ".2 pawls engaged (M18 inductive)"]];
    for (var k = 0; k < 2; k += 1)
    {
        const p = sens[k][0];
        fCylinder(context, id + ("sen" ~ k), { "bottomCenter" : vector(xb + sgn * 0.004, p[0], p[1]) * meter, "topCenter" : vector(xb + sgn * 0.034, p[0], p[1]) * meter, "radius" : 0.009 * meter });
        parts = append(parts, [qCreatedBy(id + ("sen" ~ k), EntityType.BODY), rn ~ sens[k][1] ~ ", PL e / SIL 3 two-channel", "E"]);
    }
    // ---- secondary restraint: crotch strap from the seat front to the lap bar, buckle
    const ba = [0.535, 0.075];
    const bb2 = [P3[0], P3[1] - 0.045];
    parts = append(parts, [gPrism(context, id + "blt", PL(xc - 0.025), P2(gSlab(ba, bb2, 0.004, 1)), 0.05), rn ~ "Secondary crotch belt 50 mm webbing (EN 12195 class), seat anchor to lap bar", "B"]);
    const bm = gLerp(ba, bb2, 0.45);
    parts = append(parts, [gBox(context, id + "bkl", V3(xc - 0.03, [bm[0] - 0.012, bm[1] - 0.035]), V3(xc + 0.03, [bm[0] + 0.012, bm[1] + 0.035])), rn ~ "Secondary belt buckle, key release (operator only)", "E"]);
    // ---- open position (loading): rotate the restraint, shaft, lever and sector about the pivot axis
    if (g.open > 0)
        opTransform(context, id + "open", { "bodies" : qUnion(moving), "transform" : rotationAround(line(vector(xc, yp, zp) * meter, vector(1, 0, 0)), g.open * degree) });
    return parts;
}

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
            annotation { "Name" : "E-stop load factor (g, STOP 1 controlled ride stop - verify with KUKA brake data)" }
            isReal(definition.nEs, { (unitless) : [1, 2.0, 8] } as RealBoundSpec);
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
            isLength(definition.bb, { (meter) : [0.05, 0.10, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS depth" }
            isLength(definition.bd, { (meter) : [0.04, 0.06, 0.3] } as LengthBoundSpec);
            annotation { "Name" : "Backbone RHS wall" }
            isLength(definition.bt, { (meter) : [0.003, 0.005, 0.02] } as LengthBoundSpec);
            annotation { "Name" : "Platform SHS size" }
            isLength(definition.pb, { (meter) : [0.04, 0.06, 0.2] } as LengthBoundSpec);
            annotation { "Name" : "Platform SHS wall" }
            isLength(definition.pt, { (meter) : [0.003, 0.004, 0.016] } as LengthBoundSpec);
            annotation { "Name" : "Seat platform depth" }
            isLength(definition.platDepth, { (meter) : [0.4, 0.55, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Adapter plate thickness" }
            isLength(definition.tA, { (meter) : [0.02, 0.04, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Hub plate thickness" }
            isLength(definition.tH, { (meter) : [0.01, 0.02, 0.05] } as LengthBoundSpec);
            annotation { "Name" : "Gusset thickness" }
            isLength(definition.tg, { (meter) : [0.006, 0.010, 0.03] } as LengthBoundSpec);
            annotation { "Name" : "Hub-to-backbone fillet weld throat" }
            isLength(definition.weldA, { (meter) : [0.003, 0.008, 0.02] } as LengthBoundSpec);
            annotation { "Name" : "Footrest CHS OD" }
            isLength(definition.footOd, { (meter) : [0.02, 0.0483, 0.1] } as LengthBoundSpec);
            annotation { "Name" : "Restraint CHS OD" }
            isLength(definition.restOd, { (meter) : [0.02, 0.0483, 0.1] } as LengthBoundSpec);
            annotation { "Name" : "Restraint CHS wall" }
            isLength(definition.restWall, { (meter) : [0.002, 0.004, 0.01] } as LengthBoundSpec);
            annotation { "Name" : "Footrest top below seat pan (rider fit: P95 feet reach)" }
            isLength(definition.footDrop, { (meter) : [0.15, 0.30, 0.6] } as LengthBoundSpec);
            annotation { "Name" : "Bend radius (x OD)" }
            isReal(definition.bendK, { (unitless) : [1.5, 3, 6] } as RealBoundSpec);
        }
        annotation { "Group Name" : "Theme shell (FRP)" }
        {
            annotation { "Name" : "Theme color" }
            definition.theme is GondolaTheme;
            annotation { "Name" : "Capsule radius" }
            isLength(definition.shellR, { (meter) : [0.7, 0.95, 1.5] } as LengthBoundSpec);
            annotation { "Name" : "Nose length" }
            isLength(definition.noseL, { (meter) : [0.1, 0.35, 1.5] } as LengthBoundSpec);
            annotation { "Name" : "Nose tip radius" }
            isLength(definition.noseTip, { (meter) : [0.05, 0.35, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Shell thickness" }
            isLength(definition.shellT, { (meter) : [0.002, 0.003, 0.012] } as LengthBoundSpec);
            annotation { "Name" : "Cockpit sill above seat pan" }
            isLength(definition.sill, { (meter) : [0.05, 0.18, 0.5] } as LengthBoundSpec);
            annotation { "Name" : "Fins" }
            definition.fins is boolean;
            annotation { "Name" : "Fin span" }
            isLength(definition.finSpan, { (meter) : [0.1, 0.35, 0.8] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Seat stations" }
        {
            annotation { "Name" : "Seat stations from the RC-330 detail Part Studio", "Default" : true }
            definition.seatDetail is boolean;
            if (definition.seatDetail)
            {
                annotation { "Name" : "Seat stations mass, all (kg, synced)" }
                isReal(definition.stationMass, { (unitless) : [0, 73.5, 500] } as RealBoundSpec);
                annotation { "Name" : "Seat stations CG X (synced)" }
                isLength(definition.stationCgX, { (meter) : [-2, 0, 2] } as LengthBoundSpec);
                annotation { "Name" : "Seat stations CG Y (synced)" }
                isLength(definition.stationCgY, { (meter) : [-2, 0.25, 2] } as LengthBoundSpec);
                annotation { "Name" : "Seat stations CG Z (synced)" }
                isLength(definition.stationCgZ, { (meter) : [-2, 0.25, 2] } as LengthBoundSpec);
            }
        }
        annotation { "Group Name" : "Restraint locking (simplified stations only)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Restraint open angle (0 = closed and locked)" }
            isAngle(definition.restOpen, { (degree) : [0, 0, 70] } as AngleBoundSpec);
            annotation { "Name" : "Lock 1 hydraulic cylinder bore" }
            isLength(definition.lockBore, { (meter) : [0.02, 0.04, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Lock 1 lever arm" }
            isLength(definition.lockLever, { (meter) : [0.05, 0.10, 0.2] } as LengthBoundSpec);
            annotation { "Name" : "Lock 1 rated holding pressure (bar)" }
            isReal(definition.lockPmax, { (unitless) : [50, 250, 400] } as RealBoundSpec);
            annotation { "Name" : "Lock 2 ratchet tooth radius" }
            isLength(definition.ratR, { (meter) : [0.05, 0.09, 0.15] } as LengthBoundSpec);
            annotation { "Name" : "Lock 2 ratchet / pawl thickness" }
            isLength(definition.ratT, { (meter) : [0.006, 0.012, 0.03] } as LengthBoundSpec);
            annotation { "Name" : "Pivot shaft diameter" }
            isLength(definition.shaftDia, { (meter) : [0.025, 0.04, 0.08] } as LengthBoundSpec);
            annotation { "Name" : "Alloy steel yield, 42CrMo4 QT (MPa)" }
            isReal(definition.alloyFy, { (unitless) : [300, 650, 1100] } as RealBoundSpec);
        }
        annotation { "Group Name" : "Design intent (prompt history)", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Summary", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptSummary is string;
            annotation { "Name" : "v1 (2026-10-08)", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptV1 is string;
            annotation { "Name" : "v2 (2026-10-09)", "UIHint" : ["READ_ONLY"], "Default" : "" }
            definition.promptV2 is string;
        }
    }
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
        // layout (m): flange face y = 0, flange axis z = 0
        const yB = tA + tH;                 // backbone back face
        const yF = yB + bd;                 // backbone front face = seat back
        const zS = -definition.flangeAboveSeat / meter;   // seat pan top
        const panT = 0.012;                 // FRP seat shell thickness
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
        // adapter plate + hub plate
        const adR = 0.18;                  // adapter flange: robot side ISO 9409-1-200, gondola side 8 x M16 on PCD 340
        fCylinder(context, id + "adapter", { "bottomCenter" : vector(0, 0, 0) * meter, "topCenter" : vector(0, tA, 0) * meter, "radius" : adR * meter });
        var tools = [];
        for (var i = 0; i < 12; i += 1)
        {
            const a = (15 + 30 * i) * degree;
            const r = i == 11 ? 0.006 : 0.00675;     // 11 x 13.5 clearance holes + 12 H7 locating pin hole at Xm
            const c = vector(0.1 * cos(a), 0, 0.1 * sin(a));
            fCylinder(context, id + ("h" ~ i), { "bottomCenter" : (c - vector(0, 0.01, 0)) * meter, "topCenter" : (c + vector(0, tA + 0.01, 0)) * meter, "radius" : r * meter });
            tools = append(tools, qCreatedBy(id + ("h" ~ i), EntityType.BODY));
            if (i < 11)
            {
                // counterbore for the ISO 4762 M12 head (dia 20 x 13) on the tool side
                fCylinder(context, id + ("cb" ~ i), { "bottomCenter" : (c + vector(0, tA - 0.013, 0)) * meter, "topCenter" : (c + vector(0, tA + 0.01, 0)) * meter, "radius" : 0.010 * meter });
                tools = append(tools, qCreatedBy(id + ("cb" ~ i), EntityType.BODY));
            }
        }
        for (var i = 0; i < 8; i += 1)
        {
            const a = (22.5 + 45 * i) * degree;
            const c = vector(0.17 * cos(a), 0, 0.17 * sin(a));
            fCylinder(context, id + ("m16" ~ i), { "bottomCenter" : (c + vector(0, 0.004, 0)) * meter, "topCenter" : (c + vector(0, tA + 0.01, 0)) * meter, "radius" : 0.007 * meter });
            tools = append(tools, qCreatedBy(id + ("m16" ~ i), EntityType.BODY));
        }
        fCylinder(context, id + "adBore", { "bottomCenter" : vector(0, -0.01, 0) * meter, "topCenter" : vector(0, tA + 0.01, 0) * meter, "radius" : 0.0625 * meter });
        tools = append(tools, qCreatedBy(id + "adBore", EntityType.BODY));
        opBoolean(context, id + "adHoles", { "tools" : qUnion(tools), "targets" : qCreatedBy(id + "adapter", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        const qAdapter = qCreatedBy(id + "adapter", EntityType.BODY);
        parts = append(parts, [qAdapter, "Gondola - Adapter flange ISO 9409-1-200-11-M12 / 8 x M16", "S"]);
        const hubH = 0.17;
        const qHub = gBox(context, id + "hub", vector(-hubH, tA, -hubH), vector(hubH, yB, hubH));
        var htools = [];
        fCylinder(context, id + "hubBore", { "bottomCenter" : vector(0, tA - 0.01, 0) * meter, "topCenter" : vector(0, yB + 0.01, 0) * meter, "radius" : 0.125 * meter });
        htools = append(htools, qCreatedBy(id + "hubBore", EntityType.BODY));
        for (var i = 0; i < 8; i += 1)
        {
            const a = (22.5 + 45 * i) * degree;
            const c = vector(0.17 * cos(a), 0, 0.17 * sin(a));
            fCylinder(context, id + ("hh" ~ i), { "bottomCenter" : (c + vector(0, tA - 0.01, 0)) * meter, "topCenter" : (c + vector(0, yB + 0.01, 0)) * meter, "radius" : 0.009 * meter });
            htools = append(htools, qCreatedBy(id + ("hh" ~ i), EntityType.BODY));
        }
        opBoolean(context, id + "hubHoles", { "tools" : qUnion(htools), "targets" : qHub, "operationType" : BooleanOperationType.SUBTRACTION });
        parts = append(parts, [qHub, "Gondola - Hub plate 340 x 340 (8 x M16 to adapter)", "S"]);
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
        // seat platform in the XY plane (normal +Z, v = +Y), from the backbone front face forward
        const plP = gPl(vector(0, 0, v0), vector(0, 0, 1), vector(1, 0, 0));
        const pf = gFrame(context, id + "pl", plP, u0, yF, u1, yF + Dp, pb, pt, pb);
        const pfN = ["back rail", "right rail", "front rail", "left rail"];
        for (var i = 0; i < 4; i += 1)
            parts = append(parts, [pf[i], "Gondola - Seat platform " ~ pfN[i] ~ " SHS", "S"]);
        if (nS == 2)
            parts = append(parts, [gMember(context, id + "plC", plP, [-pb / 2, yF + pb], [0, 1], [1, 0], Dp - 2 * pb, pb, pt, pb, false), "Gondola - Seat platform center rail SHS", "S"]);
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
        var seatX = [];
        for (var i = 0; i < nS; i += 1)
            seatX = append(seatX, (i - (nS - 1) / 2) * pitch);
        // bent-tube footrest and over-shoulder restraints
        const fOd = definition.footOd / meter;
        const rOd = definition.restOd / meter;
        const K = definition.bendK;
        const xs = max(0.2, nS * pitch / 2 - 0.2);
        const yFr = yF + Dp - pb / 2;
        const zFoot = zS - definition.footDrop / meter;
        parts = append(parts, [gBentTube(context, id + "foot", [vector(-xs, yFr, v0), vector(-xs, yFr, v0 - 0.10), vector(-xs, yFr + 0.30, zFoot),
                            vector(xs, yFr + 0.30, zFoot), vector(xs, yFr, v0 - 0.10), vector(xs, yFr, v0)], K * fOd, fOd, 0.0032), "Gondola - Footrest bent CHS", "S"]);
        // seat stations: contoured seats + cushions + individually locked over-shoulder restraints (simplified; the
        // manufacturable stations live in the RC-330 seat-station Part Studio when seatDetail is on)
        for (var i = 0; i < (definition.seatDetail ? 0 : nS); i += 1)
        {
            const sg = (nS == 1 || seatX[i] > 0) ? 1 : -1;
            parts = concatenateArrays([parts, gSeatStation(context, id + ("st" ~ i), { "xc" : seatX[i], "sgn" : sg, "n" : i + 1, "yF" : yF, "yB" : yB, "zS" : zS, "v1" : v1,
                                "K" : K, "rOd" : rOd, "rW" : definition.restWall / meter, "open" : definition.restOpen / degree, "lever" : definition.lockLever / meter,
                                "ratR" : definition.ratR / meter, "ratT" : definition.ratT / meter, "shaftR" : definition.shaftDia / meter / 2, "xPost" : sg * (W / 2 - bb) })]);
        }
        // FRP cover over the lock cylinders between the seats (open to the backbone; keeps hands and clothing out)
        if (!definition.seatDetail)
        {
            const zpv0 = v1 + 0.055;
            const xc0 = nS == 2 ? 0 : seatX[0] - 0.29;
            const hwc = nS == 2 ? 0.075 : 0.045;
            const yc1 = (yB + yF) / 2 + definition.lockLever / meter + 0.06;
            const co = gBox(context, id + "lcO", vector(xc0 - hwc, yF, zpv0 - 0.40), vector(xc0 + hwc, yc1, zpv0 + 0.06));
            const ci = gBox(context, id + "lcI", vector(xc0 - hwc + 0.003, yF - 0.01, zpv0 - 0.397), vector(xc0 + hwc - 0.003, yc1 - 0.003, zpv0 + 0.057));
            opBoolean(context, id + "lcS", { "tools" : ci, "targets" : co, "operationType" : BooleanOperationType.SUBTRACTION });
            parts = append(parts, [co, "Gondola - Seat lock housing cover (FRP), between the seats", "G"]);
        }
        // themed capsule shell (FRP): revolved about the flange axis, aft wall clears the robot flange
        const ya = 0.002;
        const yN = yF + Dp + 0.35;
        const yT = yN + definition.noseL / meter;
        const rT = min(definition.noseTip / meter, Rs * 0.9);
        const yCh = 0.05;                   // aft chamfer length
        const prof = [[ya, 0], [ya, 0.85 * Rs], [ya + yCh, Rs], [yN, Rs], [yT, rT], [yT, 0]];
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
                fq = append(fq, gPrism(context, id + ("fin" ~ k), plF, [[ya + 0.10, Rs - ts / 2], [ya + 0.60, Rs - ts / 2], [ya + 0.35, Rs + fs], [ya + 0.10, Rs + fs]], 0.004));
            }
            opBoolean(context, id + "finU", { "tools" : qUnion(append(fq, qShell)), "operationType" : BooleanOperationType.UNION });
        }
        parts = append(parts, [qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), vector(0, (ya + 0.10 + yN) / 2, -(Rs - ts / 2)) * meter))),
                    "Gondola - Capsule shell (FRP, themed)", "F"]);
        // materials, names, appearance; mass properties
        const matS = material("S355J2 structural steel", 7850 * kilogram / meter ^ 3);
        const matF = material("GRP / FRP laminate", 1850 * kilogram / meter ^ 3);
        var mTot = 0;
        var mSteel = 0;
        var mFrp = 0;
        var mom = vector(0, 0, 0);
        var names = [];
        // kind: S steel S355, K alloy steel 42CrMo4, F FRP shell, G FRP seat, P PU foam + vinyl, H hydraulic, E electrical, B belt webbing
        const KIND = { "S" : [7850, matS, color(0.55, 0.57, 0.6)], "K" : [7850, material("42CrMo4 QT alloy steel", 7850 * kilogram / meter ^ 3), color(0.32, 0.33, 0.35)],
                       "F" : [1850, matF, gThemeColor(definition.theme)], "G" : [1850, matF, color(0.15, 0.15, 0.17)],
                       "P" : [120, material("PU foam 60 kg/m3 + marine vinyl", 120 * kilogram / meter ^ 3), color(0.09, 0.10, 0.13)],
                       "H" : [3500, material("Hydraulic cylinder (steel, oil filled, effective)", 3500 * kilogram / meter ^ 3), color(0.78, 0.79, 0.80)],
                       "E" : [2500, material("Sensor / solenoid (effective)", 2500 * kilogram / meter ^ 3), color(0.12, 0.12, 0.12)],
                       "B" : [1100, material("Polyester webbing", 1100 * kilogram / meter ^ 3), color(0.05, 0.05, 0.06)] };
        var mSeats = 0;
        var empty = [];
        var partMass = [];
        for (var p in parts)
        {
            if (size(evaluateQuery(context, p[0])) == 0)
            {
                empty = append(empty, p[1]);
                continue;
            }
            const kd = KIND[p[2]];
            const isS = p[2] == "S" || p[2] == "K" || p[2] == "H";
            const rho = kd[0];
            var ok = false;
            try silent
            {
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.NAME, "value" : p[1] });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.MATERIAL, "value" : kd[1] });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.APPEARANCE, "value" : kd[2] });
                ok = true;
            }
            if (!ok)
                reportFeatureWarning(context, id, "Could not name or color " ~ p[1] ~ ". Geometry unaffected.");
            const v = evVolume(context, { "entities" : p[0] }) / meter ^ 3;
            const c = evApproximateCentroid(context, { "entities" : p[0] }) / meter;
            mTot += v * rho;
            mom += c * v * rho;
            partMass = append(partMass, [p[1], v * rho, size(evaluateQuery(context, p[0]))]);
            const tk = splitByRegexp(p[1], " - ");
            if (size(tk) > 1 && isIn(tk[1], ["Seat 1", "Seat 2", "Restraint 1", "Restraint 2"]))
                mSeats += v * rho;
            if (isS)
                mSteel += v * rho;
            else
                mFrp += v * rho;
            names = append(names, p[1]);
        }
        if (size(empty) > 0)
            throw regenError("Gondola parts not found (geometry lookup failed): " ~ toString(empty));
        if (definition.seatDetail)
        {
            mTot += definition.stationMass;
            mom += vector(definition.stationCgX / meter, definition.stationCgY / meter, definition.stationCgZ / meter) * definition.stationMass;
            mSeats = definition.stationMass;
        }
        const mStruct = mTot;
        for (var xc in seatX)
        {
            mTot += definition.riderMass;
            mom += vector(xc, yF + panT + definition.riderCgFwd / meter, zS + definition.riderCgUp / meter) * definition.riderMass;
        }
        const cg = mom / mTot;
        const Lz = cg[1];
        const Lxy = sqrt(cg[0] ^ 2 + cg[2] ^ 2);
        const r = sqrt(Lz ^ 2 + Lxy ^ 2);
        // flange loads: resultant load factor n in the worst direction
        const lo = [mTot * G0 * definition.nOp, mTot * G0 * definition.nOp, mTot * G0 * definition.nOp * r, mTot * G0 * definition.nOp * Lxy];
        const le = [mTot * G0 * definition.nEs, mTot * G0 * definition.nEs, mTot * G0 * definition.nEs * r, mTot * G0 * definition.nEs * Lxy];
        const lzA = gPayloadLzAllow(mTot, Lxy);
        // flange screws 11 x M12 12.9 on PCD 200 (EN 1993-1-8 Ft,Rd = 0.9 fub As / 1.25)
        const boltT = 4 * le[2] / (11 * 0.2) + le[0] / 11;
        const boltR = 0.9 * 1200 * 84.3 / 1.25;     // N (fub 1200 MPa x As 84.3 mm2)
        // gondola-to-adapter joint 8 x M16 8.8 on PCD 340 (EN 1993-1-8 Ft,Rd)
        const m16T = 4 * le[2] / (8 * 0.34) + le[0] / 8;
        const m16R = 0.9 * 800 * 157 / 1.25;
        // hub plate to backbone fillet weld (perimeter of the 400 square, throat a)
        const aw = definition.weldA / meter;
        const Zw = 4 / 3 * aw * (2 * hubH) ^ 2;   // thin square weld ring, side 2 x hubH (conservative: welded where the frame lands)
        const tauW = le[2] / Zw + le[0] / (4 * 2 * hubH * aw);
        const fvw = 470e6 / (sqrt(3) * 0.9 * 1.25);
        // members
        const fyA = 355e6 / definition.sf;
        const P = nS * definition.riderMass * G0 * definition.nEs * definition.impact;
        const railM = P / 2 * (panT + definition.riderCgFwd / meter);
        const sRail = railM / gZrhs(pb, pb, pt);
        const crossM = (mTot / 2) * G0 * definition.nEs * definition.impact * (nS == 2 ? pitch / 2 : W / 4);
        const sCross = crossM / gZrhs(bd, bb, bt);
        // clearance to the shell inner surface (frame corners, footrest)
        const rIn = Rs - ts;
        const dFrame = max(sqrt(u1 ^ 2 + v1 ^ 2), sqrt(u1 ^ 2 + v0 ^ 2));
        const dFoot = sqrt((xs + fOd / 2) ^ 2 + (zFoot - fOd / 2) ^ 2);
        // aft chamfer: the shell narrows toward the flange - check the backbone's rear corners there too
        const rAft = 0.85 * Rs + 0.15 * Rs * min(1, (yB - ya) / yCh) - ts / cos(atan2(0.15 * Rs, yCh));
        const clr = min(rIn - max(dFrame, dFoot), rAft - dFrame);
        // restraint locking: inverted rider at E-stop x impact, whole load taken at the lap bar (conservative lever);
        // EACH lock alone must hold it (redundancy), so lock 1 and lock 2 are checked independently
        const ypv = (yB + yF) / 2;
        const zpv = v1 + 0.055;
        const Lr = sqrt((yF + 0.45 - ypv) ^ 2 + (zS + 0.28 - zpv) ^ 2);
        const Tr = definition.riderMass * G0 * definition.nEs * definition.impact * Lr;
        const pCyl = Tr / (definition.lockLever / meter) / (PI / 4 * (definition.lockBore / meter) ^ 2) / 1e5;
        const fyK = definition.alloyFy * 1e6 / definition.sf;
        const tauTooth = Tr / (definition.ratR / meter) / ((definition.ratT / meter) * (definition.ratR / meter) * 16 * degree / radian / 2);
        const dS = definition.shaftDia / meter;
        const tauShaft = 16 * Tr * dS / (PI * (dS ^ 4 - (0.6 * dS) ^ 4));
        const Dr = rOd;
        const dr = rOd - 2 * definition.restWall / meter;
        const sArm = (Tr / 2) / (PI * (Dr ^ 4 - dr ^ 4) / (32 * Dr));
        var gates = [
                ["Payload mass (KUKA rated 600 kg)", mTot, 600, "kg", mTot <= 600 ? "PASS" : "FAIL"],
                ["Payload diagram Lz at Lxy " ~ krF(Lxy * 1000, 0) ~ " mm", Lz * 1000, lzA * 1000, "mm", (lzA > 0 && Lz <= lzA) ? "PASS" : "FAIL"],
                ["Flange Fa, operation / E-stop", lo[0] / 1000, KR_FLANGE_OP[0] / 1000, "kN", le[0] > KR_FLANGE_ES[0] ? "FAIL" : (lo[0] > KR_FLANGE_OP[0] ? "WARN" : "PASS")],
                ["Flange Fr, operation / E-stop", lo[1] / 1000, KR_FLANGE_OP[1] / 1000, "kN", le[1] > KR_FLANGE_ES[1] ? "FAIL" : (lo[1] > KR_FLANGE_OP[1] ? "WARN" : "PASS")],
                ["Flange Mk tilting, operation / E-stop", lo[2] / 1000, KR_FLANGE_OP[2] / 1000, "kN.m", le[2] > KR_FLANGE_ES[2] ? "FAIL" : (lo[2] > KR_FLANGE_OP[2] ? "WARN" : "PASS")],
                ["Flange Mg torsion, operation / E-stop", lo[3] / 1000, KR_FLANGE_OP[3] / 1000, "kN.m", le[3] > KR_FLANGE_ES[3] ? "FAIL" : (lo[3] > KR_FLANGE_OP[3] ? "WARN" : "PASS")],
                ["Flange screw tension, 11 x M12 12.9 (E-stop)", boltT / 1000, boltR / 1000, "kN", boltT <= boltR ? "PASS" : "FAIL"],
                ["Gondola-to-adapter bolts, 8 x M16 8.8 (E-stop)", m16T / 1000, m16R / 1000, "kN", m16T <= m16R ? "PASS" : "FAIL"],
                ["Hub-to-backbone fillet weld a" ~ krF(aw * 1000, 0) ~ " (E-stop)", tauW / 1e6, fvw / 1e6, "MPa", tauW <= fvw ? "PASS" : "FAIL"],
                ["Platform rail bending (E-stop x impact)", sRail / 1e6, fyA / 1e6, "MPa", sRail <= fyA ? "PASS" : "FAIL"],
                ["Backbone cross member bending (E-stop x impact)", sCross / 1e6, fyA / 1e6, "MPa", sCross <= fyA ? "PASS" : "FAIL"],
                ["Shell clearance to frame / footrest", clr * 1000, 15, "mm", clr * 1000 >= 15 ? "PASS" : "FAIL"]];
        if (!definition.seatDetail)
            gates = concatenateArrays([gates, [
                ["Restraint lock 1 hydraulic holding pressure (E-stop x impact, inverted)", pCyl, definition.lockPmax, "bar", pCyl <= definition.lockPmax ? "PASS" : "FAIL"],
                ["Restraint lock 2 ratchet tooth shear, ONE pawl alone", tauTooth / 1e6, 0.577 * fyK / 1e6, "MPa", tauTooth <= 0.577 * fyK ? "PASS" : "FAIL"],
                ["Restraint pivot shaft torsion", tauShaft / 1e6, 0.577 * fyK / 1e6, "MPa", tauShaft <= 0.577 * fyK ? "PASS" : "FAIL"],
                ["Restraint arm bending at the collar (2 arms)", sArm / 1e6, fyA / 1e6, "MPa", sArm <= fyA ? "PASS" : "FAIL"]]]);
        var nFail = 0;
        for (var g in gates)
        {
            if (g[4] == "FAIL")
            {
                nFail += 1;
                reportFeatureWarning(context, id, "Gondola gate FAILED: " ~ g[0] ~ " = " ~ krF(g[1], 2) ~ " " ~ g[3] ~ " (limit " ~ krF(g[2], 2) ~ ").");
            }
        }
        // EE_MOUNT: Z along the flange axis into the gondola, X down (matches KUKA TOOL_FLANGE)
        opMateConnector(context, id + "mcEE", { "coordSystem" : coordSystem(vector(0, 0, 0) * meter, vector(0, 0, -1), vector(0, 1, 0)), "owner" : qAdapter });
        setProperty(context, { "entities" : qCreatedBy(id + "mcEE", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "EE_MOUNT" });
        setVariable(context, "gondola", { "mass" : mTot, "structureMass" : mStruct, "seatMass" : mSeats, "partMass" : partMass, "restraintTorque" : Tr, "steelMass" : mSteel, "frpMass" : mFrp, "riders" : nS,
                        "cg" : cg, "Lz" : Lz, "Lxy" : Lxy, "loadsOp" : lo, "loadsEs" : le, "gates" : gates, "fails" : nFail, "parts" : names });
        if (nFail == 0)
            reportFeatureInfo(context, id, "Gondola " ~ krF(mTot, 0) ~ " kg incl. " ~ nS ~ " riders (structure " ~ krF(mStruct, 0) ~ " kg), CG Lz " ~ krF(Lz * 1000, 0) ~ " mm, Lxy " ~ krF(Lxy * 1000, 0) ~ " mm - all gates pass.");
    }, {
        "seats" : 2, "pitch" : 0.66 * meter, "riderMass" : 136.078, "riderCgFwd" : 0.20 * meter, "riderCgUp" : 0.25 * meter,
        "nOp" : 1.7, "nEs" : 2.0, "impact" : 1.2, "sf" : 1.33,
        "flangeAboveSeat" : 0.30 * meter, "backboneTop" : 0.80 * meter, "bb" : 0.10 * meter, "bd" : 0.06 * meter, "bt" : 0.004 * meter,
        "pb" : 0.05 * meter, "pt" : 0.004 * meter, "platDepth" : 0.55 * meter, "tA" : 0.03 * meter, "tH" : 0.016 * meter, "tg" : 0.010 * meter,
        "weldA" : 0.008 * meter, "footOd" : 0.0424 * meter, "footDrop" : 0.30 * meter, "restOd" : 0.0483 * meter, "restWall" : 0.004 * meter, "bendK" : 3,
        "seatDetail" : true, "stationMass" : 73.5, "stationCgX" : 0 * meter, "stationCgY" : 0.25 * meter, "stationCgZ" : 0.25 * meter,
        "restOpen" : 0 * degree, "lockBore" : 0.04 * meter, "lockLever" : 0.10 * meter, "lockPmax" : 250, "ratR" : 0.09 * meter, "ratT" : 0.012 * meter,
        "shaftDia" : 0.04 * meter, "alloyFy" : 650,
        "theme" : GondolaTheme.RED, "shellR" : 0.95 * meter, "noseL" : 0.35 * meter, "noseTip" : 0.35 * meter, "shellT" : 0.0025 * meter,
        "sill" : 0.18 * meter, "fins" : true, "finSpan" : 0.35 * meter,
        "promptSummary" : "Structurally sound fabricated ride gondola on the real KUKA flange: welded mitered RHS + bent tube, ISO 9409 adapter, simple themed rocket/space-capsule shell, gated against KUKA payload diagram and flange loads.",
        "promptV1" : "The ride needs to be structurally sound, welded frames with trimmed corners or bent tube, fabricated construction; the rider shell can be a simple representation; rides are heavily themed (rocket / space capsule).",
        "promptV2" : "Greatly improve the seats (best comfort options); the shoulder bars need a latching mechanism - ensure they lock so a person cannot fall out."
    });


/* =====================================================================================================
 * ridePedestal : fabricated S355 robot pedestal for the KUKA KR 600 R2830 F (machine frame mounting, Spez p100-101).
 *   Base plate with anchor pattern, CHS column, top plate with the KUKA pattern (8 x M24 tapped on (+-110,+-480) and
 *   (+-480,+-110), 2 x pin 20 H7 at (0,+-485), center bore 420), 8 radial top gussets and 8 base gussets.
 *   Gates against KUKA foundation loads (Spez Fig. 4-8, max: Mk 84.5 kN.m, Mr 45.5 kN.m, Fv 40.5 kN, Fh 23.5 kN;
 *   normal: 58.9 / 18.5 / 37.0 / 15.9) plus the gondola's share is already inside KUKA's values (rated payload).
 *   Publishes variable "pedestal". ROBOT_SEAT connector on the top face (X = robot forward), FLOOR on the base.
 * ===================================================================================================== */

const KR_FOUND_MAX = [84500, 45500, 40500, 23500];   // Mk N.m, Mr N.m, Fv N, Fh N
const KR_FOUND_NOR = [58900, 18500, 37000, 15900];

annotation { "Feature Type Name" : "Ride Pedestal", "Feature Type Description" :
        "Fabricated S355 pedestal for the KUKA KR 600 R2830 F: base plate, CHS column, KUKA machine-frame top plate (8 x M24, 2 x pin 20 H7), radial gussets; gated against KUKA foundation loads for strength, local buckling, bolts, anchors, welds and fatigue." }
export const ridePedestal = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Pedestal" }
        {
            annotation { "Name" : "Mounting face height above floor" }
            isLength(definition.H, { (meter) : [0.4, 1.2, 4] } as LengthBoundSpec);
            annotation { "Name" : "Column CHS OD" }
            isLength(definition.Dc, { (meter) : [0.3, 0.711, 1.0] } as LengthBoundSpec);
            annotation { "Name" : "Column wall" }
            isLength(definition.tc, { (meter) : [0.006, 0.016, 0.05] } as LengthBoundSpec);
            annotation { "Name" : "Top plate diameter" }
            isLength(definition.Dt, { (meter) : [1.1, 1.25, 2] } as LengthBoundSpec);
            annotation { "Name" : "Top plate thickness (KUKA min 30)" }
            isLength(definition.tt, { (meter) : [0.02, 0.06, 0.15] } as LengthBoundSpec);
            annotation { "Name" : "Base plate size (square)" }
            isLength(definition.B, { (meter) : [0.8, 1.5, 3] } as LengthBoundSpec);
            annotation { "Name" : "Base plate thickness" }
            isLength(definition.tb, { (meter) : [0.02, 0.05, 0.15] } as LengthBoundSpec);
            annotation { "Name" : "Gusset thickness" }
            isLength(definition.tg, { (meter) : [0.008, 0.02, 0.05] } as LengthBoundSpec);
            annotation { "Name" : "Gusset height" }
            isLength(definition.hg, { (meter) : [0.1, 0.3, 0.8] } as LengthBoundSpec);
            annotation { "Name" : "Column fillet weld throat" }
            isLength(definition.aw, { (meter) : [0.004, 0.012, 0.03] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Anchors and checks" }
        {
            annotation { "Name" : "Anchors" }
            isInteger(definition.nA, { (unitless) : [4, 8, 16] } as IntegerBoundSpec);
            annotation { "Name" : "Anchor diameter" }
            isLength(definition.dA, { (meter) : [0.016, 0.036, 0.064] } as LengthBoundSpec);
            annotation { "Name" : "Anchor circle diameter" }
            isLength(definition.DA, { (meter) : [0.6, 1.3, 3] } as LengthBoundSpec);
            annotation { "Name" : "Anchor allowable tension, concrete (kN, verify)" }
            isReal(definition.anchorAllow, { (unitless) : [10, 150, 1000] } as RealBoundSpec);
            annotation { "Name" : "Safety factor on yield" }
            isReal(definition.sf, { (unitless) : [1, 1.5, 4] } as RealBoundSpec);
            annotation { "Name" : "Fatigue detail category (MPa, EN 1993-1-9)" }
            isReal(definition.detail, { (unitless) : [36, 71, 160] } as RealBoundSpec);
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
        const H = definition.H / meter;
        const Dc = definition.Dc / meter;
        const tc = definition.tc / meter;
        const Rt = definition.Dt / meter / 2;
        const tt = definition.tt / meter;
        const B = definition.B / meter;
        const tb = definition.tb / meter;
        const tg = definition.tg / meter;
        const hg = definition.hg / meter;
        const rA = definition.DA / meter / 2;
        const dA = definition.dA / meter;
        const Rc = Dc / 2;
        if (Rc + 0.03 > 0.48 - 0.0125)
            throw regenError("Column is too large - it must stay inside the KUKA M24 bolt pattern (holes at 480 mm) with wrench clearance.");
        if (Rt < 0.55 + 0.02)
            throw regenError("Top plate must cover the KUKA 1100 mm mounting face - increase its diameter.");
        if (rA + dA > B / 2 * sqrt(2) - 0.05 || rA - dA < Rc + 0.05)
            throw regenError("Anchor circle must fall between the column and the base plate edge.");
        if (H < tb + tt + 2 * hg + 0.1)
            throw regenError("Pedestal is too short for its plates and gussets - raise the height or shorten the gussets.");
        var parts = [];
        parts = append(parts, [gBox(context, id + "base", vector(-B / 2, -B / 2, 0), vector(B / 2, B / 2, tb)), "Pedestal - Base plate"]);
        var tools = [];
        for (var i = 0; i < definition.nA; i += 1)
        {
            const a = (180 / definition.nA + 360 * i / definition.nA) * degree;
            const c = vector(rA * cos(a), rA * sin(a), 0);
            fCylinder(context, id + ("ah" ~ i), { "bottomCenter" : (c - vector(0, 0, 0.01)) * meter, "topCenter" : (c + vector(0, 0, tb + 0.01)) * meter, "radius" : (dA / 2 + 0.003) * meter });
            tools = append(tools, qCreatedBy(id + ("ah" ~ i), EntityType.BODY));
        }
        opBoolean(context, id + "baseHoles", { "tools" : qUnion(tools), "targets" : qCreatedBy(id + "base", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        fCylinder(context, id + "col", { "bottomCenter" : vector(0, 0, tb) * meter, "topCenter" : vector(0, 0, H - tt) * meter, "radius" : Rc * meter });
        fCylinder(context, id + "colIn", { "bottomCenter" : vector(0, 0, tb - 0.01) * meter, "topCenter" : vector(0, 0, H - tt + 0.01) * meter, "radius" : (Rc - tc) * meter });
        opBoolean(context, id + "colCut", { "tools" : qCreatedBy(id + "colIn", EntityType.BODY), "targets" : qCreatedBy(id + "col", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        parts = append(parts, [qCreatedBy(id + "col", EntityType.BODY), "Pedestal - Column CHS " ~ krF(Dc * 1000, 0) ~ " x " ~ krF(tc * 1000, 0)]);
        fCylinder(context, id + "top", { "bottomCenter" : vector(0, 0, H - tt) * meter, "topCenter" : vector(0, 0, H) * meter, "radius" : Rt * meter });
        tools = [];
        fCylinder(context, id + "bore", { "bottomCenter" : vector(0, 0, H - tt - 0.01) * meter, "topCenter" : vector(0, 0, H + 0.01) * meter, "radius" : 0.21 * meter });
        tools = append(tools, qCreatedBy(id + "bore", EntityType.BODY));
        const holes = [[0.11, 0.48], [-0.11, 0.48], [0.11, -0.48], [-0.11, -0.48], [0.48, 0.11], [0.48, -0.11], [-0.48, 0.11], [-0.48, -0.11]];
        for (var i = 0; i < 8; i += 1)
        {
            fCylinder(context, id + ("th" ~ i), { "bottomCenter" : vector(holes[i][0], holes[i][1], H - tt - 0.01) * meter, "topCenter" : vector(holes[i][0], holes[i][1], H + 0.01) * meter, "radius" : 0.0105 * meter });
            tools = append(tools, qCreatedBy(id + ("th" ~ i), EntityType.BODY));
        }
        for (var i = 0; i < 2; i += 1)
        {
            const y = i == 0 ? 0.485 : -0.485;
            fCylinder(context, id + ("pin" ~ i), { "bottomCenter" : vector(0, y, H - 0.03) * meter, "topCenter" : vector(0, y, H + 0.01) * meter, "radius" : 0.01 * meter });
            tools = append(tools, qCreatedBy(id + ("pin" ~ i), EntityType.BODY));
        }
        opBoolean(context, id + "topHoles", { "tools" : qUnion(tools), "targets" : qCreatedBy(id + "top", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        parts = append(parts, [qCreatedBy(id + "top", EntityType.BODY), "Pedestal - Top plate (KUKA machine frame mounting)"]);
        // radial gussets: top (under the plate overhang) at k x 45 deg, base between the anchors
        for (var k = 0; k < 8; k += 1)
        {
            const ph = (45 * k) * degree;
            const e = vector(cos(ph), sin(ph), 0);
            const nrm = cross(e, vector(0, 0, 1));
            const plT = gPl(nrm * (-tg / 2), nrm, e);   // u = radial, v = +Z (cross(n, e) = Z)
            parts = append(parts, [gPrism(context, id + ("gt" ~ k), plT, [[Rc, H - tt], [Rt - 0.03, H - tt], [Rc, H - tt - hg]], tg), "Pedestal - Top gusset " ~ (k + 1)]);
            parts = append(parts, [gPrism(context, id + ("gb" ~ k), plT, [[Rc, tb], [min(B / 2 - 0.03, Rc + hg), tb], [Rc, tb + hg]], tg), "Pedestal - Base gusset " ~ (k + 1)]);
        }
        const matS = material("S355J2 structural steel", 7850 * kilogram / meter ^ 3);
        var mass = 0;
        for (var p in parts)
        {
            var ok = false;
            try silent
            {
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.NAME, "value" : p[1] });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.MATERIAL, "value" : matS });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.APPEARANCE, "value" : color(0.95, 0.75, 0.10) });
                ok = true;
            }
            if (!ok)
                reportFeatureWarning(context, id, "Could not name or color " ~ p[1] ~ ". Geometry unaffected.");
            mass += evVolume(context, { "entities" : p[0] }) / meter ^ 3 * 7850;
        }
        // checks
        const fy = 355e6;
        const fyA = fy / definition.sf;
        const Lc = H - tt - tb;
        const A = PI * (Dc - tc) * tc;
        const Z = PI / 32 * (Dc ^ 4 - (Dc - 2 * tc) ^ 4) / Dc;
        const Am = PI * (Dc - tc) ^ 2 / 4;
        const Mb = KR_FOUND_MAX[0] + KR_FOUND_MAX[3] * (H - tb);
        const sig = KR_FOUND_MAX[2] / A + Mb / Z;
        const tau = KR_FOUND_MAX[1] / (2 * Am * tc) + 2 * KR_FOUND_MAX[3] / A;
        const vm = sqrt(sig ^ 2 + 3 * tau ^ 2);
        const dt = Dc / tc;
        const dtLim = 90 * 235 / 355;
        // robot bolts 8 x M24 8.8 (tapped): circle through (480,110)
        const rB = sqrt(0.48 ^ 2 + 0.11 ^ 2);
        const Tb = 4 * KR_FOUND_MAX[0] / (8 * 2 * rB) - KR_FOUND_MAX[2] / 8;
        const TbR = 0.9 * 800 * 353 / 1.25;
        const engage = tt - 0.0;
        // anchors
        const W = mass * G0;
        const MbA = KR_FOUND_MAX[0] + KR_FOUND_MAX[3] * H;
        const Ta = 4 * MbA / (definition.nA * 2 * rA) - (KR_FOUND_MAX[2] + W) / definition.nA;
        // base plate: anchor force on a cantilever from the column face, effective width = anchor spacing
        const bEff = min(2 * PI * rA / definition.nA, 6 * tb + (rA - Rc));
        const sBase = 6 * max(Ta, 0) * (rA - Rc) / (bEff * tb ^ 2);
        // column-to-base fillet weld ring
        const aw = definition.aw / meter;
        const tauW = Mb / (PI * Rc ^ 2 * aw) + KR_FOUND_MAX[2] / (2 * PI * Rc * aw) + KR_FOUND_MAX[1] / (2 * PI * Rc ^ 2 * aw);
        const fvw = 470e6 / (sqrt(3) * 0.9 * 1.25);
        // fatigue at the column base weld toe: robot slewing reverses the normal tilting moment (stress range = 2 x amplitude)
        const MbN = KR_FOUND_NOR[0] + KR_FOUND_NOR[3] * (H - tb);
        const dSig = 2 * MbN / Z;
        const dSigA = definition.detail * 1e6 / 1.35;
        const gates = [
                ["Column von Mises, KUKA max loads", vm / 1e6, fyA / 1e6, "MPa", vm <= fyA ? "PASS" : "FAIL"],
                ["Column D/t (class 3 local buckling)", dt, dtLim, "", dt <= dtLim ? "PASS" : "FAIL"],
                ["Top plate thickness (KUKA min 30 mm, M24 engagement)", tt * 1000, 30, "mm", tt >= 0.03 ? "PASS" : "FAIL"],
                ["Robot bolt tension, 8 x M24 8.8", Tb / 1000, TbR / 1000, "kN", Tb <= TbR ? "PASS" : "FAIL"],
                ["Anchor tension (" ~ definition.nA ~ " x M" ~ krF(dA * 1000, 0) ~ ")", Ta / 1000, definition.anchorAllow, "kN", Ta / 1000 <= definition.anchorAllow ? "PASS" : "FAIL"],
                ["Base plate bending at column", sBase / 1e6, fyA / 1e6, "MPa", sBase <= fyA ? "PASS" : "FAIL"],
                ["Column base fillet weld a" ~ krF(aw * 1000, 0), tauW / 1e6, fvw / 1e6, "MPa", tauW <= fvw ? "PASS" : "FAIL"],
                ["Fatigue, column base weld (detail " ~ krF(definition.detail, 0) ~ ", 2e6 cycles)", dSig / 1e6, dSigA / 1e6, "MPa", dSig <= dSigA ? "PASS" : "FAIL"]];
        var nFail = 0;
        for (var g in gates)
            if (g[4] == "FAIL")
            {
                nFail += 1;
                reportFeatureWarning(context, id, "Pedestal gate FAILED: " ~ g[0] ~ " = " ~ krF(g[1], 2) ~ " " ~ g[3] ~ " (limit " ~ krF(g[2], 2) ~ ").");
            }
        opMateConnector(context, id + "mcSeat", { "coordSystem" : coordSystem(vector(0, 0, H) * meter, vector(1, 0, 0), vector(0, 0, 1)), "owner" : qCreatedBy(id + "top", EntityType.BODY) });
        setProperty(context, { "entities" : qCreatedBy(id + "mcSeat", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "ROBOT_SEAT" });
        opMateConnector(context, id + "mcFloor", { "coordSystem" : coordSystem(vector(0, 0, 0) * meter, vector(1, 0, 0), vector(0, 0, 1)), "owner" : qCreatedBy(id + "base", EntityType.BODY) });
        setProperty(context, { "entities" : qCreatedBy(id + "mcFloor", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "FLOOR" });
        // fastener seats: robot bolts (Z up out of the tapped holes), anchors (Z up at the base plate top)
        for (var i = 0; i < 8; i += 1)
        {
            opMateConnector(context, id + ("mcB" ~ i), { "coordSystem" : coordSystem(vector(holes[i][0], holes[i][1], H) * meter, vector(1, 0, 0), vector(0, 0, 1)), "owner" : qCreatedBy(id + "top", EntityType.BODY) });
            setProperty(context, { "entities" : qCreatedBy(id + ("mcB" ~ i), EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "M24_" ~ (i + 1) });
        }
        for (var i = 0; i < definition.nA; i += 1)
        {
            const a = (180 / definition.nA + 360 * i / definition.nA) * degree;
            opMateConnector(context, id + ("mcA" ~ i), { "coordSystem" : coordSystem(vector(rA * cos(a), rA * sin(a), tb) * meter, vector(1, 0, 0), vector(0, 0, 1)), "owner" : qCreatedBy(id + "base", EntityType.BODY) });
            setProperty(context, { "entities" : qCreatedBy(id + ("mcA" ~ i), EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "ANCHOR_" ~ (i + 1) });
        }
        setVariable(context, "pedestal", { "mass" : mass, "H" : H, "gates" : gates, "fails" : nFail, "anchorT" : Ta, "boltT" : Tb });
        if (nFail == 0)
            reportFeatureInfo(context, id, "Pedestal " ~ krF(mass, 0) ~ " kg, mounting face at " ~ krF(H * 1000, 0) ~ " mm - all gates pass.");
    }, {
        "H" : 1.2 * meter, "Dc" : 0.711 * meter, "tc" : 0.016 * meter, "Dt" : 1.25 * meter, "tt" : 0.06 * meter, "B" : 1.5 * meter, "tb" : 0.05 * meter,
        "tg" : 0.02 * meter, "hg" : 0.3 * meter, "aw" : 0.012 * meter, "nA" : 8, "dA" : 0.036 * meter, "DA" : 1.3 * meter,
        "anchorAllow" : 150, "sf" : 1.5, "detail" : 71,
        "promptSummary" : "Fabricated welded pedestal for the KUKA KR 600 machine-frame mounting (8 x M24, 2 pins), gated against KUKA foundation loads incl. fatigue.",
        "promptV1" : "The ride needs to be structurally sound, welded frames, fabricated construction techniques."
    });


/* =====================================================================================================
 * rideControls : ride control system equipment (massing, purchased + fabricated) laid out around the robot.
 *   KUKA KR C5 robot controller (envelope approx.), ride control cabinet (Rittal-style 1200x2000x500) with backplate,
 *   DIN rails and modules (safety PLC CPU, F-DI, F-DQ, PSU 24 VDC, safety relays, contactors, PROFINET switch,
 *   main disconnect), fabricated operator console (sloped desk) with HMI, E-stop, two-hand DISPATCH, restraint
 *   key switch, RIDE STOP; two platform E-stop posts; gate interlock switch. Positions relative to robot axis A1.
 *   Device tags match the "6-Axis Robotic Arm Ride Control Schematic" PDF tab. Publishes variable "controls".
 * ===================================================================================================== */

/** Device list: tag, description, kind (P purchased, F fabricated), box size m [x, y, z], color. */
function rcCtlBox(context is Context, id is Id, o is Vector, s is array, name is string, col is Color, parts is box)
{
    const q = gBox(context, id, o, o + vector(s[0], s[1], s[2]));
    parts[] = append(parts[], [q, name, col]);
    return q;
}

function rcCtlCyl(context is Context, id is Id, a is Vector, b is Vector, r is number, name is string, col is Color, parts is box)
{
    fCylinder(context, id, { "bottomCenter" : a * meter, "topCenter" : b * meter, "radius" : r * meter });
    parts[] = append(parts[], [qCreatedBy(id, EntityType.BODY), name, col]);
}

annotation { "Feature Type Name" : "Ride Control System", "Feature Type Description" :
        "Ride control system equipment around the robot: KUKA KR C5 controller, ride control cabinet with safety PLC and DIN-rail modules, fabricated operator console with HMI / E-stop / two-hand dispatch / restraint key, platform E-stop posts and gate interlock. Tags match the control schematic." }
export const rideControls = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Layout (from robot axis A1, floor level)" }
        {
            annotation { "Name" : "Control room x" }
            isLength(definition.roomX, { (meter) : [-20, -5.5, 20] } as LengthBoundSpec);
            annotation { "Name" : "Control room y" }
            isLength(definition.roomY, { (meter) : [-20, -3.0, 20] } as LengthBoundSpec);
            annotation { "Name" : "Operator console x" }
            isLength(definition.conX, { (meter) : [-20, -4.0, 20] } as LengthBoundSpec);
            annotation { "Name" : "Operator console y" }
            isLength(definition.conY, { (meter) : [-20, 2.5, 20] } as LengthBoundSpec);
            annotation { "Name" : "Platform E-stop post spacing" }
            isLength(definition.eSpacing, { (meter) : [1, 5.0, 20] } as LengthBoundSpec);
            annotation { "Name" : "Platform E-stop posts at x" }
            isLength(definition.eX, { (meter) : [-20, 4.5, 20] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Safety" }
        {
            annotation { "Name" : "Required performance level (ISO 13849-1)" }
            definition.pl is string;
            annotation { "Name" : "Restraint sensors per seat (dual channel)" }
            isInteger(definition.restraintCh, { (unitless) : [1, 2, 4] } as IntegerBoundSpec);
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
        var parts = new box([]);
        const rx = definition.roomX / meter;
        const ry = definition.roomY / meter;
        const grey = color(0.78, 0.79, 0.80);
        const dark = color(0.20, 0.21, 0.23);
        const kukaOr = color(0.95, 0.45, 0.05);
        const red = color(0.85, 0.05, 0.05);
        const yel = color(0.98, 0.82, 0.05);
        const grn = color(0.10, 0.65, 0.20);
        const blu = color(0.10, 0.30, 0.70);
        // KUKA KR C5 controller (approx. envelope 792 x 500 x 1100 + plinth) - purchased with the robot
        rcCtlBox(context, id + "krc", vector(rx, ry, 0), [0.792, 0.5, 1.1], "A10 - KUKA KR C5 robot controller (envelope approx.)", kukaOr, parts);
        rcCtlBox(context, id + "pad", vector(rx + 0.1, ry - 0.06, 1.0), [0.33, 0.06, 0.22], "A11 - KUKA smartPAD-2 teach pendant (enabling + E-stop)", dark, parts);
        // ride control cabinet 1200 x 2000 x 500 + backplate + DIN rails + modules (front face toward -y at y = ry)
        const cx = rx + 1.0;
        rcCtlBox(context, id + "cab", vector(cx, ry + 0.02, 0.1), [1.2, 0.48, 2.0], "A20 - Ride control cabinet 1200x2000x500 (IP54, Rittal-style)", grey, parts);
        rcCtlBox(context, id + "cabPl", vector(cx, ry + 0.02, 0), [1.2, 0.48, 0.1], "A20.1 - Cabinet plinth 100", dark, parts);
        rcCtlBox(context, id + "door", vector(cx, ry - 0.005, 0.1), [1.2, 0.02, 2.0], "A20.2 - Cabinet doors (2), window kit", grey, parts);
        rcCtlBox(context, id + "q0", vector(cx + 0.95, ry - 0.08, 1.4), [0.12, 0.075, 0.12], "Q0 - Main disconnect 400 VAC 3ph, lockable", red, parts);
        rcCtlBox(context, id + "tower", vector(cx + 0.1, ry + 0.2, 2.1), [0.06, 0.06, 0.35], "H1 - Stack light (ride status)", grn, parts);
        // field devices: operator console (fabricated sloped desk) with operator devices
        const kx = definition.conX / meter;
        const ky = definition.conY / meter;
        rcCtlBox(context, id + "conBase", vector(kx, ky, 0), [1.0, 0.6, 0.85], "A30 - Operator console pedestal (fabricated 2 mm sheet steel)", grey, parts);
        rcCtlBox(context, id + "conTop", vector(kx - 0.02, ky - 0.05, 0.85), [1.04, 0.7, 0.05], "A30.1 - Operator console desk plate (stainless)", dark, parts);
        rcCtlBox(context, id + "hmi", vector(kx + 0.1, ky + 0.35, 0.9), [0.4, 0.05, 0.3], "A31 - HMI 15 in touch panel (ride status, faults)", dark, parts);
        rcCtlCyl(context, id + "es0r", vector(kx + 0.85, ky + 0.1, 0.9), vector(kx + 0.85, ky + 0.1, 0.94), 0.03, "S0 - E-stop mushroom, console (2 NC, latching)", red, parts);
        rcCtlCyl(context, id + "es0y", vector(kx + 0.85, ky + 0.1, 0.9), vector(kx + 0.85, ky + 0.1, 0.905), 0.045, "S0.1 - E-stop legend plate, yellow", yel, parts);
        rcCtlCyl(context, id + "d1", vector(kx + 0.15, ky + 0.1, 0.9), vector(kx + 0.15, ky + 0.1, 0.92), 0.02, "S1 - DISPATCH left, illuminated (two-hand)", grn, parts);
        rcCtlCyl(context, id + "d2", vector(kx + 0.65, ky + 0.1, 0.9), vector(kx + 0.65, ky + 0.1, 0.92), 0.02, "S2 - DISPATCH right, illuminated (two-hand)", grn, parts);
        rcCtlCyl(context, id + "rs", vector(kx + 0.4, ky + 0.1, 0.9), vector(kx + 0.4, ky + 0.1, 0.92), 0.02, "S3 - RIDE STOP (controlled stop, STOP 1)", yel, parts);
        rcCtlCyl(context, id + "key", vector(kx + 0.4, ky + 0.22, 0.9), vector(kx + 0.4, ky + 0.22, 0.92), 0.015, "S4 - Restraint lock / unlock key switch", blu, parts);
        rcCtlCyl(context, id + "mode", vector(kx + 0.55, ky + 0.22, 0.9), vector(kx + 0.55, ky + 0.22, 0.92), 0.015, "S5 - Mode selector AUTO / MAINT (key)", blu, parts);
        // platform E-stop posts
        for (var i = 0; i < 2; i += 1)
        {
            const ex = definition.eX / meter;
            const ey = (i == 0 ? -1 : 1) * definition.eSpacing / meter / 2;
            rcCtlBox(context, id + ("post" ~ i), vector(ex - 0.05, ey - 0.05, 0), [0.1, 0.1, 1.0], "A4" ~ i ~ " - Platform E-stop post " ~ (i + 1) ~ " (fabricated)", yel, parts);
            rcCtlCyl(context, id + ("pe" ~ i), vector(ex, ey - 0.05, 0.9), vector(ex, ey - 0.09, 0.9), 0.03, "S1" ~ (i + 1) ~ " - E-stop, platform " ~ (i + 1), red, parts);
        }
        rcCtlBox(context, id + "gate", vector(definition.eX / meter + 0.4, definition.eSpacing / meter / 2 + 0.6, 0.9), [0.05, 0.04, 0.12], "B1 - Exit gate interlock switch (guard locking)", yel, parts);
        // cabinet internals in front of the backplate: rows of DIN-rail modules (visible with doors hidden)
        rcCtlBox(context, id + "bp", vector(cx + 0.05, ry + 0.44, 0.2), [1.1, 0.01, 1.8], "A20.3 - Mounting backplate (galvanized)", grey, parts);
        const mods = [["K1 - Safety PLC CPU (F-CPU, PROFIsafe, SIL 3 / PL e)", 0.08, blu], ["K2 - F-DI 16 x 24 VDC (E-stops, gate, restraints)", 0.035, blu],
                      ["K3 - F-DI 16 x 24 VDC (restraint sensors seats 1-2)", 0.035, blu], ["K4 - F-DQ 8 x 24 VDC (safe outputs)", 0.035, blu],
                      ["K5 - DI/DQ standard I/O", 0.035, grey], ["X10 - PROFINET managed switch (8 port)", 0.06, dark]];
        var mx = cx + 0.1;
        for (var i = 0; i < size(mods); i += 1)
        {
            rcCtlBox(context, id + ("m" ~ i), vector(mx, ry + 0.33, 1.5), [mods[i][1], 0.11, 0.13], mods[i][0], mods[i][2], parts);
            mx += mods[i][1] + 0.005;
        }
        const row2 = [["G1 - Power supply 24 VDC 20 A", 0.09, grey], ["K10 - Safety relay (E-stop monitoring backup)", 0.0225, yel],
                      ["KM1 - Safety contactor 1, KR C5 drive power", 0.045, grey], ["KM2 - Safety contactor 2, KR C5 drive power", 0.045, grey],
                      ["F1-F6 - MCBs, control circuits", 0.11, grey]];
        mx = cx + 0.1;
        for (var i = 0; i < size(row2); i += 1)
        {
            rcCtlBox(context, id + ("n" ~ i), vector(mx, ry + 0.33, 1.1), [row2[i][1], 0.11, 0.13], row2[i][0], row2[i][2], parts);
            mx += row2[i][1] + 0.005;
        }
        for (var i = 0; i < 2; i += 1)
            rcCtlBox(context, id + ("rail" ~ i), vector(cx + 0.08, ry + 0.4325, [1.555, 1.155][i]), [0.9, 0.0075, 0.035], "A20.4 - DIN rail TS35 row " ~ (i + 1), grey, parts);
        var names = [];
        for (var p in parts[])
        {
            var ok = false;
            try silent
            {
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.NAME, "value" : p[1] });
                setProperty(context, { "entities" : p[0], "propertyType" : PropertyType.APPEARANCE, "value" : p[2] });
                ok = true;
            }
            if (!ok)
                reportFeatureWarning(context, id, "Could not name " ~ p[1]);
            names = append(names, p[1]);
        }
        setVariable(context, "controls", { "devices" : names, "pl" : definition.pl, "restraintCh" : definition.restraintCh });
        reportFeatureInfo(context, id, size(names) ~ " control system items; safety functions to " ~ definition.pl ~ " per ISO 13849-1.");
    }, {
        "roomX" : -5.5 * meter, "roomY" : -3.0 * meter, "conX" : -4.0 * meter, "conY" : 2.5 * meter, "eSpacing" : 5.0 * meter, "eX" : 4.5 * meter,
        "pl" : "PL e (Cat. 4)", "restraintCh" : 2,
        "promptSummary" : "Separate Part Studio and custom feature for the ride control system (KR C5, safety PLC cabinet, operator console, E-stops), tags matching a schematic diagram PDF tab.",
        "promptV1" : "A separate part studio and custom feature for the control system itself and a schematic diagram would be nice."
    });

/* rideFoundation : concrete pedestal foundation block (civil, by others) - the fixed ground reference of RC-000.
 * ORIGIN mate connector = robot axis A1 at finished floor level (pedestal FLOOR and control system origin fasten here). */
annotation { "Feature Type Name" : "Ride Foundation", "Feature Type Description" : "Concrete pedestal foundation block (by others) with the ORIGIN mate connector at the robot axis / finished floor - the fixed reference of the ride assembly." }
export const rideFoundation = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Block size (square)" }
        isLength(definition.size_, { (meter) : [0.5, 1.68, 6] } as LengthBoundSpec);
        annotation { "Name" : "Block depth" }
        isLength(definition.depth, { (meter) : [0.2, 1.0, 4] } as LengthBoundSpec);
    }
    {
        const s = definition.size_ / 2;
        fCuboid(context, id + "blk", { "corner1" : vector(-s, -s, -definition.depth), "corner2" : vector(s, s, 0 * meter) });
        const q = qCreatedBy(id + "blk", EntityType.BODY);
        setProperty(context, { "entities" : q, "propertyType" : PropertyType.NAME, "value" : "RC-010 Pedestal foundation block, reinforced concrete (by others)" });
        setProperty(context, { "entities" : q, "propertyType" : PropertyType.MATERIAL, "value" : material("Concrete C30/37", 2400 * kilogram / meter ^ 3) });
        setProperty(context, { "entities" : q, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.72, 0.72, 0.70) });
        opMateConnector(context, id + "mc", { "coordSystem" : coordSystem(vector(0, 0, 0) * meter, vector(1, 0, 0), vector(0, 0, 1)), "owner" : q });
        setProperty(context, { "entities" : qCreatedBy(id + "mc", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "ORIGIN" });
    }, { "size_" : 1.68 * meter, "depth" : 1.0 * meter });
