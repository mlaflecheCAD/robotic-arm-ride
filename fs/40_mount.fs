
// ================================================================ 4. MOUNT JOINT

/** Anchor bolts, class 8.8: metric size, tensile stress area mm2. */
const RC_ANCHORS = [[20, 245], [24, 353], [30, 561], [36, 817], [42, 1121], [48, 1473]];
const RC_ANCHOR_PROOF_MPA = 600;
/** Profile-rail guide sizes (catalog-typical, approx.): size mm, static load rating C0 kN. */
const RC_GUIDES = [[25, 45], [35, 90], [45, 150], [55, 220], [65, 340]];
/** Slewing bearings (catalog-typical, approx.): ball-track diameter m, static tilting-moment capacity kN m. */
const RC_SLEW = [[0.6, 80], [0.8, 160], [1.0, 260], [1.25, 420], [1.6, 750], [2.0, 1200], [2.5, 1900]];
const RC_WELD_ALLOW_MPA = 80;         // welded S355 column, fatigue-design allowable (approx.)
const RC_STEEL = ["Structural steel S355", 7850];

/** Read the ee_* outputs; fail with a clear message if Feature 3 is missing. */
function rcReadEE(context is Context) returns map
{
    const m = try silent(getVariable(context, "ee_massLoaded"));
    if (m == undefined)
        throw regenError("No end effector found - add the Ride Seat End Effector feature above this one.");
    return { "mLoad" : m / kilogram, "cg" : getVariable(context, "ee_cg") / meter };
}

annotation { "Feature Type Name" : "Mount Joint", "Feature Type Description" :
        "The joint the arm sits on, chosen by the spec's mounting option: fixed pedestal, linear track (7th axis) with rails and carriage, or turntable with slew bearing. Sized for the overturning moment at full extension with payload and gated on anchor, guide or bearing capacity." }
export const mountJoint = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Mount", "Collapsed By Default" : false }
        {
            annotation { "Name" : "J0 preview position (track: travel from center; turntable: angle)" }
            isReal(definition.j0, { (unitless) : [-1000, 0, 1000] } as RealBoundSpec);
            annotation { "Name" : "Track or turntable max speed (m/s or deg/s)" }
            isReal(definition.j0Speed, { (unitless) : [0.05, 1.0, 180] } as RealBoundSpec);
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
        const a = rcReadArm(context);
        const e = rcReadEE(context);
        const r = rcMountBuild(context, id, definition, s, a, e);
        var failed = [];
        for (var g in r.gates)
            if (!g.ok)
                failed = append(failed, g);
        if (size(failed) > 0 && !definition.studyMode)
        {
            const g = failed[0];
            throw regenError("Check failed - " ~ g.name ~ ": " ~ g.value ~ " (limit " ~ g.limit ~ "). " ~ g.fix);
        }
        rcMountPublish(context, r);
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
            reportFeatureInfo(context, id, r.kind ~ ": overturning " ~ rcF(r.Mot / 1000, 1) ~ " kN m, " ~ r.sizeText ~ "; all checks pass");
    }, {
        "j0" : 0, "j0Speed" : 1.0, "studyMode" : false,
        "promptSummary" : "Mount joint from the spec mounting option (pedestal, linear track, turntable) sized for the overturning moment at full extension with payload; J0 connector; gates on anchors, guides or slew bearing.",
        "promptV1" : "F4: fixed pedestal, linear track (7th axis, rail length and carriage) or turntable (slew bearing); size for overturning moment from arm at full extension with payload, gate on it; J0 at carriage/top plate (no motion attributes for fixed pedestal)."
    });

