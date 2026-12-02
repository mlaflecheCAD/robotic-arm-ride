
// ================================================================ 3. RIDE SEAT END EFFECTOR

/** name, density kg/m3 */
const RC_EE_MATS = { "frame" : ["Structural steel S355", 7850], "shell" : ["FRP glass-fiber laminate", 1850],
                     "restraint" : ["Steel tube 50 x 4 (equivalent density)", 2310], "foot" : ["Aluminum 6061-T6", 2700],
                     "payload" : ["Payload dummy (steel)", 7850] };
const RC_TUBE_R = 0.025;              // restraint tube radius, m
const RC_EE_OFF = -20;                // build offset (m) below the arm, removed when placed on the flange

function lv(x is number, y is number, z is number) returns Vector
{
    return vector(x, y, z + RC_EE_OFF) * meter;
}

/** Read the arm_* outputs; fail with a clear message if Feature 2 is missing. */
function rcReadArm(context is Context) returns map
{
    const cs = try silent(getVariable(context, "arm_flangeCS"));
    if (cs == undefined)
        throw regenError("No robot arm found - add the Six-Axis Robot Arm feature above this one.");
    var a = {};
    for (var n in ["arm_flangeCS", "arm_flangePCD", "arm_flangeBolts", "arm_flangeBoltDia", "arm_flangeSpigotDia", "arm_flangeDia",
                   "arm_linkLength", "arm_linkMass", "arm_linkCgZero", "arm_geom", "arm_massTotal"])
        a[n] = getVariable(context, n);
    return a;
}

/** Tube segment p0 -> p1 (local frame, m), extended by its radius at both ends so joints overlap. */
function rcTube(p0 is Vector, p1 is Vector, r is number) returns array
{
    const d = normalize(p1 - p0);
    const off = vector(0, 0, RC_EE_OFF);
    return ["cyl", (p0 - d * r + off) * meter, (p1 + d * r + off) * meter, r * meter];
}

annotation { "Feature Type Name" : "Ride Seat End Effector", "Feature Type Description" :
        "Ride gondola for the J6 tool flange: flange adapter and frame matching the arm's ISO 9409-1 bolt pattern, seat shells sized to the rider envelope, over-shoulder or lap restraints, footrest. Reports CG, mass and inertia with riders and re-checks the joint torques." }
export const rideSeatEE = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Seat", "Collapsed By Default" : false }
        {
            annotation { "Name" : "Clearance each side of hips" }
            isLength(definition.hipClear, { (meter) : [0.0, 0.025, 0.1] } as LengthBoundSpec);
            annotation { "Name" : "Seat shell thickness" }
            isLength(definition.shellT, { (meter) : [0.003, 0.008, 0.03] } as LengthBoundSpec);
            annotation { "Name" : "Gap between seats" }
            isLength(definition.seatGap, { (meter) : [0.02, 0.10, 0.4] } as LengthBoundSpec);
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
        const r = rcSeatBuild(context, id, definition, s, a);
        var failed = [];
        for (var g in r.gates)
            if (!g.ok)
                failed = append(failed, g);
        if (size(failed) > 0 && !definition.studyMode)
        {
            const g = failed[0];
            throw regenError("Check failed - " ~ g.name ~ ": " ~ g.value ~ " (limit " ~ g.limit ~ "). " ~ g.fix);
        }
        rcSeatPublish(context, r, size(failed) == 0);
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
            reportFeatureInfo(context, id, "End effector " ~ rcF(r.mHw, 0) ~ " kg, loaded " ~ rcF(r.mLoad, 0) ~ " kg, CG " ~ rcF(r.cgF[2], 3) ~
                                           " m from flange; all checks pass");
    }, {
        "hipClear" : 0.025 * meter, "shellT" : 0.008 * meter, "seatGap" : 0.10 * meter, "studyMode" : false,
        "promptSummary" : "Ride seat end effector on the J6 flange: adapter matching the arm bolt pattern, seat shells from the rider envelope, OTS or lap restraint, footrest; CG, mass and inertia with riders fed back as ee_* for the torque check.",
        "promptV1" : "F3: mounts to J6 tool flange; seat shell sized to rider envelope, restraint (over-shoulder or lap per spec), footrest, flange adapter matching F2 bolt pattern; single or dual seat; CG + mass table; ee_* variables; EE_MOUNT connector."
    });

