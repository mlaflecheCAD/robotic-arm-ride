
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
