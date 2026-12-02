FeatureScript 3083;
import(path : "onshape/std/geometry.fs", version : "3083.0");

/*
 * 6-AXIS ROBOTIC ARM RIDE - RC-500 SAFETY FENCE (fabricated)
 *   rideSafetyFence : perimeter guard around the ride's space. Auto-sized: the fence line sits outside the
 *                     required space (gondola envelope over the ride program + rider reach) by the ISO 13857
 *                     safety distance for the chosen infill; panels split each side into equal bays, gates
 *                     replace bays, control stations are checked for access from outside the guard.
 * Basis (verify in the risk assessment):
 *   ISO 10218-2 perimeter guard >= 1400 mm high; ISO 13857:2019 4.4 floor gap <= 180 mm;
 *   ISO 13857 Table 4 (square openings, upper limb) reach-through distance sr;
 *   ISO 13857 Table 2 reach-over distance c (input, 600 mm for a 2000 mm guard);
 *   ISO 14120 guard design (polycarbonate preferred over acrylic for impact); ISO 14119 interlocks with guard locking.
 *
 * CHANGELOG (newest first)
 * v1.0 2026-10-09  rideSafetyFence + Safety Fence table.
 */

export enum FenceInfill
{
    annotation { "Name" : "Welded wire mesh (steel)" }
    MESH,
    annotation { "Name" : "Plexiglass (acrylic PMMA)" }
    PLEXIGLASS,
    annotation { "Name" : "Polycarbonate" }
    POLYCARBONATE
}

export enum FenceMeshDisplay
{
    annotation { "Name" : "Infill part + wire curves (Part Studio detail)" }
    CURVES,
    annotation { "Name" : "Infill part only (fastest)" }
    SHEET
}

export enum FenceSide
{
    annotation { "Name" : "South (-Y)" }
    SOUTH,
    annotation { "Name" : "East (+X)" }
    EAST,
    annotation { "Name" : "North (+Y)" }
    NORTH,
    annotation { "Name" : "West (-X)" }
    WEST
}

/** ISO 13857 Table 4, square openings, upper limb (age 14+): largest opening e (mm) -> safety distance sr (mm); -1 = whole-body access. */
function fnReachThrough(e is number) returns number
{
    for (var r in [[4, 2], [6, 5], [8, 15], [10, 25], [12, 80], [20, 120], [30, 120], [40, 200], [120, 850]])
        if (e <= r[0])
            return r[1];
    return -1;
}

function fnRound(v is number, step is number, up is boolean) returns number
{
    return up ? ceil(v / step - 1e-9) * step : floor(v / step + 1e-9) * step;
}

function fnF(v is number, p is number) returns string
{
    return toString(roundToPrecision(v, p));
}