function rcSeatBuild(context is Context, id is Id, def is map, s is map, a is map) returns map
{
    var r = { "warnings" : [], "gates" : [], "parts" : [] };
    const Nm = newton * meter;
    const ride = s.spec_app == "RIDE";
    const pcd = a.arm_flangePCD / meter;
    const nB = a.arm_flangeBolts;
    const dB = a.arm_flangeBoltDia / meter;
    const Df = a.arm_flangeDia / meter;
    const tfArm = a.arm_linkLength[5] / meter;
    const ta = max(0.03, 2 * dB);
    const hs = 0.4 * tfArm;

    // local frame: X forward along the tool axis, Y lateral, Z up (= -x of the flange frame); flange face at X = 0
    var pieces = [["cyl", lv(0, 0, 0), lv(ta, 0, 0), Df / 2 * meter], ["cyl", lv(-hs, 0, 0), lv(0, 0, 0), 0.25 * pcd * meter]];
    var cuts = [];
    for (var k = 0; k < nB; k += 1)
    {
        const ang = 2 * PI * k / nB;
        const py = pcd / 2 * sin(ang * radian);                // flange frame (x, y) -> local (Y = y, Z = -x)
        const pz = -pcd / 2 * cos(ang * radian);
        cuts = append(cuts, ["cyl", lv(-0.001, py, pz), lv(ta + 0.001, py, pz), 0.55 * dB * meter]);
    }
    var parts = [];
    var mats = [];
    var names = [];
    if (!ride)
    {
        // industrial: adapter plate + payload dummy at the spec CG
        parts = append(parts, rcPart(context, id, "ad", pieces, cuts, lv(ta / 2, 0, 0)));
        mats = append(mats, RC_EE_MATS.frame);
        names = append(names, "Flange_Adapter");
        const mAd = evVolume(context, { "entities" : parts[0] }) / meter ^ 3 * RC_EE_MATS.frame[1];
        const mPay = max(s.spec_payloadStatic / kilogram - mAd, 0.1);
        const side = (mPay / RC_EE_MATS.payload[1]) ^ (1 / 3);
        const cgZ = max(s.spec_eeCgEst[2] / meter, ta + side / 2);
        parts = append(parts, rcPart(context, id, "py", [["box", lv(cgZ - side / 2, -side / 2, -side / 2), lv(cgZ + side / 2, side / 2, side / 2)]], [],
                                     lv(cgZ, 0, 0)));
        mats = append(mats, RC_EE_MATS.payload);
        names = append(names, "Payload_Dummy");
        r.riders = [];
    }
    else
    {
        const env = s.spec_riderEnvelope;
        const nSeat = s.spec_riders;
        const tS = def.shellT / meter;
        const wI = env.seatWidth / meter + 2 * def.hipClear / meter;
        const wO = wI + 2 * tS;
        const dI = env.seatDepth / meter;
        const hB = env.sitHeight / meter + 0.05;               // backrest incl. headrest (required above 1.5 g +Gx)
        const shH = env.shoulderHeight / meter;
        const pitch = wO + def.seatGap / meter;
        const span = nSeat * pitch;
        const Lbm = 0.10;
        const sB = max(0.6 * Df, 0.15);
        const tW = max(0.006, 0.05 * sB);
        const Xb = ta + Lbm + 0.10;                             // seat back plane
        const zPan = -0.30;                                     // seated rider CG near the tool axis
        // frame: adapter + boom tube + cross-beam tube (one steel weldment)
        pieces = append(pieces, ["box", lv(ta, -sB / 2, -sB / 2), lv(ta + Lbm, sB / 2, sB / 2)]);
        pieces = append(pieces, ["box", lv(ta + Lbm, -span / 2, -0.07), lv(Xb, span / 2, 0.07)]);
        cuts = append(cuts, ["box", lv(ta + tW, -sB / 2 + tW, -sB / 2 + tW), lv(ta + Lbm, sB / 2 - tW, sB / 2 - tW)]);
        cuts = append(cuts, ["box", lv(ta + Lbm + tW, -span / 2 + tW, -0.07 + tW), lv(Xb - tW, span / 2 - tW, 0.07 - tW)]);
        parts = append(parts, rcPart(context, id, "ad", pieces, cuts, lv(ta / 2, 0, 0)));
        mats = append(mats, RC_EE_MATS.frame);
        names = append(names, "Flange_Adapter");
        var riders = [];
        for (var i = 0; i < nSeat; i += 1)
        {
            const yi = (i - (nSeat - 1) / 2) * pitch;
            const tag = "s" ~ i;
            const sh = [["box", lv(Xb, yi - wO / 2, zPan - tS), lv(Xb + tS, yi + wO / 2, zPan + hB)],
                        ["box", lv(Xb, yi - wO / 2, zPan - tS), lv(Xb + dI, yi + wO / 2, zPan)],
                        ["box", lv(Xb, yi - wO / 2, zPan), lv(Xb + 0.6 * dI, yi - wO / 2 + tS, zPan + 0.30)],
                        ["box", lv(Xb, yi + wO / 2 - tS, zPan), lv(Xb + 0.6 * dI, yi + wO / 2, zPan + 0.30)],
                        ["box", lv(Xb, yi - 0.16 - tS, zPan + 0.72), lv(Xb + 0.15, yi - 0.16, zPan + hB)],
                        ["box", lv(Xb, yi + 0.16, zPan + 0.72), lv(Xb + 0.15, yi + 0.16 + tS, zPan + hB)]];
            parts = append(parts, rcPart(context, id, tag, sh, [], lv(Xb + tS / 2, yi, zPan + 0.5)));
            mats = append(mats, RC_EE_MATS.shell);
            names = append(names, nSeat == 1 ? "Seat_Shell" : "Seat_Shell_" ~ (i + 1));
            var rs = [];
            const tr = RC_TUBE_R;
            if (s.spec_restraint == "LAP")
            {
                const yL = wO / 2 + 0.03;
                for (var sgn in [-1, 1])
                    rs = append(rs, rcTube(vector(Xb + 0.55 * dI, yi + sgn * yL, zPan + 0.02), vector(Xb + 0.42, yi + sgn * yL, zPan + 0.24), tr));
                rs = append(rs, rcTube(vector(Xb + 0.42, yi - yL, zPan + 0.24), vector(Xb + 0.42, yi + yL, zPan + 0.24), tr));
                rs = append(rs, ["box", lv(Xb + 0.39, yi - 0.12, zPan + 0.20), lv(Xb + 0.47, yi + 0.12, zPan + 0.28)]);
                parts = append(parts, rcPart(context, id, "r" ~ i, rs, [], lv(Xb + 0.42, yi, zPan + 0.24)));
            }
            else
            {
                const ya = env.shoulderBreadth / meter / 2 - 0.07;
                rs = append(rs, rcTube(vector(Xb + 0.06, yi - ya, zPan + hB + 0.04), vector(Xb + 0.06, yi + ya, zPan + hB + 0.04), tr));
                for (var sgn in [-1, 1])
                {
                    const p0 = vector(Xb + 0.06, yi + sgn * ya, zPan + hB + 0.04);
                    const p1 = vector(Xb + 0.28, yi + sgn * ya, zPan + shH + 0.05);
                    const p2 = vector(Xb + 0.40, yi + sgn * ya, zPan + 0.22);
                    rs = append(rs, rcTube(p0, p1, tr));
                    rs = append(rs, rcTube(p1, p2, tr));
                }
                rs = append(rs, rcTube(vector(Xb + 0.40, yi - ya, zPan + 0.22), vector(Xb + 0.40, yi + ya, zPan + 0.22), tr));
                rs = append(rs, ["box", lv(Xb + 0.37, yi - 0.12, zPan + 0.18), lv(Xb + 0.45, yi + 0.12, zPan + 0.26)]);
                parts = append(parts, rcPart(context, id, "r" ~ i, rs, [], lv(Xb + 0.40, yi, zPan + 0.22)));
            }
            mats = append(mats, RC_EE_MATS.restraint);
            names = append(names, (s.spec_restraint == "LAP" ? "Restraint_LapBar" : "Restraint_OTS") ~ (nSeat == 1 ? "" : "_" ~ (i + 1)));
            riders = append(riders, vector(Xb + 0.25, yi, zPan + 0.30));   // seated rider CG (approx.)
        }
        const zF0 = zPan - 0.47;
        const xF0 = Xb + dI + 0.02;
        const fp = [["box", lv(xF0, -span / 2, zF0), lv(xF0 + 0.32, span / 2, zF0 + 0.02)],
                    ["box", lv(xF0 + 0.30, -span / 2, zF0 + 0.02), lv(xF0 + 0.32, span / 2, zF0 + 0.10)],
                    ["box", lv(Xb + dI - 0.03, -span / 2 + 0.01, zF0 + 0.01), lv(xF0 + 0.03, -span / 2 + 0.04, zPan - tS)],
                    ["box", lv(Xb + dI - 0.03, span / 2 - 0.04, zF0 + 0.01), lv(xF0 + 0.03, span / 2 - 0.01, zPan - tS)]];
        parts = append(parts, rcPart(context, id, "ft", fp, [], lv(xF0 + 0.16, 0, zF0 + 0.01)));
        mats = append(mats, RC_EE_MATS.foot);
        names = append(names, "Footrest");
        r.riders = riders;
        r.seatInfo = { "wI" : wI, "dI" : dI, "hB" : hB, "pitch" : pitch, "n" : nSeat };
    }

    // ---- mass, CG and inertia in the local frame (parts as boxes, riders as seated boxes; approx.)
    var mHw = 0;
    var mom = vector(0, 0, 0);
    var items = [];
    for (var i = 0; i < size(parts); i += 1)
    {
        if (!rcNameMat(context, id, parts[i], names[i], mats[i]))
            r.warnings = append(r.warnings, names[i] ~ ": name or material could not be set (geometry unaffected)");
        const m = evVolume(context, { "entities" : parts[i] }) / meter ^ 3 * mats[i][1];
        const c = evApproximateCentroid(context, { "entities" : parts[i] }) / meter - vector(0, 0, RC_EE_OFF);
        const bb = evBox3d(context, { "topology" : parts[i] });
        const ext = (bb.maxCorner - bb.minCorner) / meter;
        items = append(items, { "m" : m, "c" : c, "ext" : ext });
        r.parts = append(r.parts, { "name" : names[i], "mass" : m, "mat" : mats[i][0] });
        mHw += m;
        mom += c * m;
    }
    const mR = s.spec_riderMass / kilogram;
    var mLoad = mHw;
    var momL = mom;
    for (var p in r.riders)
    {
        items = append(items, { "m" : mR, "c" : p, "ext" : vector(0.45, 0.42, 0.75) });
        mLoad += mR;
        momL += p * mR;
    }
    const cgL = momL / mLoad;
    var I = [0, 0, 0];
    for (var it in items)
    {
        const d = it.c - cgL;
        const e = it.ext;
        I[0] += it.m * ((e[1] * e[1] + e[2] * e[2]) / 12 + d[1] * d[1] + d[2] * d[2]);
        I[1] += it.m * ((e[0] * e[0] + e[2] * e[2]) / 12 + d[0] * d[0] + d[2] * d[2]);
        I[2] += it.m * ((e[0] * e[0] + e[1] * e[1]) / 12 + d[0] * d[0] + d[1] * d[1]);
    }
    // flange frame: x = -Z local, y = Y, z = X
    r.mHw = mHw;
    r.mLoad = mLoad;
    r.cgF = vector(-cgL[2], cgL[1], cgL[0]);
    r.cgHwF = vector(-(mom / mHw)[2], (mom / mHw)[1], (mom / mHw)[0]);
    r.inertiaF = [I[2], I[1], I[0]];

    // ---- torque re-check with the actual end effector
    const g = a.arm_geom;
    const zJ2 = g.zJ2 / meter;
    const zJ3 = g.zJ3 / meter;
    const zW = g.zW / meter;
    const zF = g.zF / meter;
    const d6 = zF - zW;
    const am = a.arm_linkMass;
    const ac = a.arm_linkCgZero;
    const impact = s.spec_dynFactor;
    const kk = s.spec_sfTorque * RC_G * s.spec_gNet;
    const axial = r.cgF[2];
    const perp = sqrt(r.cgF[0] * r.cgF[0] + r.cgF[1] * r.cgF[1]);
    var m2 = impact * mLoad * (zF - zJ2 + axial);
    for (var i = 2; i < 7; i += 1)
        m2 += am[i] / kilogram * (ac[i][2] / meter - zJ2);
    var m3 = impact * mLoad * (zF - zJ3 + axial);
    for (var i = 3; i < 7; i += 1)
        m3 += am[i] / kilogram * (ac[i][2] / meter - zJ3);
    const m5 = impact * mLoad * (d6 + axial) + am[5] / kilogram * (ac[5][2] / meter - zW) + am[6] / kilogram * (ac[6][2] / meter - zW);
    var ecc = mLoad * max(perp, 0.05);
    if (size(r.riders) == 2)
        ecc = max(ecc, mR * abs(r.riders[0][1]) + mHw * max(perp, 0.05));   // one rider aboard a two-seat gondola
    const T = [kk * m2, kk * m3, kk * m5, kk * m5, kk * impact * ecc];
    r.T = T;
    var Treq = [];
    for (var t in s.spec_torqueReq)
        Treq = append(Treq, t / Nm);
    r.Treq = Treq;
    const jn = ["J2", "J3", "J4", "J5", "J6"];
    const ji = [1, 2, 3, 4, 5];
    for (var i = 0; i < 5; i += 1)
        r.gates = append(r.gates, rcGate(jn[i] ~ " torque with actual end effector", T[i] <= Treq[ji[i]] * (1 + 1e-6), rcF(T[i] / 1000, 2) ~ " kN m",
                                         rcF(Treq[ji[i]] / 1000, 2) ~ " kN m derived limit",
                                         i >= 2 ? "End-effector CG offset is too large for the wrist: move the seats toward the flange or lighten the frame."
                                                : "End effector is heavier than the spec estimate: lighten it or raise the seat mass estimate in the spec."));
    r.wristT = [T[2], T[3], T[4]];

    // ---- place on the flange and add EE_MOUNT
    const csF = a.arm_flangeCS;
    const Tw = toWorld(coordSystem(csF.origin, csF.zAxis, -csF.xAxis)) * transform(vector(0, 0, -RC_EE_OFF) * meter);
    opTransform(context, id + "place", { "bodies" : qUnion(parts), "transform" : Tw });
    var ok = false;
    try silent
    {
        opMateConnector(context, id + "mcEE", { "coordSystem" : csF, "owner" : parts[0] });
        setProperty(context, { "entities" : qCreatedBy(id + "mcEE", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "EE_MOUNT" });
        ok = true;
    }
    if (!ok)
        throw regenError("EE_MOUNT mate connector could not be created.");
    r.ride = ride;
    return r;
}

function rcSeatPublish(context is Context, r is map, pass is boolean)
{
    const Nm = newton * meter;
    const kgm2 = kilogram * meter ^ 2;
    setVariable(context, "ee_massHardware", r.mHw * kilogram);
    setVariable(context, "ee_massLoaded", r.mLoad * kilogram);
    setVariable(context, "ee_cg", r.cgF * meter);
    setVariable(context, "ee_cgHardware", r.cgHwF * meter);
    setVariable(context, "ee_inertia", [r.inertiaF[0] * kgm2, r.inertiaF[1] * kgm2, r.inertiaF[2] * kgm2]);
    setVariable(context, "ee_wristTorque", [r.wristT[0] * Nm, r.wristT[1] * Nm, r.wristT[2] * Nm]);
    setVariable(context, "ee_jointTorque", [r.T[0] * Nm, r.T[1] * Nm, r.T[2] * Nm, r.T[3] * Nm, r.T[4] * Nm]);
    setVariable(context, "ee_torquePass", pass);

    var rows = [];
    for (var p in r.parts)
        rows = append(rows, { "q" : p.name, "v" : rcF(p.mass, 1) ~ " kg", "l" : p.mat, "s" : "" });
    rows = append(rows, { "q" : "End effector hardware", "v" : rcF(r.mHw, 1) ~ " kg", "l" : "CG (x, y, z) " ~ rcF(r.cgHwF[0], 3) ~ ", " ~ rcF(r.cgHwF[1], 3) ~ ", " ~ rcF(r.cgHwF[2], 3) ~ " m, flange frame", "s" : "" });
    if (r.ride)
    {
        rows = append(rows, { "q" : "Riders", "v" : size(r.riders) ~ " x design mass", "l" : "seated CG 0.30 m above pan, 0.25 m from back (approx.)", "s" : "" });
        rows = append(rows, { "q" : "Seat inner width / depth / back height", "v" : rcF(r.seatInfo.wI * 1000, 0) ~ " / " ~ rcF(r.seatInfo.dI * 1000, 0) ~ " / " ~ rcF(r.seatInfo.hB * 1000, 0) ~ " mm",
                              "l" : "ANSUR II P95 + clearance; headrest included", "s" : "" });
    }
    rows = append(rows, { "q" : "Loaded mass", "v" : rcF(r.mLoad, 1) ~ " kg", "l" : "", "s" : "" });
    rows = append(rows, { "q" : "Loaded CG (x, y, z)", "v" : rcF(r.cgF[0], 3) ~ ", " ~ rcF(r.cgF[1], 3) ~ ", " ~ rcF(r.cgF[2], 3) ~ " m", "l" : "flange frame, z along tool axis", "s" : "" });
    rows = append(rows, { "q" : "Loaded inertia Ixx / Iyy / Izz", "v" : rcF(r.inertiaF[0], 1) ~ " / " ~ rcF(r.inertiaF[1], 1) ~ " / " ~ rcF(r.inertiaF[2], 1) ~ " kg m2", "l" : "about CG, flange axes (box approx.)", "s" : "" });
    for (var gt in r.gates)
        rows = append(rows, { "q" : gt.name, "v" : gt.value, "l" : gt.limit, "s" : gt.ok ? "PASS" : "FAIL", "fix" : gt.fix });
    for (var w in r.warnings)
        rows = append(rows, { "q" : "Warning", "v" : w, "l" : "", "s" : "WARN", "fix" : w });
    setVariable(context, "ee_report", rows);
}

annotation { "Table Type Name" : "Ride Seat End Effector" }
export const rideSeatTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "ee_report", "Ride Seat End Effector", "Ride Seat End Effector");
    });
