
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