/** One panel (or gate leaf) at the local origin: x along the fence 0..w, z from z0 to z1, centered on y = 0. Returns the part query. */
function fnPanel(context is Context, id is Id, w is number, z0 is number, z1 is number, definition is map, label is string) returns Query
{
    const t = definition.frameTube / meter;
    const wl = definition.frameWall / meter;
    const M = function(x, y, z) { return vector(x, y, z) * meter; };
    // hollow square-tube frame: solid ring minus core ring
    fCuboid(context, id + "fo", { "corner1" : M(0, -t / 2, z0), "corner2" : M(w, t / 2, z1) });
    fCuboid(context, id + "fi", { "corner1" : M(t, -t, z0 + t), "corner2" : M(w - t, t, z1 - t) });
    opBoolean(context, id + "fr", { "tools" : qCreatedBy(id + "fi", EntityType.BODY), "targets" : qCreatedBy(id + "fo", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
    fCuboid(context, id + "co", { "corner1" : M(wl, -t / 2 + wl, z0 + wl), "corner2" : M(w - wl, t / 2 - wl, z1 - wl) });
    fCuboid(context, id + "ci", { "corner1" : M(t - wl, -t, z0 + t - wl), "corner2" : M(w - t + wl, t, z1 - t + wl) });
    opBoolean(context, id + "cr", { "tools" : qCreatedBy(id + "ci", EntityType.BODY), "targets" : qCreatedBy(id + "co", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
    opBoolean(context, id + "hol", { "tools" : qCreatedBy(id + "co", EntityType.BODY), "targets" : qCreatedBy(id + "fo", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
    const frame = qCreatedBy(id + "fo", EntityType.BODY);
    setProperty(context, { "entities" : frame, "propertyType" : PropertyType.NAME, "value" : label ~ " frame " ~ fnF(w * 1000, 0) ~ " x " ~ fnF((z1 - z0) * 1000, 0) ~ ", " ~ fnF(t * 1000, 0) ~ " x " ~ fnF(t * 1000, 0) ~ " x " ~ fnF(wl * 1000, 1) ~ " SHS" });
    setProperty(context, { "entities" : frame, "propertyType" : PropertyType.MATERIAL, "value" : material("Steel S235, powder coated", 7850 * kilogram / meter ^ 3) });
    setProperty(context, { "entities" : frame, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.95, 0.75, 0.05) });
    // infill
    if (definition.infill == FenceInfill.MESH && definition.meshDisplay == FenceMeshDisplay.CURVES)
    {
        const d = definition.wireDia / meter;
        const pitch = definition.meshOpening / meter + d;
        const nx = floor((w - 2 * t) / pitch);
        const nz = floor((z1 - z0 - 2 * t) / pitch);
        const xa = t + ((w - 2 * t) - nx * pitch) / 2;
        const za = z0 + t + ((z1 - z0 - 2 * t) - nz * pitch) / 2;
        opFitSpline(context, id + "wv", { "points" : [M(xa, -d / 2, z0 + t), M(xa, -d / 2, z1 - t)] });
        opFitSpline(context, id + "wh", { "points" : [M(t, d / 2, za), M(w - t, d / 2, za)] });
        var tv = [];
        var nv = [];
        for (var i = 1; i <= nx; i += 1)
        {
            tv = append(tv, transform(M(i * pitch, 0, 0)));
            nv = append(nv, "v" ~ i);
        }
        var th = [];
        var nh = [];
        for (var i = 1; i <= nz; i += 1)
        {
            th = append(th, transform(M(0, 0, i * pitch)));
            nh = append(nh, "h" ~ i);
        }
        if (size(tv) > 0)
            opPattern(context, id + "pv", { "entities" : qCreatedBy(id + "wv", EntityType.BODY), "transforms" : tv, "instanceNames" : nv });
        if (size(th) > 0)
            opPattern(context, id + "ph", { "entities" : qCreatedBy(id + "wh", EntityType.BODY), "transforms" : th, "instanceNames" : nh });
    }
    // wire curves cannot be inserted into assemblies: the infill is also one thin part (BOM item, shows in assemblies)
    const wires = qUnion([qCreatedBy(id + "wv", EntityType.BODY), qCreatedBy(id + "wh", EntityType.BODY), qCreatedBy(id + "pv", EntityType.BODY), qCreatedBy(id + "ph", EntityType.BODY)]);
    const isMesh = definition.infill == FenceInfill.MESH;
    const th = isMesh ? (definition.meshDisplay == FenceMeshDisplay.CURVES ? 0.5 * definition.wireDia / meter : 2 * definition.wireDia / meter) : definition.sheetThk / meter;
    fCuboid(context, id + "in", { "corner1" : M(t, -th / 2, z0 + t), "corner2" : M(w - t, th / 2, z1 - t) });
    const inq = qCreatedBy(id + "in", EntityType.BODY);
    const nm = isMesh ? ("welded mesh " ~ fnF(definition.meshOpening / millimeter, 0) ~ " x " ~ fnF(definition.meshOpening / millimeter, 0) ~ " x " ~ fnF(definition.wireDia / millimeter, 1) ~ " wire (simplified)") :
        (definition.infill == FenceInfill.PLEXIGLASS ? "acrylic (PMMA) sheet " : "polycarbonate sheet ") ~ fnF(th * 1000, 0) ~ " mm clear";
    setProperty(context, { "entities" : inq, "propertyType" : PropertyType.NAME, "value" : label ~ " infill " ~ fnF((w - 2 * t) * 1000, 0) ~ " x " ~ fnF((z1 - z0 - 2 * t) * 1000, 0) ~ ", " ~ nm });
    setProperty(context, { "entities" : inq, "propertyType" : PropertyType.MATERIAL, "value" : isMesh ? material("Steel wire, black RAL 9005", 7850 * kilogram / meter ^ 3) :
                (definition.infill == FenceInfill.PLEXIGLASS ? material("Acrylic PMMA", 1190 * kilogram / meter ^ 3) : material("Polycarbonate", 1200 * kilogram / meter ^ 3)) });
    setProperty(context, { "entities" : inq, "propertyType" : PropertyType.APPEARANCE, "value" : isMesh ? color(0.12, 0.12, 0.13, definition.meshDisplay == FenceMeshDisplay.CURVES ? 0.15 : 0.55) : color(0.75, 0.88, 0.95, 0.25) });
    return qUnion([frame, inq, wires]);
}

annotation { "Feature Type Name" : "Ride Safety Fence", "Feature Type Description" :
        "Perimeter safety fence (RC-500) auto-sized around the ride's required space with ISO 13857 safety distances: welded mesh or plexiglass / polycarbonate panels, posts with base plates, interlocked gates, and an access check for the control stations." }
export const rideSafetyFence = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Required space (from the ride program)" }
        {
            annotation { "Name" : "Envelope X min" }
            isLength(definition.envXmin, { (meter) : [-30, -4.2, 0] } as LengthBoundSpec);
            annotation { "Name" : "Envelope X max" }
            isLength(definition.envXmax, { (meter) : [0, 4.2, 30] } as LengthBoundSpec);
            annotation { "Name" : "Envelope Y min" }
            isLength(definition.envYmin, { (meter) : [-30, -4.4, 0] } as LengthBoundSpec);
            annotation { "Name" : "Envelope Y max" }
            isLength(definition.envYmax, { (meter) : [0, 4.1, 30] } as LengthBoundSpec);
            annotation { "Name" : "Envelope top (hazard height)" }
            isLength(definition.envTop, { (meter) : [0, 5.0, 20] } as LengthBoundSpec);
            annotation { "Name" : "Rider reach beyond gondola (verify, ASTM F2291 / EN 13814)" }
            isLength(definition.riderReach, { (meter) : [0, 0.8, 2] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Guard (ISO 10218-2 / ISO 13857 / ISO 14120)" }
        {
            annotation { "Name" : "Infill" }
            definition.infill is FenceInfill;
            if (definition.infill == FenceInfill.MESH)
            {
                annotation { "Name" : "Mesh display" }
                definition.meshDisplay is FenceMeshDisplay;
                annotation { "Name" : "Mesh opening (square)" }
                isLength(definition.meshOpening, { (millimeter) : [5, 40, 200] } as LengthBoundSpec);
                annotation { "Name" : "Wire diameter" }
                isLength(definition.wireDia, { (millimeter) : [1, 3, 8] } as LengthBoundSpec);
            }
            else
            {
                annotation { "Name" : "Sheet thickness" }
                isLength(definition.sheetThk, { (millimeter) : [3, 6, 20] } as LengthBoundSpec);
            }
            annotation { "Name" : "Fence height (top above floor)", "UIHint" : ["CAN_BE_TOLERANT"] }
            isLength(definition.fenceHeight, { (meter) : [1.0, 2.0, 3.0] } as LengthBoundSpec);
            annotation { "Name" : "Floor gap" }
            isLength(definition.floorGap, { (millimeter) : [0, 150, 400] } as LengthBoundSpec);
            annotation { "Name" : "Reach-over distance c (ISO 13857 Table 2, verify)" }
            isLength(definition.reachOver, { (meter) : [0, 0.6, 3] } as LengthBoundSpec);
            annotation { "Name" : "Max panel width" }
            isLength(definition.maxPanel, { (meter) : [0.5, 1.5, 3] } as LengthBoundSpec);
            annotation { "Name" : "Size step (round fence up to)" }
            isLength(definition.sizeStep, { (meter) : [0.01, 0.1, 1] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Posts and frames", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Post SHS size", "UIHint" : ["CAN_BE_TOLERANT"] }
            isLength(definition.postSize, { (millimeter) : [30, 60, 150] } as LengthBoundSpec);
            annotation { "Name" : "Post wall" }
            isLength(definition.postWall, { (millimeter) : [1.5, 2.5, 8] } as LengthBoundSpec);
            annotation { "Name" : "Base plate (square)" }
            isLength(definition.basePlate, { (millimeter) : [80, 150, 300] } as LengthBoundSpec);
            annotation { "Name" : "Base plate thickness" }
            isLength(definition.baseThk, { (millimeter) : [5, 10, 25] } as LengthBoundSpec);
            annotation { "Name" : "Anchor hole diameter (4 x)" }
            isLength(definition.anchorHole, { (millimeter) : [6, 14, 30] } as LengthBoundSpec);
            annotation { "Name" : "Panel frame tube" }
            isLength(definition.frameTube, { (millimeter) : [15, 20, 50] } as LengthBoundSpec);
            annotation { "Name" : "Panel frame wall" }
            isLength(definition.frameWall, { (millimeter) : [1, 1.5, 4] } as LengthBoundSpec);
            annotation { "Name" : "Panel to post gap" }
            isLength(definition.postGap, { (millimeter) : [2, 10, 50] } as LengthBoundSpec);
        }
        annotation { "Group Name" : "Gates (interlocked, guard locking)" }
        {
            annotation { "Name" : "Gate 1 side" }
            definition.gate1Side is FenceSide;
            annotation { "Name" : "Gate 1 center (X on N/S sides, Y on E/W sides)" }
            isLength(definition.gate1Pos, { (meter) : [-30, 3.3, 30] } as LengthBoundSpec);
            annotation { "Name" : "Gate 1 clear opening" }
            isLength(definition.gate1Width, { (meter) : [0.6, 1.0, 3] } as LengthBoundSpec);
            annotation { "Name" : "Gate 2", "Default" : true }
            definition.gate2 is boolean;
            if (definition.gate2)
            {
                annotation { "Name" : "Gate 2 side" }
                definition.gate2Side is FenceSide;
                annotation { "Name" : "Gate 2 center (X on N/S sides, Y on E/W sides)" }
                isLength(definition.gate2Pos, { (meter) : [-30, 3.3, 30] } as LengthBoundSpec);
                annotation { "Name" : "Gate 2 clear opening" }
                isLength(definition.gate2Width, { (meter) : [0.6, 1.0, 3] } as LengthBoundSpec);
            }
        }
        annotation { "Group Name" : "Control access check" }
        {
            annotation { "Name" : "Control stations (NAME xmin ymin xmax ymax [N/S/E/W operator side]; ... m, A1 = origin)" }
            definition.controls is string;
            annotation { "Name" : "Station footprint margin" }
            isLength(definition.stationMargin, { (meter) : [0, 0.4, 2] } as LengthBoundSpec);
            annotation { "Name" : "Working clearance in front of stations" }
            isLength(definition.workClear, { (meter) : [0.3, 0.9, 3] } as LengthBoundSpec);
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
        }
    }
    {
        const M = function(x, y, z) { return vector(x, y, z) * meter; };
        const isMesh = definition.infill == FenceInfill.MESH;
        // ---- safety distance and fence line
        const eMm = isMesh ? definition.meshOpening / millimeter : 0;
        const sr = isMesh ? fnReachThrough(eMm) / 1000 : 0;
        if (sr < 0)
            throw regenError("Mesh opening " ~ fnF(eMm, 0) ~ " mm allows whole-body access (ISO 13857 Table 4) - use 120 mm or less.");
        const c = definition.reachOver / meter;
        const off = max(c, sr);
        const reach = definition.riderReach / meter;
        const st = definition.sizeStep / meter;
        const x0 = fnRound(definition.envXmin / meter - reach - off, st, false);
        const x1 = fnRound(definition.envXmax / meter + reach + off, st, true);
        const y0 = fnRound(definition.envYmin / meter - reach - off, st, false);
        const y1 = fnRound(definition.envYmax / meter + reach + off, st, true);
        const H = definition.fenceHeight / meter;
        const g0 = definition.floorGap / meter;
        var warn = [];
        if (H < 1.4)
            warn = append(warn, "fence height " ~ fnF(H * 1000, 0) ~ " mm is below the ISO 10218-2 minimum of 1400 mm");
        if (g0 > 0.18)
            warn = append(warn, "floor gap " ~ fnF(g0 * 1000, 0) ~ " mm exceeds 180 mm (ISO 13857 4.4)");
        if (definition.infill == FenceInfill.PLEXIGLASS)
            warn = append(warn, "acrylic is brittle - ISO 14120 impact resistance favors polycarbonate; check ejection risk");

        // ---- sides (counterclockwise; local y = Z x u points inward)
        const P = 0.0 + definition.postSize / meter;
        const gp = definition.postGap / meter;
        const sides = [
                { "name" : "South", "e" : FenceSide.SOUTH, "o" : [x0, y0], "u" : [1, 0], "L" : x1 - x0 },
                { "name" : "East", "e" : FenceSide.EAST, "o" : [x1, y0], "u" : [0, 1], "L" : y1 - y0 },
                { "name" : "North", "e" : FenceSide.NORTH, "o" : [x1, y1], "u" : [-1, 0], "L" : x1 - x0 },
                { "name" : "West", "e" : FenceSide.WEST, "o" : [x0, y1], "u" : [0, -1], "L" : y1 - y0 }];
        var gates = [[definition.gate1Side, definition.gate1Pos / meter, definition.gate1Width / meter, "Gate 1"]];
        if (definition.gate2)
            gates = append(gates, [definition.gate2Side, definition.gate2Pos / meter, definition.gate2Width / meter, "Gate 2"]);
        var posts = [];
        var bays = []; // [side index, s start, s end, isGate, gate label]
        for (var k = 0; k < 4; k += 1)
        {
            const sd = sides[k];
            var cuts = [];
            for (var g in gates)
            {
                if (g[0] != sd.e)
                    continue;
                // along-side coordinate of the given world X / Y
                const along = (sd.u[0] != 0) ? (g[1] - sd.o[0]) * sd.u[0] : (g[1] - sd.o[1]) * sd.u[1];
                const half = g[2] / 2 + gp + P / 2;
                var a = along - half;
                var b = along + half;
                const lim = P + 0.3;
                if (a < lim || b > sd.L - lim)
                {
                    warn = append(warn, g[3] ~ " did not fit at " ~ fnF(g[1], 2) ~ " m on the " ~ sd.name ~ " side - moved inside the side");
                    const shift = a < lim ? lim - a : (sd.L - lim) - b;
                    a += shift;
                    b += shift;
                }
                cuts = append(cuts, [a, b, g[3]]);
            }
            // break points: corners, gate bays, panels of equal width in between
            var s = 0;
            var segs = [];
            for (var cu in cuts)
            {
                segs = append(segs, [s, cu[0], false, ""]);
                segs = append(segs, [cu[0], cu[1], true, cu[2]]);
                s = cu[1];
            }
            segs = append(segs, [s, sd.L, false, ""]);
            for (var sg in segs)
            {
                if (sg[2])
                {
                    bays = append(bays, [k, sg[0], sg[1], true, sg[3]]);
                    continue;
                }
                const len = sg[1] - sg[0];
                if (len < 1e-6)
                    continue;
                const n = max(1, ceil(len / (definition.maxPanel / meter) - 1e-9));
                for (var i = 0; i < n; i += 1)
                    bays = append(bays, [k, sg[0] + len * i / n, sg[0] + len * (i + 1) / n, false, ""]);
            }
        }
        const sidePt = function(k, s) { return [sides[k].o[0] + sides[k].u[0] * s, sides[k].o[1] + sides[k].u[1] * s]; };
        for (var b in bays)
        {
            const p = sidePt(b[0], b[1]);
            var dup = false;
            for (var q in posts)
                if (abs(q[0] - p[0]) < 1e-6 && abs(q[1] - p[1]) < 1e-6)
                    dup = true;
            if (!dup)
                posts = append(posts, p);
        }

        // ---- post: SHS + base plate with 4 anchor holes, built once at the origin then patterned
        const pw = definition.postWall / meter;
        const bp = definition.basePlate / meter;
        const bt = definition.baseThk / meter;
        fCuboid(context, id + "po", { "corner1" : M(-P / 2, -P / 2, bt), "corner2" : M(P / 2, P / 2, H) });
        fCuboid(context, id + "pi", { "corner1" : M(-P / 2 + pw, -P / 2 + pw, bt), "corner2" : M(P / 2 - pw, P / 2 - pw, H + 0.01) });
        opBoolean(context, id + "ps", { "tools" : qCreatedBy(id + "pi", EntityType.BODY), "targets" : qCreatedBy(id + "po", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        fCuboid(context, id + "pc", { "corner1" : M(-P / 2, -P / 2, H - 0.003), "corner2" : M(P / 2, P / 2, H) });  // welded cap plate
        fCuboid(context, id + "bp", { "corner1" : M(-bp / 2, -bp / 2, 0), "corner2" : M(bp / 2, bp / 2, bt) });
        const ha = (bp / 2 + P / 2) / 2;
        var holes = [];
        for (var sx in [-1, 1])
            for (var sy in [-1, 1])
            {
                const hid = id + ("ah" ~ (sx + 1) ~ (sy + 1));
                fCylinder(context, hid, { "topCenter" : M(sx * ha, sy * ha, bt + 0.001), "bottomCenter" : M(sx * ha, sy * ha, -0.001), "radius" : definition.anchorHole / 2 });
                holes = append(holes, qCreatedBy(hid, EntityType.BODY));
            }
        opBoolean(context, id + "bh", { "tools" : qUnion(holes), "targets" : qCreatedBy(id + "bp", EntityType.BODY), "operationType" : BooleanOperationType.SUBTRACTION });
        opBoolean(context, id + "pu", { "tools" : qUnion([qCreatedBy(id + "po", EntityType.BODY), qCreatedBy(id + "pc", EntityType.BODY), qCreatedBy(id + "bp", EntityType.BODY)]), "operationType" : BooleanOperationType.UNION });
        const post0 = qUnion(evaluateQuery(context, qContainsPoint(qAllModifiableSolidBodies(), M(0, 0, bt / 2))));
        setProperty(context, { "entities" : post0, "propertyType" : PropertyType.NAME, "value" : "RC-510 Fence post " ~ fnF(P * 1000, 0) ~ " x " ~ fnF(P * 1000, 0) ~ " x " ~ fnF(pw * 1000, 1) ~ " SHS x " ~ fnF(H * 1000, 0) ~ ", base plate " ~ fnF(bp * 1000, 0) ~ " x " ~ fnF(bt * 1000, 0) });
        setProperty(context, { "entities" : post0, "propertyType" : PropertyType.MATERIAL, "value" : material("Steel S235, powder coated", 7850 * kilogram / meter ^ 3) });
        setProperty(context, { "entities" : post0, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.95, 0.75, 0.05) });
        var tp = [];
        var np = [];
        for (var i = 1; i < size(posts); i += 1)
        {
            tp = append(tp, transform(M(posts[i][0] - posts[0][0], posts[i][1] - posts[0][1], 0)));
            np = append(np, "post" ~ i);
        }
        opTransform(context, id + "p0", { "bodies" : post0, "transform" : transform(M(posts[0][0], posts[0][1], 0)) });
        opPattern(context, id + "pp", { "entities" : post0, "transforms" : tp, "instanceNames" : np });

        // ---- panels and gate leaves: one master per distinct width, patterned to every bay
        const z0 = g0;
        const z1 = H - 0.02;
        var masters = {};
        var mi = 0;
        var nPanels = 0;
        var gateRows = [];
        for (var b in bays)
        {
            const w = (b[2] - b[1]) - P - 2 * gp;
            const key = (b[3] ? "G" : "P") ~ fnF(w * 1000, 1);
            const sd = sides[b[0]];
            const o = sidePt(b[0], b[1] + P / 2 + gp);
            const u = vector(sd.u[0], sd.u[1], 0);
            const xf = toWorld(coordSystem(M(o[0], o[1], 0), u, vector(0, 0, 1)));
            if (masters[key] == undefined)
            {
                const mid = id + ("m" ~ mi);
                mi += 1;
                var q = fnPanel(context, mid, w, z0, z1, definition, b[3] ? "RC-530 Access gate leaf" : "RC-520 Fence panel");
                if (b[3])
                {
                    // hinges (hinge edge x = 0), latch handle and guard-locking interlock on the outside (local -y)
                    for (var hz in [z0 + 0.2, z1 - 0.2])
                        fCylinder(context, mid + ("hg" ~ round(hz * 1000)), { "topCenter" : M(-gp / 2, 0, hz + 0.05), "bottomCenter" : M(-gp / 2, 0, hz - 0.05), "radius" : 0.011 * meter });
                    fCylinder(context, mid + "hd", { "topCenter" : M(w - 0.08, -0.06, 1.15), "bottomCenter" : M(w - 0.08, -0.06, 0.85), "radius" : 0.0125 * meter });
                    fCuboid(context, mid + "hs1", { "corner1" : M(w - 0.09, -0.06, 1.13), "corner2" : M(w - 0.07, -definition.frameTube / meter / 2, 1.15) });
                    fCuboid(context, mid + "hs2", { "corner1" : M(w - 0.09, -0.06, 0.85), "corner2" : M(w - 0.07, -definition.frameTube / meter / 2, 0.87) });
                    const hq = qUnion([qCreatedBy(mid + "hd", EntityType.BODY), qCreatedBy(mid + "hs1", EntityType.BODY), qCreatedBy(mid + "hs2", EntityType.BODY)]);
                    opBoolean(context, mid + "hu", { "tools" : hq, "operationType" : BooleanOperationType.UNION });
                    const handle = qContainsPoint(qAllModifiableSolidBodies(), M(w - 0.08, -0.06, 1.0));
                    setProperty(context, { "entities" : handle, "propertyType" : PropertyType.NAME, "value" : "RC-531 Gate handle, 25 mm tube, stainless" });
                    setProperty(context, { "entities" : handle, "propertyType" : PropertyType.MATERIAL, "value" : material("Stainless steel 304", 8000 * kilogram / meter ^ 3) });
                    const hinges = qUnion([qCreatedBy(mid + ("hg" ~ round((z0 + 0.2) * 1000)), EntityType.BODY), qCreatedBy(mid + ("hg" ~ round((z1 - 0.2) * 1000)), EntityType.BODY)]);
                    setProperty(context, { "entities" : hinges, "propertyType" : PropertyType.NAME, "value" : "RC-532 Gate hinge, weld-on 22 mm (outward opening)" });
                    setProperty(context, { "entities" : hinges, "propertyType" : PropertyType.MATERIAL, "value" : material("Steel, zinc plated", 7850 * kilogram / meter ^ 3) });
                    // interlock: switch on the latch post, actuator on the leaf
                    fCuboid(context, mid + "il", { "corner1" : M(w + gp + 0.005, -P / 2 - 0.045, 1.0), "corner2" : M(w + gp + P - 0.005, -P / 2 - 0.005, 1.19) });
                    const il = qCreatedBy(mid + "il", EntityType.BODY);
                    setProperty(context, { "entities" : il, "propertyType" : PropertyType.NAME, "value" : "RC-533 Safety interlock switch with guard locking, ISO 14119 type 4 (PL d), escape release inside" });
                    setProperty(context, { "entities" : il, "propertyType" : PropertyType.MATERIAL, "value" : material("Polyamide housing", 1400 * kilogram / meter ^ 3) });
                    setProperty(context, { "entities" : il, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.95, 0.85, 0.1) });
                    fCuboid(context, mid + "ac", { "corner1" : M(w - 0.04, -0.045, 1.07), "corner2" : M(w, -definition.frameTube / meter / 2, 1.12) });
                    const ac = qCreatedBy(mid + "ac", EntityType.BODY);
                    setProperty(context, { "entities" : ac, "propertyType" : PropertyType.NAME, "value" : "RC-534 Interlock actuator (coded), on gate leaf" });
                    setProperty(context, { "entities" : ac, "propertyType" : PropertyType.MATERIAL, "value" : material("Stainless steel 304", 8000 * kilogram / meter ^ 3) });
                    q = qUnion([q, handle, hinges, il, ac]);
                }
                masters[key] = { "q" : qUnion(evaluateQuery(context, q)), "first" : xf, "tf" : [], "names" : [] };
            }
            else
            {
                var m = masters[key];
                m.tf = append(m.tf, xf * inverse(m.first));
                m.names = append(m.names, "i" ~ mi ~ "_" ~ size(m.tf) ~ "_" ~ size(bays));
                masters[key] = m;
            }
            if (b[3])
            {
                const c0 = sidePt(b[0], (b[1] + b[2]) / 2);
                gateRows = append(gateRows, [b[4], sd.name, c0[0], c0[1], w]);
            }
            else
                nPanels += 1;
        }
        var pi = 0;
        for (var ent in masters)
        {
            const m = ent.value;
            opTransform(context, id + ("mt" ~ pi), { "bodies" : m.q, "transform" : m.first });
            if (size(m.tf) > 0)
                opPattern(context, id + ("mp" ~ pi), { "entities" : m.q, "transforms" : m.tf, "instanceNames" : m.names });
            pi += 1;
        }

        // ---- mate connector: ride origin (robot axis A1 at floor) on the first post
        opMateConnector(context, id + "mc", { "coordSystem" : coordSystem(M(0, 0, 0), vector(1, 0, 0), vector(0, 0, 1)), "owner" : qContainsPoint(qAllModifiableSolidBodies(), M(posts[0][0], posts[0][1], bt / 2)) });
        setProperty(context, { "entities" : qCreatedBy(id + "mc", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "ORIGIN" });

        // ---- control access check
        var stations = [];
        var bad = [];
        for (var ent in splitByRegexp(definition.controls, ";"))
        {
            var tok = [];
            for (var t in splitByRegexp(ent, "[ ,]+"))
                if (t != "")
                    tok = append(tok, t);
            if (size(tok) < 3)
                continue;
            // NAME x y [side]  or  NAME xmin ymin xmax ymax [side] (footprint rectangle)
            const fp = size(tok) >= 5;
            const ax = stringToNumber(tok[1]);
            const ay = stringToNumber(tok[2]);
            const bx = fp ? stringToNumber(tok[3]) : ax;
            const by = fp ? stringToNumber(tok[4]) : ay;
            const sx = (ax + bx) / 2;
            const sy = (ay + by) / 2;
            const face = fp ? (size(tok) > 5 ? tok[5] : "") : (size(tok) > 3 ? tok[3] : "");
            const m = definition.stationMargin / meter;
            // clear distance from the footprint to the fence rectangle: positive = fully outside
            const gapOf = function(lx, ly, hx, hy) { return max(max(x0 - hx, lx - x1), max(y0 - hy, ly - y1)); };
            const dOut = gapOf(min(ax, bx), min(ay, by), max(ax, bx), max(ay, by));
            const fd = face == "N" ? [0, 1] : (face == "S" ? [0, -1] : (face == "E" ? [1, 0] : (face == "W" ? [-1, 0] : undefined)));
            var status = "OK";
            var level = 0;
            if (dOut < m)
            {
                status = dOut < 0 ? "INSIDE or across the guard - move outside the fence" : "too close to the fence - move " ~ fnF(m - dOut, 2) ~ " m out";
                level = 2;
                bad = append(bad, tok[0]);
            }
            else
            {
                // working zone in front of the operator side must not reach the fence
                const wc = definition.workClear / meter;
                var wz = [min(ax, bx), min(ay, by), max(ax, bx), max(ay, by)];
                if (fd != undefined)
                    wz = fd[0] > 0 ? [wz[2], wz[1], wz[2] + wc, wz[3]] : (fd[0] < 0 ? [wz[0] - wc, wz[1], wz[0], wz[3]] : (fd[1] > 0 ? [wz[0], wz[3], wz[2], wz[3] + wc] : [wz[0], wz[1] - wc, wz[2], wz[1]]));
                const dz = gapOf(wz[0], wz[1], wz[2], wz[3]);
                if (fd != undefined && dz < 0)
                {
                    status = "outside, but the " ~ fnF(wc, 2) ~ " m working space on the " ~ face ~ " side reaches into the fence";
                    level = 1;
                }
                else
                    status = "OK - " ~ fnF(dOut, 2) ~ " m outside the guard" ~ (fd == undefined ? "" : ", operator side " ~ face);
            }
            stations = append(stations, [tok[0], sx, sy, dOut, status, level]);
        }
        if (size(bad) > 0)
            warn = append(warn, "control stations not accessible from outside the fence: " ~ toString(bad));
        if (size(gateRows) == 0)
            warn = append(warn, "no gate - the guarded space needs at least one interlocked access gate");

        // ---- MBD: post height and size on the first post (single-body planar pairs)
        if (definition.doMbd)
        {
            const pq = qContainsPoint(qAllModifiableSolidBodies(), M(posts[0][0], posts[0][1], bt / 2));
            var top = undefined;
            var bot = undefined;
            var sxa = undefined;
            var sxb = undefined;
            for (var f in evaluateQuery(context, qGeometry(qOwnedByBody(pq, EntityType.FACE), GeometryType.PLANE)))
            {
                const pl = evPlane(context, { "face" : f });
                const zc = pl.origin[2] / meter;
                if (abs(pl.normal[2] - 1) < 1e-6 && abs(zc - H) < 1e-6)
                    top = f;
                if (abs(pl.normal[2] + 1) < 1e-6 && abs(zc) < 1e-6)
                    bot = f;
                const xc = pl.origin[0] / meter - posts[0][0];
                if (abs(abs(pl.normal[0]) - 1) < 1e-6 && abs(xc + P / 2) < 1e-6 && pl.origin[2] / meter > bt + 1e-4)
                    sxa = f;
                if (abs(abs(pl.normal[0]) - 1) < 1e-6 && abs(xc - P / 2) < 1e-6 && pl.origin[2] / meter > bt + 1e-4)
                    sxb = f;
            }
            var missed = [];
            if (top != undefined && bot != undefined)
            {
                try
                {
                    setDimensionedEntities(context, { "parameterId" : "fenceHeight", "queries" : [top, bot], "dimensionType" : FeatureDimensionType.DISTANCE });
                }
                catch
                {
                    missed = append(missed, "fence height");
                }
            }
            else
                missed = append(missed, "fence height");
            if (sxa != undefined && sxb != undefined)
            {
                try
                {
                    setDimensionedEntities(context, { "parameterId" : "postSize", "queries" : [sxa, sxb], "dimensionType" : FeatureDimensionType.DISTANCE });
                }
                catch
                {
                    missed = append(missed, "post size");
                }
            }
            else
                missed = append(missed, "post size");
            if (size(missed) > 0)
                reportFeatureInfo(context, id, "MBD not attached for: " ~ toString(missed));
        }

        setVariable(context, "fence", {
                    "x0" : x0, "x1" : x1, "y0" : y0, "y1" : y1, "H" : H, "g0" : g0, "off" : off, "c" : c, "sr" : sr, "reach" : reach,
                    "infill" : isMesh ? ("welded mesh " ~ fnF(eMm, 0) ~ " mm") : (definition.infill == FenceInfill.PLEXIGLASS ? "plexiglass (acrylic)" : "polycarbonate"),
                    "posts" : size(posts), "panels" : nPanels, "gates" : gateRows, "stations" : stations, "warn" : warn });
        if (size(warn) > 0)
            reportFeatureWarning(context, id, "Safety fence: " ~ warn[0] ~ (size(warn) > 1 ? (" (+" ~ (size(warn) - 1) ~ " more, see Safety Fence table)") : ""));
        else
            reportFeatureInfo(context, id, "Safety fence " ~ fnF(x1 - x0, 2) ~ " x " ~ fnF(y1 - y0, 2) ~ " m, " ~ size(posts) ~ " posts, " ~ nPanels ~ " panels, " ~ size(gateRows) ~ " gates");
    }, {
        "envXmin" : -4.2 * meter, "envXmax" : 4.2 * meter, "envYmin" : -4.4 * meter, "envYmax" : 4.1 * meter, "envTop" : 5.0 * meter, "riderReach" : 0.8 * meter,
        "infill" : FenceInfill.MESH, "meshDisplay" : FenceMeshDisplay.CURVES, "meshOpening" : 40 * millimeter, "wireDia" : 3 * millimeter, "sheetThk" : 6 * millimeter,
        "fenceHeight" : 2.0 * meter, "floorGap" : 150 * millimeter, "reachOver" : 0.6 * meter, "maxPanel" : 1.5 * meter, "sizeStep" : 0.1 * meter,
        "postSize" : 60 * millimeter, "postWall" : 2.5 * millimeter, "basePlate" : 150 * millimeter, "baseThk" : 10 * millimeter, "anchorHole" : 14 * millimeter,
        "frameTube" : 20 * millimeter, "frameWall" : 1.5 * millimeter, "postGap" : 10 * millimeter,
        "gate1Side" : FenceSide.NORTH, "gate1Pos" : 3.3 * meter, "gate1Width" : 1.0 * meter,
        "gate2" : true, "gate2Side" : FenceSide.SOUTH, "gate2Pos" : 3.3 * meter, "gate2Width" : 1.0 * meter,
        "controls" : "CAB -6.5 -4.5 -5.3 -4.0 S; CON -5.9 2.75 -5.46 3.35 W; ES1 4.5 -2.5 4.79 -2.2 E; ES2 4.5 2.5 4.79 2.8 E",
        "stationMargin" : 0.4 * meter, "workClear" : 0.9 * meter, "doMbd" : true,
        "promptSummary" : "RC-500 perimeter safety fence per ISO 10218-2 / ISO 13857 / ISO 14120, auto-sized from the ride's required space, mesh (wires as curves) or plexiglass / polycarbonate, interlocked gates, control stations checked for access.",
        "promptV1" : "Add safety fencing around the design per standard; the wires can just be curves if that makes performance better; there should be a plexiglass option too; it should auto size based on the space required and ensure a door is available and controls are accessible."
    });

