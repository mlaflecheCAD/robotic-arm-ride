
// ================================================================ 2. SIX-AXIS ROBOT ARM

export enum RcLinkMat
{
    annotation { "Name" : "Cast steel" }
    CAST_STEEL,
    annotation { "Name" : "Ductile iron" }
    DUCTILE_IRON,
    annotation { "Name" : "Cast aluminum A356-T6" }
    CAST_AL
}

/** name, density kg/m3, fatigue-design allowable bending stress MPa (approx.). */
const RC_MATS = { RcLinkMat.CAST_STEEL : ["Cast steel", 7850, 60], RcLinkMat.DUCTILE_IRON : ["Ductile iron", 7100, 45],
                  RcLinkMat.CAST_AL : ["Cast aluminum A356-T6", 2680, 25] };
/** ISO 9409-1 style flange table (approx., verify): pitch circle mm, bolt count, metric bolt size. */
const RC_ISO9409 = [[31.5, 4, 5], [40, 4, 6], [50, 4, 6], [63, 4, 6], [80, 6, 8], [100, 6, 8], [125, 6, 10], [160, 6, 10],
                    [200, 6, 12], [250, 6, 16], [315, 8, 16], [400, 8, 20], [500, 8, 24]];
/** Tensile stress area mm2 by metric size. */
const RC_AS = { 5 : 14.2, 6 : 20.1, 8 : 36.6, 10 : 58.0, 12 : 84.3, 16 : 157, 20 : 245, 24 : 353 };
const RC_BOLT_PROOF_MPA = 830;        // property class 10.9 proof stress
const RC_LINK_NAMES = ["Link_0_Base", "Link_1_Shoulder", "Link_2_UpperArm", "Link_3_Elbow", "Link_4_Forearm", "Link_5_Wrist", "Link_6_Flange"];

function rcV(x is number, y is number, z is number) returns Vector
{
    return vector(x, y, z) * meter;
}

/** Read the spec_* contract; fail with a clear message if Feature 1 is missing. */
function rcReadSpec(context is Context) returns map
{
    const reach = try silent(getVariable(context, "spec_reach"));
    if (reach == undefined)
        throw regenError("No robot spec found - add the Robot Arm Specification feature above this one.");
    var s = {};
    for (var n in ["spec_app", "spec_mount", "spec_riders", "spec_restraint", "spec_riderEnvelope", "spec_riderMass", "spec_eeMassEst",
                   "spec_eeCgEst", "spec_payloadStatic", "spec_dynFactor", "spec_payloadDesign", "spec_reach", "spec_j2Height",
                   "spec_trackLength", "spec_gNet", "spec_jointMin", "spec_jointMax", "spec_jointSpeed", "spec_torqueReq",
                   "spec_sfTorque", "spec_linkLength", "spec_inversions", "spec_classPayload"])
        s[n] = getVariable(context, n);
    return s;
}

/** Union pieces, subtract cuts, return the frozen body found at the probe point. */
function rcPart(context is Context, id is Id, tag is string, pieces is array, cuts is array, probe is Vector) returns Query
{
    var made = [];
    for (var i = 0; i < size(pieces); i += 1)
    {
        const pid = id + (tag ~ "p" ~ i);
        const pc = pieces[i];
        if (pc[0] == "box")
            fCuboid(context, pid, { "corner1" : pc[1], "corner2" : pc[2] });
        else
            fCylinder(context, pid, { "bottomCenter" : pc[1], "topCenter" : pc[2], "radius" : pc[3] });
        made = append(made, qBodyType(qCreatedBy(pid, EntityType.BODY), BodyType.SOLID));
    }
    if (size(made) > 1)
        opBoolean(context, id + (tag ~ "u"), { "tools" : qUnion(made), "operationType" : BooleanOperationType.UNION });
    var body = qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), probe)));
    for (var i = 0; i < size(cuts); i += 1)
    {
        const cid = id + (tag ~ "c" ~ i);
        const ct = cuts[i];
        if (ct[0] == "box")
            fCuboid(context, cid, { "corner1" : ct[1], "corner2" : ct[2] });
        else
            fCylinder(context, cid, { "bottomCenter" : ct[1], "topCenter" : ct[2], "radius" : ct[3] });
        opBoolean(context, id + (tag ~ "s" ~ i), { "tools" : qBodyType(qCreatedBy(cid, EntityType.BODY), BodyType.SOLID), "targets" : body,
                                                   "operationType" : BooleanOperationType.SUBTRACTION });
    }
    body = qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), probe)));
    if (size(evaluateQuery(context, body)) != 1)
        throw regenError("Internal: part " ~ tag ~ " not found at its probe point.");
    return body;
}

