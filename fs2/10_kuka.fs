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