function rcMountBuild(context is Context, id is Id, def is map, s is map, a is map, e is map) returns map
{
    var r = { "warnings" : [], "gates" : [], "parts" : [] };
    const g = a.arm_geom;
    const zB = g.zB / meter;
    const a1 = g.a1 / meter;
    const zJ2 = g.zJ2 / meter;
    const zF = g.zF / meter;
    const plateR = g.plateR / meter;
    const am = a.arm_linkMass;
    const ac = a.arm_linkCgZero;
    const impact = s.spec_dynFactor;
    const gNet = s.spec_gNet;
    const sf = s.spec_sfTorque;

    // ---- overturning moment at the arm base, arm stretched horizontally with the loaded end effector
    var lev = impact * e.mLoad * (a1 + (zF - zJ2) + e.cg[2]);
    var mArm = 0;
    for (var i = 0; i < 7; i += 1)
    {
        const mi = am[i] / kilogram;
        mArm += mi;
        if (i == 1)
            lev += mi * abs(ac[i][0] / meter);
        else if (i >= 2)
            lev += mi * (a1 + ac[i][2] / meter - zJ2);
    }
    const Mot = sf * RC_G * gNet * lev;
    const V = RC_G * (mArm + e.mLoad);                       // vertical load, gravity only (conservative for uplift)
    r.Mot = Mot;
    r.V = V;
    r.kind = s.spec_mount;
    var parts = [];
    var names = [];

    if (s.spec_mount == "PEDESTAL" || s.spec_mount == "TURNTABLE")
    {
        // column / drum: thin-wall tube t = D/20 sized for bending
        const sig = RC_WELD_ALLOW_MPA * 1e6;
        const Dstr = (Mot / sig / 0.03376) ^ (1 / 3);
        var topZ = zB;
        var D = max(Dstr, 1.4 * plateR);
        var slew = undefined;
        if (s.spec_mount == "TURNTABLE")
        {
            for (var b in RC_SLEW)
            {
                slew = b;
                if (1.5 * Mot <= b[1] * 1000 && b[0] >= 1.6 * plateR)
                    break;
            }
            D = max(D, slew[0]);
            r.gates = append(r.gates, rcGate("Slew bearing tilting moment", 1.5 * Mot <= slew[1] * 1000, rcF(1.5 * Mot / 1000, 1) ~ " kN m (x1.5)",
                                             rcF(slew[1], 0) ~ " kN m, " ~ rcF(slew[0] * 1000, 0) ~ " mm bearing", "Overturning moment exceeds the largest slewing bearing: use a pedestal or reduce the payload."));
            r.slew = slew;
        }
        const t = D / 20;
        const tp = max(0.03, 0.05 * D);
        // anchor bolts on the base plate
        const nA = D < 0.5 ? 8 : 12;
        const pcdA = D + 0.30;
        var anc = RC_ANCHORS[size(RC_ANCHORS) - 1];
        var ancUtil = 0;
        for (var b in RC_ANCHORS)
        {
            anc = b;
            const cap = 0.5 * RC_ANCHOR_PROOF_MPA * b[1];
            ancUtil = (4 * Mot / (nA * pcdA) - V / nA) / cap;
            if (ancUtil <= 1)
                break;
        }
        const dA = anc[0] / 1000;
        const Rbase = pcdA / 2 + 1.5 * dA;
        r.gates = append(r.gates, rcGate("Anchor bolt tension", ancUtil <= 1, rcF(100 * ancUtil, 0) ~ " % of 50 % proof", nA ~ " x M" ~ anc[0] ~ " 8.8 on " ~ rcF(pcdA * 1000, 0) ~ " mm",
                                         "Overturning moment exceeds the largest anchor pattern: widen the base or reduce the payload."));
        const zColTop = s.spec_mount == "TURNTABLE" ? zB - max(0.08, 0.1 * D) - 0.05 : zB - tp;
        r.gates = append(r.gates, rcGate("Mount height available", zColTop - tp > 0.05, rcF(zB, 3) ~ " m to arm base", "room for base plate, " ~ (s.spec_mount == "TURNTABLE" ? "bearing and top plate" : "column and top plate"),
                                         "Raise the J2 height in the spec."));
        const zc = max(zColTop, tp + 0.06);
        var cuts = [];
        if (zc - tp > 0.1)
            cuts = append(cuts, ["cyl", rcV(0, 0, tp), rcV(0, 0, zc), (D / 2 - t) * meter]);
        for (var k = 0; k < nA; k += 1)
        {
            const ang = 2 * PI * (k + 0.5) / nA;
            cuts = append(cuts, ["cyl", rcV(pcdA / 2 * cos(ang * radian), pcdA / 2 * sin(ang * radian), -0.001),
                                 rcV(pcdA / 2 * cos(ang * radian), pcdA / 2 * sin(ang * radian), tp + 0.001), 0.55 * dA * meter]);
        }
        if (s.spec_mount == "PEDESTAL")
        {
            const pcs = [["cyl", rcV(0, 0, 0), rcV(0, 0, tp), Rbase * meter], ["cyl", rcV(0, 0, tp), rcV(0, 0, zc), D / 2 * meter],
                         ["cyl", rcV(0, 0, zc), rcV(0, 0, zB), max(D / 2, plateR) * meter]];
            parts = append(parts, rcPart(context, id, "pd", pcs, cuts, rcV(Rbase - 0.02, 0, tp / 2)));
            names = append(names, "Mount_Pedestal");
            r.sizeText = "column D" ~ rcF(D * 1000, 0) ~ " x " ~ rcF(t * 1000, 0) ~ " mm, " ~ nA ~ " x M" ~ anc[0] ~ " anchors";
        }
        else
        {
            const hb = max(0.08, 0.1 * D);
            const zr = zc;                                          // bearing bottom
            const rm = D / 2;
            const pcs = [["cyl", rcV(0, 0, 0), rcV(0, 0, tp), Rbase * meter], ["cyl", rcV(0, 0, tp), rcV(0, 0, zr), D / 2 * meter],
                         ["cyl", rcV(0, 0, zr), rcV(0, 0, zr + hb), (rm + 0.06) * meter]];
            var cutsB = cuts;
            cutsB = append(cutsB, ["cyl", rcV(0, 0, zr - 0.001), rcV(0, 0, zr + hb + 0.001), (rm - 0.005) * meter]);
            parts = append(parts, rcPart(context, id, "tb", pcs, cutsB, rcV(Rbase - 0.02, 0, tp / 2)));
            names = append(names, "Turntable_Base");
            const pcsT = [["cyl", rcV(0, 0, zr), rcV(0, 0, zr + hb), (rm - 0.006) * meter], ["cyl", rcV(0, 0, zr + hb), rcV(0, 0, zB), max(rm + 0.06, plateR) * meter]];
            const cutsT = [["cyl", rcV(0, 0, zr - 0.001), rcV(0, 0, zr + hb), (rm - 0.006 - 0.08) * meter]];
            parts = append(parts, rcPart(context, id, "tt", pcsT, cutsT, rcV(0, 0, (zr + hb + zB) / 2)));
            names = append(names, "Turntable_Top");
            r.sizeText = rcF(slew[0] * 1000, 0) ~ " mm slewing bearing, drum D" ~ rcF(D * 1000, 0) ~ " mm, " ~ nA ~ " x M" ~ anc[0] ~ " anchors";
            r.j0 = { "kind" : "REVOLUTE", "min" : -360, "max" : 360, "unit" : "deg", "origin" : rcV(0, 0, zr + hb), "z" : vector(0, 0, 1), "x" : vector(1, 0, 0) };
        }
        r.capacityText = s.spec_mount == "TURNTABLE" ? rcF(slew[1], 0) ~ " kN m" : nA ~ " x M" ~ anc[0];
        r.capacity = s.spec_mount == "TURNTABLE" ? slew[1] * 1000 : 0.5 * RC_ANCHOR_PROOF_MPA * anc[1] * nA * pcdA / 4;
        r.tops = [parts[size(parts) - 1]];
    }
    else
    {
        // linear track: two profile rails on bed plates, carriage with four guide blocks and a riser
        const L = s.spec_trackLength / meter;
        const gauge = max(0.6, 2 * plateR);
        var guide = RC_GUIDES[size(RC_GUIDES) - 1];
        var util = 0;
        var Lc = 0;
        var wr = 0;
        for (var gd in RC_GUIDES)
        {
            guide = gd;
            wr = gd[0] / 1000;
            Lc = max(1.2 * gauge, 2 * plateR + 0.1);
            const spacing = min(gauge, Lc - 2.4 * wr);
            const Rblk = Mot / spacing / 2 + V / 4;
            util = 3 * Rblk / (gd[1] * 1000);
            if (util <= 1)
                break;
        }
        const tb = 0.03;
        const hr = 0.8 * wr;
        const hk = 0.7 * wr;
        const tcar = 0.04;
        const zTopCar = tb + hr + hk + tcar;
        r.gates = append(r.gates, rcGate("Guide block load (static safety 3)", util <= 1, rcF(100 * util, 0) ~ " % of C0/3", "size " ~ guide[0] ~ " guide, C0 " ~ guide[1] ~ " kN",
                                         "Overturning moment exceeds the largest guide: widen the gauge or reduce the payload."));
        r.gates = append(r.gates, rcGate("Mount height available", zTopCar <= zB + 0.001, rcF(zB, 3) ~ " m to arm base", rcF(zTopCar, 3) ~ " m rail + carriage stack",
                                         "Raise the J2 height in the spec."));
        const travel = max(L / 2 - Lc / 2, 0);
        r.gates = append(r.gates, rcGate("Track longer than carriage", L > Lc + 0.2, rcF(L, 2) ~ " m", "carriage " ~ rcF(Lc, 2) ~ " m + 0.2 m", "Lengthen the track in the spec."));
        const x0 = min(max(def.j0, -travel), travel);
        if (abs(def.j0 - x0) > 1e-6)
            r.warnings = append(r.warnings, "J0 preview position clamped to the travel of +/- " ~ rcF(travel, 2) ~ " m");
        var rail = [];
        for (var sg in [-1, 1])
        {
            rail = append(rail, ["box", rcV(-L / 2, sg * gauge / 2 - 1.5 * wr, 0), rcV(L / 2, sg * gauge / 2 + 1.5 * wr, tb)]);
            rail = append(rail, ["box", rcV(-L / 2, sg * gauge / 2 - wr / 2, tb), rcV(L / 2, sg * gauge / 2 + wr / 2, tb + hr)]);
        }
        rail = append(rail, ["box", rcV(-L / 2, -gauge / 2, 0), rcV(-L / 2 + 0.15, gauge / 2, tb)]);
        rail = append(rail, ["box", rcV(L / 2 - 0.15, -gauge / 2, 0), rcV(L / 2, gauge / 2, tb)]);
        parts = append(parts, rcPart(context, id, "rl", rail, [], rcV(-L / 2 + 0.07, 0, tb / 2)));
        names = append(names, "Track_Rails");
        var car = [];
        for (var sx in [-1, 1])
            for (var sy in [-1, 1])
                car = append(car, ["box", rcV(x0 + sx * (Lc / 2 - 1.2 * wr) - 1.2 * wr, sy * gauge / 2 - 1.1 * wr, tb + hr),
                                   rcV(x0 + sx * (Lc / 2 - 1.2 * wr) + 1.2 * wr, sy * gauge / 2 + 1.1 * wr, tb + hr + hk)]);
        car = append(car, ["box", rcV(x0 - Lc / 2, -(gauge / 2 + 1.1 * wr), tb + hr + hk), rcV(x0 + Lc / 2, gauge / 2 + 1.1 * wr, zTopCar)]);
        if (zB - zTopCar > 0.005)
            car = append(car, ["cyl", rcV(x0, 0, zTopCar), rcV(x0, 0, zB), plateR * meter]);
        parts = append(parts, rcPart(context, id, "cr", car, [], rcV(x0, 0, zTopCar - tcar / 2)));
        names = append(names, "Track_Carriage");
        r.sizeText = rcF(L, 1) ~ " m track, gauge " ~ rcF(gauge * 1000, 0) ~ " mm, size " ~ guide[0] ~ " guides";
        r.capacityText = "4 x C0 " ~ guide[1] ~ " kN";
        r.capacity = guide[1] * 1000 / 3 * min(gauge, Lc - 2.4 * wr) * 2;
        r.j0 = { "kind" : "SLIDER", "min" : -travel, "max" : travel, "unit" : "m", "origin" : rcV(0, 0, zTopCar), "z" : vector(1, 0, 0), "x" : vector(0, 1, 0), "pose" : x0 };
        r.tops = [parts[1]];
        if (abs(x0) > 0)
            r.warnings = append(r.warnings, "Arm is modeled at the track center; the carriage preview is at " ~ rcF(x0, 2) ~ " m");
    }

    // ---- names, materials, masses
    var mMount = 0;
    for (var i = 0; i < size(parts); i += 1)
    {
        if (!rcNameMat(context, id, parts[i], names[i], RC_STEEL))
            r.warnings = append(r.warnings, names[i] ~ ": name or material could not be set (geometry unaffected)");
        const m = evVolume(context, { "entities" : parts[i] }) / meter ^ 3 * RC_STEEL[1];
        r.parts = append(r.parts, { "name" : names[i], "mass" : m });
        mMount += m;
    }
    r.mMount = mMount;

    // ---- connectors: MOUNT_TOP (arm BASE fastens here), J0 on the carriage / top plate, J0_BASE on the fixed part
    var ok = false;
    try silent
    {
        const top = r.tops[0];
        const xTop = (r.j0 != undefined && r.j0.kind == "SLIDER") ? r.j0.pose : 0;
        opMateConnector(context, id + "mcTop", { "coordSystem" : coordSystem(rcV(xTop, 0, zB), vector(1, 0, 0), vector(0, 0, 1)), "owner" : top });
        setProperty(context, { "entities" : qCreatedBy(id + "mcTop", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "MOUNT_TOP" });
        if (s.spec_mount == "PEDESTAL")
        {
            opMateConnector(context, id + "mcJ0", { "coordSystem" : coordSystem(rcV(0, 0, zB), vector(1, 0, 0), vector(0, 0, 1)), "owner" : top });
            setProperty(context, { "entities" : qCreatedBy(id + "mcJ0", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "J0" });
        }
        else
        {
            const j = r.j0;
            var o = j.origin;
            if (j.kind == "SLIDER")
                o = o + vector(j.pose, 0, 0) * meter;
            opMateConnector(context, id + "mcJ0", { "coordSystem" : coordSystem(o, j.x, j.z), "owner" : top });
            const mq = qCreatedBy(id + "mcJ0", EntityType.BODY);
            setProperty(context, { "entities" : mq, "propertyType" : PropertyType.NAME, "value" : "J0" });
            setAttribute(context, { "entities" : mq, "name" : "rcJoint", "attribute" : {
                            "joint" : "J0", "kind" : j.kind, "parent" : names[0], "child" : names[1], "min" : j.min, "max" : j.max,
                            "unit" : j.unit, "speed" : def.j0Speed, "speedUnit" : j.unit ~ "/s", "overturningNm" : Mot } });
            opMateConnector(context, id + "mcJ0b", { "coordSystem" : coordSystem(j.origin, j.x, j.z), "owner" : parts[0] });
            setProperty(context, { "entities" : qCreatedBy(id + "mcJ0b", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "J0_BASE" });
        }
        ok = true;
    }
    if (!ok)
        throw regenError("Mount mate connectors could not be created.");
    return r;
}

function rcMountPublish(context is Context, r is map)
{
    const Nm = newton * meter;
    setVariable(context, "mount_overturning", r.Mot * Nm);
    setVariable(context, "mount_capacity", r.capacity * Nm);
    setVariable(context, "mount_vertical", r.V * newton);
    setVariable(context, "mount_kind", r.kind);
    setVariable(context, "mount_mass", r.mMount * kilogram);
    if (r.j0 != undefined)
        setVariable(context, "mount_j0Range", r.j0.unit == "m" ? [r.j0.min * meter, r.j0.max * meter] : [r.j0.min * degree, r.j0.max * degree]);
    var rows = [];
    for (var p in r.parts)
        rows = append(rows, { "q" : p.name, "v" : rcF(p.mass, 1) ~ " kg", "l" : RC_STEEL[0], "s" : "" });
    rows = append(rows, { "q" : "Mount type", "v" : r.kind, "l" : r.sizeText, "s" : "" });
    rows = append(rows, { "q" : "Overturning moment (design)", "v" : rcF(r.Mot / 1000, 2) ~ " kN m", "l" : "arm horizontal + loaded end effector, x SF x g-net x impact", "s" : "" });
    rows = append(rows, { "q" : "Vertical load (gravity)", "v" : rcF(r.V / 1000, 2) ~ " kN", "l" : "arm + loaded end effector", "s" : "" });
    rows = append(rows, { "q" : "Capacity basis", "v" : r.capacityText, "l" : "catalog-typical values (approx.); verify with supplier", "s" : "" });
    if (r.j0 != undefined)
        rows = append(rows, { "q" : "J0 " ~ r.j0.kind, "v" : rcF(r.j0.min, 2) ~ " to " ~ rcF(r.j0.max, 2) ~ " " ~ r.j0.unit, "l" : "range stored on the J0 connector", "s" : "" });
    else
        rows = append(rows, { "q" : "J0", "v" : "fixed", "l" : "no motion attributes", "s" : "" });
    for (var gt in r.gates)
        rows = append(rows, { "q" : gt.name, "v" : gt.value, "l" : gt.limit, "s" : gt.ok ? "PASS" : "FAIL", "fix" : gt.fix });
    for (var w in r.warnings)
        rows = append(rows, { "q" : "Warning", "v" : w, "l" : "", "s" : "WARN", "fix" : w });
    setVariable(context, "mount_report", rows);
}

annotation { "Table Type Name" : "Mount Joint" }
export const mountTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "mount_report", "Mount Joint", "Mount Joint");
    });