function rcNameMat(context is Context, id is Id, body is Query, name is string, mat is array) returns boolean
{
    var ok = false;
    try silent
    {
        setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : name });
        setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL, "value" : material(mat[0], mat[1] * kilogram / meter ^ 3) });
        ok = true;
    }
    return ok;
}

/** Smallest flange whose bolts carry the wrist moment plus the axial design force (bolt tension at 50 % of proof). */
function rcPickFlange(moment is number, axial is number) returns map
{
    var pick = RC_ISO9409[size(RC_ISO9409) - 1];
    var util = 0;
    for (var f in RC_ISO9409)
    {
        const pcd = f[0] / 1000;
        const capN = 0.5 * RC_BOLT_PROOF_MPA * RC_AS[f[2]];
        const demand = 4 * moment / (f[1] * pcd) + axial / f[1];
        pick = f;
        util = demand / capN;
        if (util <= 1)
            break;
    }
    return { "pcd" : pick[0] / 1000, "n" : pick[1], "bolt" : pick[2], "util" : util, "label" : "ISO 9409-1-" ~ pick[0] ~ " style, " ~ pick[1] ~ " x M" ~ pick[2] };
}

annotation { "Feature Type Name" : "Six-Axis Robot Arm", "Feature Type Description" :
        "Six-axis industrial articulated arm sized from the Robot Arm Specification variables: base, shoulder, upper arm, elbow, forearm, wrist and ISO 9409-1 style tool flange as separate named parts, with J1-J6 mate connectors and joint-range attributes." }
export const robotArm = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Preview pose", "Collapsed By Default" : false }
        {
            annotation { "Name" : "J1 base swivel" }
            isAngle(definition.j1, { (degree) : [-360, 0, 360] } as AngleBoundSpec);
            annotation { "Name" : "J2 shoulder (0 = upper arm vertical)" }
            isAngle(definition.j2, { (degree) : [-360, 15, 360] } as AngleBoundSpec);
            annotation { "Name" : "J3 elbow (0 = forearm in line)" }
            isAngle(definition.j3, { (degree) : [-360, 75, 360] } as AngleBoundSpec);
            annotation { "Name" : "J4 wrist roll" }
            isAngle(definition.j4, { (degree) : [-360, 0, 360] } as AngleBoundSpec);
            annotation { "Name" : "J5 wrist pitch" }
            isAngle(definition.j5, { (degree) : [-360, 0, 360] } as AngleBoundSpec);
            annotation { "Name" : "J6 flange roll" }
            isAngle(definition.j6, { (degree) : [-360, 0, 360] } as AngleBoundSpec);
        }

        annotation { "Group Name" : "Construction", "Collapsed By Default" : false }
        {
            annotation { "Name" : "Link material (arms and wrist)" }
            definition.linkMat is RcLinkMat;
        }

        annotation { "Group Name" : "Checks", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Design study (build and report instead of blocking)", "Default" : false }
            definition.studyMode is boolean;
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
        const s = rcReadSpec(context);
        const r = rcArmBuild(context, id, definition, s);
        var failed = [];
        for (var g in r.gates)
            if (!g.ok)
                failed = append(failed, g);
        if (size(failed) > 0 && !definition.studyMode)
        {
            const g = failed[0];
            throw regenError("Check failed - " ~ g.name ~ ": " ~ g.value ~ " (limit " ~ g.limit ~ "). " ~ g.fix);
        }
        rcArmPublish(context, r);
        var msg = "";
        if (size(failed) > 0)
        {
            var names = [];
            for (var g in failed)
                names = append(names, g.name ~ " (" ~ g.value ~ " vs " ~ g.limit ~ ")");
            msg = "Design study - " ~ size(failed) ~ " check(s) failed: " ~ rcJoin(names, "; ");
        }
        if (size(r.warnings) > 0)
            msg = msg ~ (msg == "" ? "" : ". ") ~ rcJoin(r.warnings, ". ");
        if (msg != "")
            reportFeatureWarning(context, id, msg);
        else
            reportFeatureInfo(context, id, "Arm " ~ rcF(r.massTotal, 0) ~ " kg, reach " ~ rcF(r.reach, 3) ~ " m, flange " ~ r.flange.label ~ "; all checks pass");
    }, {
        "j1" : 0 * degree, "j2" : 15 * degree, "j3" : 75 * degree, "j4" : 0 * degree, "j5" : 0 * degree, "j6" : 0 * degree,
        "linkMat" : RcLinkMat.CAST_STEEL, "studyMode" : false,
        "promptSummary" : "Six-axis articulated arm sized from spec_* variables: separate named links, J1-J6 mate connectors with range attributes, ISO 9409-1 style flange sized to payload; gates on reach and joint torque.",
        "promptV1" : "F2: base, shoulder, upper arm, elbow, forearm, 3-axis wrist, tool flange (ISO 9409-1 bolt pattern sized to payload); link lengths and sections from spec; J1-J6 connectors Z on axis; gates reach + static torque at full extension."
    });

function rcArmBuild(context is Context, id is Id, def is map, s is map) returns map
{
    var r = { "warnings" : [], "gates" : [] };
    const Nm = newton * meter;
    const mat = RC_MATS[def.linkMat];
    const iron = RC_MATS[RcLinkMat.DUCTILE_IRON];
    const steel = RC_MATS[RcLinkMat.CAST_STEEL];
    const sigma = mat[2] * 1e6;
    var T = [];
    for (var t in s.spec_torqueReq)
        T = append(T, t / Nm);
    const ll = s.spec_linkLength;
    const a1 = ll[0] / meter;
    const L2 = ll[1] / meter;
    const L3 = ll[2] / meter;
    const d6 = ll[3] / meter;
    const h2 = ll[4] / meter;
    const zJ2 = s.spec_j2Height / meter;
    const zB = zJ2 - h2;
    const zJ3 = zJ2 + L2;
    const zW = zJ3 + L3;
    const zF = zW + d6;
    const mP = s.spec_payloadStatic / kilogram;
    const cg = s.spec_eeCgEst / meter;
    const gNet = s.spec_gNet;
    const impact = s.spec_dynFactor;
    const sf = s.spec_sfTorque;
    const axial = s.spec_payloadDesign / newton;

    // ---- section sizing from the spec torques
    const hU = max(max((T[1] / sigma / 0.07807) ^ (1 / 3), 0.10 * L2), 0.05);
    const bU = 0.75 * hU;
    const tU = 0.10 * hU;
    const dW = max((T[4] / sigma / 0.05796) ^ (1 / 3), 0.03);
    const dF = max(max(max((T[2] / sigma / 0.05796) ^ (1 / 3), 0.08 * L3), 0.04), dW);
    const rB = max(max(0.22 * h2, 1.3 * hU), 0.06);         // base sized from the shoulder section, not the reach
    const tp = max(0.03, 0.05 * h2);
    const zT0 = zB + 0.30 * h2;
    const zT1 = zT0 + 0.12 * h2;
    const wT = max(1.1 * bU, 0.8 * rB);
    const yU = wT / 2 + 0.02 + bU / 2;
    const z4a = zJ3 + 0.25 * L3;
    const tc = 0.3 * dW;
    const yC = dW / 2 + 0.01;
    const z4b = zW - 0.55 * dW;
    const fl = rcPickFlange(T[4], axial);
    const dB = fl.bolt / 1000;
    const tf = max(0.02, 1.5 * dB);
    const Df = fl.pcd + 3 * dB;
    r.flange = fl;
    r.sections = { "hU" : hU, "bU" : bU, "tU" : tU, "dF" : dF, "dW" : dW, "rB" : rB };
    if (fl.util > 1)
        r.warnings = append(r.warnings, "Largest flange in the table is over-utilized (" ~ rcF(100 * fl.util, 0) ~ " %)");

    // ---- parts in the zero pose (arm straight up, x forward, y lateral)
    var q = [];
    // cast housings are shells: wall tw, solid only where bearings sit
    const twB = max(0.025, 0.10 * rB);
    q = append(q, rcPart(context, id, "l0", [["cyl", rcV(0, 0, zB), rcV(0, 0, zB + tp), 1.15 * rB * meter],
                                             ["cyl", rcV(0, 0, zB + tp), rcV(0, 0, zT0), rB * meter]],
                         [["cyl", rcV(0, 0, zB + tp), rcV(0, 0, zT0 - twB), (rB - twB) * meter]], rcV(0.5 * (1.15 * rB + rB - twB), 0, zB + tp / 2)));
    const xc0 = min(-0.45 * rB, a1 - 0.6 * hU);
    const twT = max(0.02, 0.10 * wT);
    var cutsT = [];
    if (zJ2 + 0.55 * hU - twT - (zT1 + twT) > 0.05)
        cutsT = append(cutsT, ["box", rcV(xc0 + twT, -wT / 2 + twT, zT1 + twT), rcV(a1 + 0.6 * hU - twT, wT / 2 - twT, zJ2 + 0.55 * hU - twT)]);
    if (zT1 - zT0 > 2 * twT + 0.01)
        cutsT = append(cutsT, ["cyl", rcV(0, 0, zT0 + twT), rcV(0, 0, zT1 - twT), (0.95 * rB - twT) * meter]);
    q = append(q, rcPart(context, id, "l1", [["cyl", rcV(0, 0, zT0), rcV(0, 0, zT1), 0.95 * rB * meter],
                                             ["box", rcV(xc0, -wT / 2, zT1), rcV(a1 + 0.6 * hU, wT / 2, zJ2 + 0.55 * hU)],
                                             ["cyl", rcV(a1, -wT / 2 - 0.3 * hU, zJ2), rcV(a1, -wT / 2, zJ2), 0.5 * hU * meter]],
                         cutsT, rcV(0.95 * rB - twT / 2, 0, (zT0 + zT1) / 2)));
    var cutsU = [];
    if (zJ3 - zJ2 > 1.4 * hU)
        cutsU = [["box", rcV(a1 - hU / 2 + tU, yU - bU / 2 + tU, zJ2 + 0.6 * hU), rcV(a1 + hU / 2 - tU, yU + bU / 2 - tU, zJ3 - 0.6 * hU)]];
    q = append(q, rcPart(context, id, "l2", [["box", rcV(a1 - hU / 2, yU - bU / 2, zJ2), rcV(a1 + hU / 2, yU + bU / 2, zJ3)],
                                             ["cyl", rcV(a1, yU - bU / 2, zJ2), rcV(a1, yU + bU / 2, zJ2), 0.55 * hU * meter],
                                             ["cyl", rcV(a1, yU - bU / 2, zJ3), rcV(a1, yU + bU / 2, zJ3), 0.55 * hU * meter]],
                         cutsU, rcV(a1, yU, zJ2)));
    const twE = max(0.015, 0.10 * dF);
    var cutsE = [];
    if (z4a - twE - (zJ3 + 0.65 * dF) > 0.03)
        cutsE = [["box", rcV(a1 - 0.65 * dF + twE, -0.65 * dF + twE, zJ3 + 0.65 * dF), rcV(a1 + 0.65 * dF - twE, 0.65 * dF - twE, z4a - twE)]];
    q = append(q, rcPart(context, id, "l3", [["box", rcV(a1 - 0.65 * dF, -0.65 * dF, zJ3 - 0.9 * dF), rcV(a1 + 0.65 * dF, 0.65 * dF, z4a)],
                                             ["cyl", rcV(a1, -0.65 * dF, zJ3), rcV(a1, yU - bU / 2, zJ3), 0.6 * dF * meter]],
                         cutsE, rcV(a1, 0, zJ3)));
    const zTubeEnd = z4b - 0.15 * dW;
    var cutsF = [];
    if (zTubeEnd - z4a > 0.08)
        cutsF = [["cyl", rcV(a1, 0, z4a + 0.02), rcV(a1, 0, zTubeEnd - 0.02), 0.4 * dF * meter]];
    q = append(q, rcPart(context, id, "l4", [["cyl", rcV(a1, 0, z4a), rcV(a1, 0, zTubeEnd), dF / 2 * meter],
                                             ["box", rcV(a1 - 0.55 * dW, -(yC + tc), zTubeEnd), rcV(a1 + 0.55 * dW, yC + tc, z4b)],
                                             ["box", rcV(a1 - 0.55 * dW, yC, z4b), rcV(a1 + 0.55 * dW, yC + tc, zW + 0.55 * dW)],
                                             ["box", rcV(a1 - 0.55 * dW, -(yC + tc), z4b), rcV(a1 + 0.55 * dW, -yC, zW + 0.55 * dW)]],
                         cutsF, rcV(a1, yC + tc / 2, zW)));
    q = append(q, rcPart(context, id, "l5", [["cyl", rcV(a1, -dW / 2, zW), rcV(a1, dW / 2, zW), 0.5 * dW * meter],
                                             ["cyl", rcV(a1, 0, zW), rcV(a1, 0, zF - tf), 0.42 * dW * meter]],
                         [], rcV(a1, 0, zW)));
    var cuts6 = [["cyl", rcV(a1, 0, zF - 0.4 * tf), rcV(a1, 0, zF + 0.001), 0.25 * fl.pcd * meter]];
    for (var k = 0; k < fl.n; k += 1)
    {
        const ang = 2 * PI * k / fl.n;
        const px = a1 + fl.pcd / 2 * cos(ang * radian);
        const py = fl.pcd / 2 * sin(ang * radian);
        cuts6 = append(cuts6, ["cyl", rcV(px, py, zF - tf - 0.001), rcV(px, py, zF + 0.001), 0.425 * dB * meter]);
    }
    const angD = PI / fl.n;
    cuts6 = append(cuts6, ["cyl", rcV(a1 + fl.pcd / 2 * cos(angD * radian), fl.pcd / 2 * sin(angD * radian), zF - tf - 0.001),
                           rcV(a1 + fl.pcd / 2 * cos(angD * radian), fl.pcd / 2 * sin(angD * radian), zF + 0.001), 0.3 * dB * meter]);
    const pr = (fl.pcd / 2 + Df / 2) / 2;
    q = append(q, rcPart(context, id, "l6", [["cyl", rcV(a1, 0, zF - tf), rcV(a1, 0, zF), Df / 2 * meter]], cuts6,
                         rcV(a1 + pr * cos(angD / 2 * radian), pr * sin(angD / 2 * radian), zF - tf / 2)));

    // ---- mass properties in the zero pose
    const mats = [iron, iron, mat, mat, mat, mat, steel];
    var mass = [];
    var cgz = [];
    var cgs = [];
    var total = 0;
    for (var i = 0; i < 7; i += 1)
    {
        if (!rcNameMat(context, id, q[i], RC_LINK_NAMES[i], mats[i]))
            r.warnings = append(r.warnings, RC_LINK_NAMES[i] ~ ": name or material could not be set (geometry unaffected)");
        const vol = evVolume(context, { "entities" : q[i] }) / meter ^ 3;
        const c = evApproximateCentroid(context, { "entities" : q[i] }) / meter;
        mass = append(mass, vol * mats[i][1]);
        cgz = append(cgz, c[2]);
        cgs = append(cgs, c);
        total += vol * mats[i][1];
    }
    r.mass = mass;
    r.cgs = cgs;
    r.massTotal = total;
    r.mats = mats;
    r.reach = a1 + L2 + L3;
    r.geom = { "a1" : a1, "zB" : zB, "zT0" : zT0, "zJ2" : zJ2, "zJ3" : zJ3, "z4a" : z4a, "zW" : zW, "zF" : zF, "tf" : tf,
               "Df" : Df, "plateR" : 1.15 * rB, "plateT" : tp, "h2" : h2, "L2" : L2, "L3" : L3, "d6" : d6 };

    // ---- torques at full horizontal extension with the actual link masses
    var m2 = impact * mP * (zF - zJ2 + cg[2]);
    for (var i = 2; i < 7; i += 1)
        m2 += mass[i] * (cgz[i] - zJ2);
    var m3 = impact * mP * (zF - zJ3 + cg[2]);
    for (var i = 3; i < 7; i += 1)
        m3 += mass[i] * (cgz[i] - zJ3);
    const m5 = impact * mP * (d6 + cg[2]) + mass[5] * (cgz[5] - zW) + mass[6] * (cgz[6] - zW);
    const k = sf * RC_G * gNet;
    r.Tact = [T[0], k * m2, k * m3, k * m5, k * m5, T[5]];
    var st2 = mP * (zF - zJ2 + cg[2]);
    for (var i = 2; i < 7; i += 1)
        st2 += mass[i] * (cgz[i] - zJ2);
    var st3 = mP * (zF - zJ3 + cg[2]);
    for (var i = 3; i < 7; i += 1)
        st3 += mass[i] * (cgz[i] - zJ3);
    const st5 = mP * (d6 + cg[2]) + mass[5] * (cgz[5] - zW) + mass[6] * (cgz[6] - zW);
    r.Tstatic = [0, RC_G * st2, RC_G * st3, RC_G * st5, RC_G * st5, RC_G * max(cg[0], 0.05) * mP];
    r.Treq = T;
    const sReach = s.spec_reach / meter;
    r.gates = append(r.gates, rcGate("Reach meets requirement", r.reach >= sReach - 0.001, rcF(r.reach, 3) ~ " m", rcF(sReach, 3) ~ " m required",
                                     "Increase the required reach in the spec."));
    for (var j in [1, 2, 4])
        r.gates = append(r.gates, rcGate("J" ~ (j + 1) ~ " torque at full extension", r.Tact[j] <= T[j] * (1 + 1e-6),
                                         rcF(r.Tact[j] / 1000, 2) ~ " kN m", rcF(T[j] / 1000, 2) ~ " kN m derived limit",
                                         "Arm links are heavier than the class estimate: use a lighter link material or raise the spec class."));

    // ---- pose: zero-pose parts -> preview pose
    const ang = [def.j1, def.j2, def.j3, def.j4, def.j5, def.j6];
    const ax = [[rcV(0, 0, 0), vector(0, 0, 1)], [rcV(a1, 0, zJ2), vector(0, 1, 0)], [rcV(a1, 0, zJ3), vector(0, 1, 0)],
                [rcV(a1, 0, z4a), vector(0, 0, 1)], [rcV(a1, 0, zW), vector(0, 1, 0)], [rcV(a1, 0, zF - tf), vector(0, 0, 1)]];
    var M = [identityTransform()];
    for (var j = 0; j < 6; j += 1)
        M = append(M, M[j] * rotationAround(line(ax[j][0], ax[j][1]), ang[j]));
    for (var i = 1; i < 7; i += 1)
        opTransform(context, id + ("pose" ~ i), { "bodies" : q[i], "transform" : M[i] });
    const jMin = s.spec_jointMin;
    const jMax = s.spec_jointMax;
    var outOfRange = [];
    for (var j = 0; j < 6; j += 1)
        if (ang[j] < jMin[j] || ang[j] > jMax[j])
            outOfRange = append(outOfRange, "J" ~ (j + 1));
    if (size(outOfRange) > 0)
        r.warnings = append(r.warnings, "Preview pose outside the spec joint range at " ~ rcJoin(outOfRange, ", "));

    // ---- mate connectors: Jn on the parent link (with range attributes), Jn_C on the child link
    const ref = [vector(1, 0, 0), vector(0, 0, 1), vector(0, 0, 1), vector(1, 0, 0), vector(0, 0, 1), vector(1, 0, 0)];
    const orig = [rcV(0, 0, zT0), rcV(a1, 0, zJ2), rcV(a1, 0, zJ3), rcV(a1, 0, z4a), rcV(a1, 0, zW), rcV(a1, 0, zF - tf)];
    var mcOk = false;
    try silent
    {
        for (var j = 0; j < 6; j += 1)
        {
            const nm = "J" ~ (j + 1);
            for (var side in [0, 1])
            {
                const Mk = M[j + side];
                const cs = coordSystem(Mk * orig[j], Mk.linear * ref[j], Mk.linear * ax[j][1]);
                const mid = id + ("mc" ~ (j + 1) ~ "s" ~ side);
                opMateConnector(context, mid, { "coordSystem" : cs, "owner" : q[j + side] });
                const mq = qCreatedBy(mid, EntityType.BODY);
                setProperty(context, { "entities" : mq, "propertyType" : PropertyType.NAME, "value" : side == 0 ? nm : nm ~ "_C" });
                if (side == 0)
                    setAttribute(context, { "entities" : mq, "name" : "rcJoint", "attribute" : {
                                    "joint" : nm, "parent" : RC_LINK_NAMES[j], "child" : RC_LINK_NAMES[j + 1],
                                    "minDeg" : jMin[j] / degree, "maxDeg" : jMax[j] / degree,
                                    "speedDegS" : s.spec_jointSpeed[j] / (degree / second),
                                    "torqueReqNm" : T[j], "torqueActNm" : r.Tact[j], "poseDeg" : ang[j] / degree } });
            }
        }
        const csF = coordSystem(M[6] * rcV(a1, 0, zF), M[6].linear * vector(1, 0, 0), M[6].linear * vector(0, 0, 1));
        opMateConnector(context, id + "mcFlange", { "coordSystem" : csF, "owner" : q[6] });
        setProperty(context, { "entities" : qCreatedBy(id + "mcFlange", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "TOOL_FLANGE" });
        opMateConnector(context, id + "mcBase", { "coordSystem" : coordSystem(rcV(0, 0, zB), vector(1, 0, 0), vector(0, 0, 1)), "owner" : q[0] });
        setProperty(context, { "entities" : qCreatedBy(id + "mcBase", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "BASE" });
        r.flangeCS = csF;
        mcOk = true;
    }
    if (!mcOk)
        throw regenError("Mate connectors could not be created at the joints.");
    r.pose = ang;
    r.M = M;
    return r;
}

function rcArmPublish(context is Context, r is map)
{
    const Nm = newton * meter;
    const g = r.geom;
    var mass = [];
    var cg = [];
    var ts = [];
    var ta = [];
    for (var i = 0; i < 7; i += 1)
    {
        mass = append(mass, r.mass[i] * kilogram);
        cg = append(cg, r.cgs[i] * meter);
    }
    for (var j = 0; j < 6; j += 1)
    {
        ts = append(ts, r.Tstatic[j] * Nm);
        ta = append(ta, r.Tact[j] * Nm);
    }
    setVariable(context, "arm_linkLength", [g.h2 * meter, g.a1 * meter, g.L2 * meter, g.L3 * meter, g.d6 * meter, g.tf * meter]);
    setVariable(context, "arm_linkMass", mass);
    setVariable(context, "arm_linkCgZero", cg);
    setVariable(context, "arm_massTotal", r.massTotal * kilogram);
    setVariable(context, "arm_reachActual", r.reach * meter);
    setVariable(context, "arm_flangePCD", r.flange.pcd * meter);
    setVariable(context, "arm_flangeBolts", r.flange.n);
    setVariable(context, "arm_flangeBoltDia", r.flange.bolt * millimeter);
    setVariable(context, "arm_flangeSpigotDia", 0.5 * r.flange.pcd * meter);
    setVariable(context, "arm_flangeDia", g.Df * meter);
    setVariable(context, "arm_flangeCS", r.flangeCS);
    setVariable(context, "arm_torqueStatic", ts);
    setVariable(context, "arm_torqueDesign", ta);
    setVariable(context, "arm_geom", { "a1" : g.a1 * meter, "zB" : g.zB * meter, "zJ2" : g.zJ2 * meter, "zJ3" : g.zJ3 * meter, "zW" : g.zW * meter,
                                       "zF" : g.zF * meter, "plateR" : g.plateR * meter, "plateT" : g.plateT * meter });

    var rows = [];
    for (var i = 0; i < 7; i += 1)
        rows = append(rows, { "q" : RC_LINK_NAMES[i], "v" : rcF(r.mass[i], 1) ~ " kg", "l" : r.mats[i][0] ~ ", CG z " ~ rcF(r.cgs[i][2], 3) ~ " m (zero pose)", "s" : "" });
    rows = append(rows, { "q" : "Arm total", "v" : rcF(r.massTotal, 0) ~ " kg", "l" : "", "s" : "" });
    rows = append(rows, { "q" : "Sections", "v" : "upper arm " ~ rcF(r.sections.hU * 1000, 0) ~ " x " ~ rcF(r.sections.bU * 1000, 0) ~ " box, forearm D" ~ rcF(r.sections.dF * 1000, 0) ~ ", wrist D" ~ rcF(r.sections.dW * 1000, 0) ~ " mm",
                          "l" : "sized from spec torques at the fatigue allowable", "s" : "" });
    rows = append(rows, { "q" : "Tool flange", "v" : r.flange.label, "l" : "bolt use " ~ rcF(100 * r.flange.util, 0) ~ " % of 50 % proof (10.9)", "s" : r.flange.util <= 1 ? "PASS" : "FAIL", "fix" : "Wrist moment exceeds the largest flange." });
    for (var j = 0; j < 6; j += 1)
        rows = append(rows, { "q" : "J" ~ (j + 1) ~ " static / design torque", "v" : rcF(r.Tstatic[j] / 1000, 2) ~ " / " ~ rcF(r.Tact[j] / 1000, 2) ~ " kN m",
                              "l" : "derived limit " ~ rcF(r.Treq[j] / 1000, 2) ~ " kN m", "s" : "" });
    for (var gt in r.gates)
        rows = append(rows, { "q" : gt.name, "v" : gt.value, "l" : gt.limit, "s" : gt.ok ? "PASS" : "FAIL", "fix" : gt.fix });
    for (var w in r.warnings)
        rows = append(rows, { "q" : "Warning", "v" : w, "l" : "", "s" : "WARN", "fix" : w });
    setVariable(context, "arm_report", rows);
}

annotation { "Table Type Name" : "Robot Arm Summary" }
export const robotArmTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "arm_report", "Robot Arm Summary", "Six-Axis Robot Arm");
    });

/** Shared table renderer for the *_report variables. */
function rcReportTable(context is Context, varName is string, title is string, featureName is string) returns Table
{
    const rows = try silent(getVariable(context, varName));
    if (rows == undefined)
        return table(title ~ " - add the " ~ featureName ~ " feature", [tableColumnDefinition("s", "Status")], []);
    const cols = [tableColumnDefinition("q", "Item"), tableColumnDefinition("v", "Value"),
                  tableColumnDefinition("l", "Limit / basis"), tableColumnDefinition("s", "Check")];
    var out = [];
    var nFail = 0;
    for (var r in rows)
    {
        var st = r.s;
        var v = r.v;
        if (r.s == "FAIL")
        {
            nFail += 1;
            st = tableCellError("FAIL", r.fix);
            v = tableCellError(r.v, r.fix);
        }
        else if (r.s == "WARN")
            st = tableCellWithInfo("WARN", r.fix);
        out = append(out, tableRow({ "q" : r.q, "v" : v, "l" : r.l, "s" : st }));
    }
    return table(title ~ " - " ~ (nFail == 0 ? "all checks pass" : nFail ~ " check(s) FAIL"), cols, out);
}
