FeatureScript 3083;
import(path : "onshape/std/common.fs", version : "3083.0");

// CHANGELOG (newest first)
//   2026-09-28  Onshape setup: header 3083; attribute key "type" -> "devType" and parameter
//               "size" -> "encSize" (both silently empty the feature list); door holes built before
//               the door mate connectors (non-contiguous "hole" id = Execution error); added the
//               no-input Electrical Library Demo feature.
// =============================================================================
// 6-Axis Robotic Arm Ride copy (2026-10-08): + DISC_3P_63A, CB_3P_32A/10A, CONT_40A_24VDC, PSU_24V_20A, FCPU, FDI_16, FDQ_8, DIDQ_16,
//   ETH_SWITCH_8, TB_10, KEY_2POS; floor-standing 2000 x 1200 x 500 size; optional minH / minW (in) for auto-size.
// Electrical panel family
//   DIN rail          TS35 x 7.5 / x 15 top-hat rail, optional slots (EN 60715 profile)
//   Wire duct         Slotted duct with fingers, open front
//   Electrical device Library part with named pin curves + pin mate connectors,
//                     compatible with Wire connector > Define (Cable/Wire Routing)
//   Electrical cabinet Reads a device list CSV and a from-to CSV, sizes a standard
//                     nVent HOFFMAN wall-mount enclosure, lays out rails and duct,
//                     and blocks regeneration if the from-to list references a
//                     device or pin that does not exist.
// Frame convention: world X = right, world Z = up, world -Y = out of the back panel.
// Local frames: x = along rail/duct, y = across (up on panel), z = out of panel.
// Library data below is generated from model.py so CSVs, schematic and CAD agree.
// =============================================================================

export const DEVICE_LIB = {
    "DISC_3P_25A" : { "desc" : "Rotary disconnect 3P 25 A, HP-rated", "w" : 45, "h" : 85, "d" : 75, "heat" : 2.0, "mount" : "DIN", "top" : ["L1", "L2", "L3"], "bottom" : ["T1", "T2", "T3"] },
    "MPCB_10A" : { "desc" : "Motor protective CB 6.3-10 A + aux 1NO", "w" : 54, "h" : 90, "d" : 97, "heat" : 5.0, "mount" : "DIN", "top" : ["1L1", "3L2", "5L3", "13"], "bottom" : ["2T1", "4T2", "6T3", "14"] },
    "CONT_12A_24VDC" : { "desc" : "Contactor 12 A AC-3, 24 VDC coil, 1NO+1NC aux", "w" : 45, "h" : 85, "d" : 95, "heat" : 3.0, "mount" : "DIN", "top" : ["A1", "1L1", "3L2", "5L3", "13", "21"], "bottom" : ["A2", "2T1", "4T2", "6T3", "14", "22"] },
    "FUSE_CC_2P" : { "desc" : "Fuse holder 2P Class CC", "w" : 36, "h" : 81, "d" : 60, "heat" : 2.0, "mount" : "DIN", "top" : ["1", "3"], "bottom" : ["2", "4"] },
    "CB_1P" : { "desc" : "Supplementary CB 1P", "w" : 18, "h" : 85, "d" : 70, "heat" : 1.0, "mount" : "DIN", "top" : ["1"], "bottom" : ["2"] },
    "PSU_24V_5A" : { "desc" : "Power supply 120 VAC / 24 VDC 5 A", "w" : 40, "h" : 125, "d" : 115, "heat" : 12.0, "mount" : "DIN", "top" : ["L", "N", "PE"], "bottom" : ["V+1", "V+2", "0V1", "0V2"] },
    "XFMR_250VA" : { "desc" : "Control transformer 480:120 VAC 250 VA", "w" : 110, "h" : 100, "d" : 105, "heat" : 12.0, "mount" : "PANEL", "top" : ["H1", "H4"], "bottom" : ["X1", "X2", "GND"] },
    "SAFETY_RLY" : { "desc" : "E-stop safety relay, 2-ch, manual monitored reset", "w" : 22.5, "h" : 100, "d" : 115, "heat" : 2.0, "mount" : "DIN", "top" : ["A1", "S11", "S12", "S21", "S22", "13", "23"], "bottom" : ["A2", "S33", "S34", "14", "24"] },
    "PLC_CPU_14_10" : { "desc" : "PLC CPU 24 VDC, 8 DI / 6 DO used", "w" : 110, "h" : 100, "d" : 80, "heat" : 8.0, "mount" : "DIN", "top" : ["24V", "0V", "DIC", "DI0", "DI1", "DI2", "DI3", "DI4", "DI5", "DI6", "DI7"], "bottom" : ["DOV", "DO0", "DO1", "DO2", "DO3", "DO4", "DO5"] },
    "AI_8CH" : { "desc" : "Analog input 8 ch 4-20 mA", "w" : 45, "h" : 100, "d" : 80, "heat" : 3.0, "mount" : "DIN", "top" : ["I0", "I1", "I2", "I3", "COM"], "bottom" : ["I4", "I5", "I6", "I7"] },
    "AO_4CH" : { "desc" : "Analog output 4 ch 4-20 mA", "w" : 45, "h" : 100, "d" : 80, "heat" : 3.0, "mount" : "DIN", "top" : ["O0", "O1", "24V"], "bottom" : ["O2", "O3", "0V"] },
    "TB_2_5" : { "desc" : "Feed-through terminal 2.5 mm2 (per position)", "w" : 5.2, "h" : 50, "d" : 45, "heat" : 0.05, "mount" : "DIN", "top" : [], "bottom" : [] },
    "TB_PE" : { "desc" : "PE ground terminal (per position)", "w" : 5.2, "h" : 50, "d" : 45, "heat" : 0.0, "mount" : "DIN", "top" : [], "bottom" : [] },
    "ESTOP" : { "desc" : "E-stop 40 mm mushroom, 2NC", "w" : 40, "h" : 40, "d" : 60, "heat" : 0.0, "mount" : "DOOR", "top" : ["11", "21"], "bottom" : ["12", "22"] },
    "PB_NO" : { "desc" : "Pushbutton 22 mm flush, 1NO", "w" : 30, "h" : 30, "d" : 50, "heat" : 0.0, "mount" : "DOOR", "top" : ["13"], "bottom" : ["14"] },
    "PB_NC" : { "desc" : "Pushbutton 22 mm flush, 1NC", "w" : 30, "h" : 30, "d" : 50, "heat" : 0.0, "mount" : "DOOR", "top" : ["11"], "bottom" : ["12"] },
    "LIGHT_24V" : { "desc" : "Pilot light 22 mm LED 24 VDC", "w" : 30, "h" : 30, "d" : 50, "heat" : 0.5, "mount" : "DOOR", "top" : ["X1"], "bottom" : ["X2"] },
    "DISC_3P_63A" : { "desc" : "Rotary disconnect 3P 63 A, door-interlocked, lockable", "w" : 90, "h" : 100, "d" : 90, "heat" : 4.0, "mount" : "DIN", "top" : ["L1", "L2", "L3"], "bottom" : ["T1", "T2", "T3"] },
    "CB_3P_32A" : { "desc" : "Circuit breaker 3P 32 A, curve C, 10 kA", "w" : 54, "h" : 85, "d" : 75, "heat" : 6.0, "mount" : "DIN", "top" : ["1", "3", "5"], "bottom" : ["2", "4", "6"] },
    "CB_3P_10A" : { "desc" : "Circuit breaker 3P 10 A, curve C", "w" : 54, "h" : 85, "d" : 75, "heat" : 3.0, "mount" : "DIN", "top" : ["1", "3", "5"], "bottom" : ["2", "4", "6"] },
    "CONT_40A_24VDC" : { "desc" : "Safety contactor 40 A AC-3, 24 VDC coil, mirror NC aux", "w" : 55, "h" : 110, "d" : 115, "heat" : 5.0, "mount" : "DIN", "top" : ["A1", "1L1", "3L2", "5L3", "13", "21"], "bottom" : ["A2", "2T1", "4T2", "6T3", "14", "22"] },
    "PSU_24V_20A" : { "desc" : "Power supply 3x480 VAC / 24 VDC 20 A, DC OK relay", "w" : 85, "h" : 125, "d" : 125, "heat" : 45.0, "mount" : "DIN", "top" : ["L1", "L2", "L3", "PE"], "bottom" : ["V+1", "V+2", "V+3", "0V1", "0V2", "0V3", "13", "14"] },
    "FCPU" : { "desc" : "Safety PLC F-CPU, PROFINET IO controller, PROFIsafe, SIL 3 / PL e", "w" : 110, "h" : 147, "d" : 129, "heat" : 10.0, "mount" : "DIN", "top" : ["L+", "M", "PE"], "bottom" : [] },
    "FDI_16" : { "desc" : "F-DI 16 x 24 VDC, 4 test pulse sources, PL e", "w" : 35, "h" : 147, "d" : 129, "heat" : 3.5, "mount" : "DIN", "top" : ["L+", "M", "VS1", "VS2", "DI0", "DI1", "DI2", "DI3", "DI4", "DI5", "DI6", "DI7"], "bottom" : ["VS3", "VS4", "DI8", "DI9", "DI10", "DI11", "DI12", "DI13", "DI14", "DI15"] },
    "FDQ_8" : { "desc" : "F-DQ 8 x 24 VDC 2 A, PM switching, PL e", "w" : 35, "h" : 147, "d" : 129, "heat" : 4.0, "mount" : "DIN", "top" : ["L+", "M", "DQ0", "DQ1", "DQ2", "DQ3"], "bottom" : ["DQ4", "DQ5", "DQ6", "DQ7", "M1", "M2"] },
    "DIDQ_16" : { "desc" : "DI 8 / DQ 8 x 24 VDC standard I/O", "w" : 35, "h" : 147, "d" : 129, "heat" : 3.0, "mount" : "DIN", "top" : ["L+", "M", "DI0", "DI1", "DI2", "DI3", "DI4", "DI5", "DI6", "DI7"], "bottom" : ["DQ0", "DQ1", "DQ2", "DQ3", "DQ4", "DQ5", "DQ6", "DQ7"] },
    "ETH_SWITCH_8" : { "desc" : "PROFINET managed switch 8 x RJ45, 24 VDC", "w" : 60, "h" : 125, "d" : 105, "heat" : 6.0, "mount" : "DIN", "top" : ["L+", "M", "PE"], "bottom" : [] },
    "TB_10" : { "desc" : "Feed-through terminal 10 mm2 (per position)", "w" : 10.2, "h" : 60, "d" : 50, "heat" : 0.1, "mount" : "DIN", "top" : [], "bottom" : [] },
    "KEY_2POS" : { "desc" : "Key selector 22 mm, 2 position maintained, 1NO+1NC", "w" : 30, "h" : 30, "d" : 55, "heat" : 0.0, "mount" : "DOOR", "top" : ["13", "21"], "bottom" : ["14", "22"] }
};

// Wall-mount single-door sizes, inches: [H, W, [depths], panelH, panelW]
// Panel = enclosure - 3 in (A{H}P{W}, PNLWM series). Confirm depths against the nVent catalog.
export const HOFFMAN_SIZES = [
    [16, 12, [6, 8], 13, 9],
    [20, 16, [6, 8, 10], 17, 13],
    [20, 20, [8], 17, 17],
    [24, 20, [6, 8, 10, 12], 21, 17],
    [24, 24, [8, 10, 12], 21, 21],
    [30, 24, [8, 10, 12], 27, 21],
    [30, 30, [8, 10, 12], 27, 27],
    [36, 24, [8, 10, 12], 33, 21],
    [36, 30, [8, 10, 12, 16], 33, 27],
    [42, 30, [12], 39, 27],
    [42, 36, [12, 16], 39, 33],
    [48, 36, [12, 16], 45, 33],
    [60, 36, [12, 16], 57, 33],
    [78.74, 47.24, [19.69], 72.8, 43.3]
];

// Nominal insulated OD by AWG (MTW/TEW), mm. Used for duct fill.
const WIRE_OD = { "22" : 1.9, "20" : 2.1, "18" : 2.3, "16" : 2.6, "14" : 3.0, "12" : 3.5, "10" : 4.3, "8" : 5.6 };

const K_ENCL = 5.5;          // W/(m^2 K), painted sheet steel, still air
const WALL_T = 1.9;          // mm, 14 ga
const PANEL_T = 2.66;        // mm, 12 ga
const PANEL_STANDOFF = 16;   // mm, back wall to panel rear face
const TB_PITCH = 5.2;        // mm per terminal
const TB_END = 2.0;          // mm end plate
const DEV_GAP = 5.0;         // mm between devices on a rail
const END_STOP = 10.0;       // mm per end stop
const EDGE_MARGIN = 10.0;    // mm panel edge to duct
const PIN_STUB = 8.0;        // mm pin curve length

const SPARE_BOUNDS = { (unitless) : [0, 0.2, 1] } as RealBoundSpec;
const AMBIENT_BOUNDS = { (unitless) : [-10, 35, 55] } as RealBoundSpec;
const TMAX_BOUNDS = { (unitless) : [30, 50, 70] } as RealBoundSpec;
const FILL_BOUNDS = { (unitless) : [0.1, 0.5, 0.9] } as RealBoundSpec;
const CLEAR_BOUNDS = { (millimeter) : [5, 25, 100] } as LengthBoundSpec;
const DUCT_W_BOUNDS = { (inch) : [0.5, 1.5, 4] } as LengthBoundSpec;
const DUCT_H_BOUNDS = { (inch) : [0.5, 3, 5] } as LengthBoundSpec;
const CAB_DOOR_ANGLE = { (degree) : [0, 0, 120] } as AngleBoundSpec;
const CAB_STAND_ELEV = { (millimeter) : [300, 1000, 1600] } as LengthBoundSpec;
const RAIL_LEN_BOUNDS = { (millimeter) : [20, 500, 2000] } as LengthBoundSpec;
const TB_COUNT_BOUNDS = { (unitless) : [1, 8, 80] } as IntegerBoundSpec;

export enum ElecDeviceType
{
    annotation { "Name" : "Rotary disconnect 3P 25 A" } DISC_3P_25A,
    annotation { "Name" : "Motor protective CB 10 A" } MPCB_10A,
    annotation { "Name" : "Contactor 12 A, 24 VDC coil" } CONT_12A_24VDC,
    annotation { "Name" : "Fuse holder 2P Class CC" } FUSE_CC_2P,
    annotation { "Name" : "Circuit breaker 1P" } CB_1P,
    annotation { "Name" : "Power supply 24 VDC 5 A" } PSU_24V_5A,
    annotation { "Name" : "Control transformer 250 VA" } XFMR_250VA,
    annotation { "Name" : "Safety relay" } SAFETY_RLY,
    annotation { "Name" : "PLC CPU" } PLC_CPU_14_10,
    annotation { "Name" : "Analog input 8 ch" } AI_8CH,
    annotation { "Name" : "Analog output 4 ch" } AO_4CH,
    annotation { "Name" : "Terminal strip" } TB_2_5,
    annotation { "Name" : "PE terminal strip" } TB_PE,
    annotation { "Name" : "E-stop" } ESTOP,
    annotation { "Name" : "Pushbutton NO" } PB_NO,
    annotation { "Name" : "Pushbutton NC" } PB_NC,
    annotation { "Name" : "Pilot light" } LIGHT_24V
}

export enum HoffmanSize
{
    annotation { "Name" : "16 x 12" } S16x12,
    annotation { "Name" : "20 x 16" } S20x16,
    annotation { "Name" : "20 x 20" } S20x20,
    annotation { "Name" : "24 x 20" } S24x20,
    annotation { "Name" : "24 x 24" } S24x24,
    annotation { "Name" : "30 x 24" } S30x24,
    annotation { "Name" : "30 x 30" } S30x30,
    annotation { "Name" : "36 x 24" } S36x24,
    annotation { "Name" : "36 x 30" } S36x30,
    annotation { "Name" : "42 x 30" } S42x30,
    annotation { "Name" : "42 x 36" } S42x36,
    annotation { "Name" : "48 x 36" } S48x36,
    annotation { "Name" : "60 x 36" } S60x36
}

export enum HoffmanDepth
{
    annotation { "Name" : "6 in" } D6,
    annotation { "Name" : "8 in" } D8,
    annotation { "Name" : "10 in" } D10,
    annotation { "Name" : "12 in" } D12,
    annotation { "Name" : "16 in" } D16
}

// -----------------------------------------------------------------------------
// Helpers
// -----------------------------------------------------------------------------
function mm(x is number) returns ValueWithUnits
{
    return x * millimeter;
}

function v3(a, b, c) returns Vector
{
    return vector(a, b, c);
}

/** Axis-aligned box given two opposite corners in a local (axis-aligned) frame. */
function boxL(context is Context, id is Id, cs is CoordSystem, a is Vector, b is Vector)
{
    const p = toWorld(cs, a);
    const q = toWorld(cs, b);
    fCuboid(context, id, {
                "corner1" : vector(min(p[0], q[0]), min(p[1], q[1]), min(p[2], q[2])),
                "corner2" : vector(max(p[0], q[0]), max(p[1], q[1]), max(p[2], q[2]))
            });
}

function cellStr(row is array, i is number) returns string
{
    if (i >= size(row) || row[i] == undefined)
        return "";
    return toString(row[i]);
}

function cellNum(row is array, i is number, dflt is number) returns number
{
    const s = cellStr(row, i);
    if (s == "")
        return dflt;
    const n = stringToNumber(s);
    return n == undefined ? dflt : n;
}

function isTerminalType(key is string) returns boolean
{
    return key == "TB_2_5" || key == "TB_PE" || key == "TB_10";
}

function devicePins(key is string, qty is number) returns array
{
    if (isTerminalType(key))
    {
        var pins = [];
        for (var i = 1; i <= qty; i += 1)
            pins = append(pins, toString(i));
        for (var i = 1; i <= qty; i += 1)
            pins = append(pins, toString(i) ~ "F");
        return pins;
    }
    return concatenateArrays([DEVICE_LIB[key].top, DEVICE_LIB[key].bottom]);
}

function deviceWidth(key is string, qty is number) returns number
{
    return isTerminalType(key) ? TB_PITCH * qty + TB_END : DEVICE_LIB[key].w;
}

function joinStrings(items is array, sep is string) returns string
{
    var s = "";
    for (var i = 0; i < size(items); i += 1)
        s = (i == 0) ? items[i] : s ~ sep ~ items[i];
    return s;
}

// -----------------------------------------------------------------------------
// Builders (exported so other studios can reuse them)
// -----------------------------------------------------------------------------

/** TS35 top-hat rail. cs origin at rail start on the mounting surface, x along rail, z out. */
export function buildDinRail(context is Context, id is Id, cs is CoordSystem, length is ValueWithUnits,
    deep is boolean, slotted is boolean) returns Query
{
    const t = mm(1);
    const hgt = deep ? mm(15) : mm(7.5);
    const hb = mm(13.5);  // half of 27 mm crown
    const ht = mm(17.5);  // half of 35 mm flange width
    const z0 = 0 * meter;
    boxL(context, id + "p" + "base", cs, v3(z0, -hb, z0), v3(length, hb, t));
    boxL(context, id + "p" + "wall1", cs, v3(z0, -hb, z0), v3(length, -hb + t, hgt));
    boxL(context, id + "p" + "wall2", cs, v3(z0, hb - t, z0), v3(length, hb, hgt));
    boxL(context, id + "p" + "fl1", cs, v3(z0, -ht, hgt - t), v3(length, -hb + t, hgt));
    boxL(context, id + "p" + "fl2", cs, v3(z0, hb - t, hgt - t), v3(length, ht, hgt));
    opBoolean(context, id + "union", {
                "tools" : qCreatedBy(id + "p", EntityType.BODY),
                "operationType" : BooleanOperationType.UNION
            });
    if (slotted)
    {
        const pitch = mm(36);   // typical slotted rail: 25 x 5.2 mm slots
        const sl = mm(25);
        const sw = mm(2.6);
        const n = floor(length / pitch - 0.3);
        if (n >= 1)
        {
            const start = (length - (n - 1) * pitch - sl) / 2;
            boxL(context, id + "slot", cs, v3(start, -sw, -mm(1)), v3(start + sl, sw, t + mm(1)));
            var tools = qCreatedBy(id + "slot", EntityType.BODY);
            if (n > 1)
            {
                var transforms = [];
                var names = [];
                for (var i = 1; i < n; i += 1)
                {
                    transforms = append(transforms, transform(cs.xAxis * (pitch * i)));
                    names = append(names, "s" ~ toString(i));
                }
                opPattern(context, id + "slotPat", {
                            "entities" : tools,
                            "transforms" : transforms,
                            "instanceNames" : names
                        });
                tools = qUnion([tools, qCreatedBy(id + "slotPat", EntityType.BODY)]);
            }
            opBoolean(context, id + "slotCut", {
                        "tools" : tools,
                        "targets" : qCreatedBy(id + "p", EntityType.BODY),
                        "operationType" : BooleanOperationType.SUBTRACTION
                    });
        }
    }
    return qCreatedBy(id + "p", EntityType.BODY);
}

/** Slotted wire duct, open front. cs origin at duct start on the panel, centerline; x along duct, z out. */
export function buildWireDuct(context is Context, id is Id, cs is CoordSystem, length is ValueWithUnits,
    width is ValueWithUnits, height is ValueWithUnits, wall is ValueWithUnits,
    pitch is ValueWithUnits, slotW is ValueWithUnits, baseSolid is ValueWithUnits) returns Query
{
    const hw = width / 2;
    const z0 = 0 * meter;
    boxL(context, id + "body", cs, v3(z0, -hw, z0), v3(length, hw, height));
    boxL(context, id + "inner", cs, v3(-mm(1), -hw + wall, wall), v3(length + mm(1), hw - wall, height + mm(1)));
    opBoolean(context, id + "hollow", {
                "tools" : qCreatedBy(id + "inner", EntityType.BODY),
                "targets" : qCreatedBy(id + "body", EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    const n = floor((length - pitch) / pitch);
    if (n >= 1)
    {
        const start = (length - (n - 1) * pitch - slotW) / 2;
        boxL(context, id + "slot", cs, v3(start, -hw - mm(1), baseSolid), v3(start + slotW, hw + mm(1), height + mm(1)));
        var tools = qCreatedBy(id + "slot", EntityType.BODY);
        if (n > 1)
        {
            var transforms = [];
            var names = [];
            for (var i = 1; i < n; i += 1)
            {
                transforms = append(transforms, transform(cs.xAxis * (pitch * i)));
                names = append(names, "f" ~ toString(i));
            }
            opPattern(context, id + "slotPat", { "entities" : tools, "transforms" : transforms, "instanceNames" : names });
            tools = qUnion([tools, qCreatedBy(id + "slotPat", EntityType.BODY)]);
        }
        opBoolean(context, id + "fingers", {
                    "tools" : tools,
                    "targets" : qCreatedBy(id + "body", EntityType.BODY),
                    "operationType" : BooleanOperationType.SUBTRACTION
                });
    }
    const duct = qCreatedBy(id + "body", EntityType.BODY);
    setProperty(context, { "entities" : duct, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.55, 0.57, 0.6) });
    setProperty(context, { "entities" : duct, "propertyType" : PropertyType.NAME, "value" : "Wire duct " ~ roundToPrecision(width / inch, 2) ~ " x " ~
                roundToPrecision(height / inch, 2) ~ " in, slotted" });
    return duct;
}

/**
 * Device envelope with named pin curves and pin mate connectors.
 * cs origin: DIN devices at rail centerline on the rail flange face; PANEL devices on the panel face;
 * DOOR devices on the door outer face with the body extending along -z (into the cabinet).
 * Returns { "body" : Query, "pins" : array of pin names in pin-curve creation order }.
 */
export function buildDevice(context is Context, id is Id, cs is CoordSystem, key is string, qty is number, ref is string) returns map
{
    const L = DEVICE_LIB[key];
    const isTB = isTerminalType(key);
    const w = mm(deviceWidth(key, qty));
    const h = mm(L.h);
    const d = mm(L.d);
    const hw = w / 2;
    const hh = h / 2;
    const z0 = 0 * meter;
    var zPin;
    var zShoulder;           // front face of the terminal shoulder (screw access)
    var trim = [];           // extra detail bodies with their own color: [id, color, name]
    const doorT = mm(WALL_T);
    if (L.mount == "DOOR")
    {
        // 22 mm operator: bezel + cap/lens/mushroom in front, ring nut + contact block behind the door
        const bz = mm(4);
        fCylinder(context, id + "b" + "bezel", { "bottomCenter" : toWorld(cs, v3(z0, z0, z0)), "topCenter" : toWorld(cs, v3(z0, z0, bz)),
                    "radius" : min(hw, mm(15)) });
        boxL(context, id + "b" + "block", cs, v3(-mm(15), -mm(15), -d), v3(mm(15), mm(15), -doorT - mm(5)));
        fCylinder(context, id + "b" + "stem", { "bottomCenter" : toWorld(cs, v3(z0, z0, -doorT - mm(5))), "topCenter" : toWorld(cs, v3(z0, z0, mm(1))),
                    "radius" : mm(10.9) });
        const capId = id + "x" + "cap";
        if (key == "ESTOP")
        {
            fCylinder(context, capId, { "bottomCenter" : toWorld(cs, v3(z0, z0, bz)), "topCenter" : toWorld(cs, v3(z0, z0, bz + mm(16))), "radius" : mm(20) });
            opFillet(context, id + "x" + "capR", { "entities" : qContainsPoint(qOwnedByBody(qCreatedBy(capId, EntityType.BODY), EntityType.EDGE),
                        toWorld(cs, v3(mm(20), z0, bz + mm(16)))), "radius" : mm(7) });
            trim = append(trim, [capId, color(0.85, 0.1, 0.08), ref ~ " mushroom head 40 mm, twist to release"]);
        }
        else if (key == "LIGHT_24V")
        {
            fCylinder(context, capId, { "bottomCenter" : toWorld(cs, v3(z0, z0, bz)), "topCenter" : toWorld(cs, v3(z0, z0, bz + mm(7))), "radius" : mm(11) });
            trim = append(trim, [capId, ref == "H2" ? color(0.9, 0.15, 0.1) : color(0.2, 0.8, 0.3), ref ~ " LED lens"]);
        }
        else
        {
            fCylinder(context, capId, { "bottomCenter" : toWorld(cs, v3(z0, z0, bz)), "topCenter" : toWorld(cs, v3(z0, z0, bz + mm(3))), "radius" : mm(12) });
            trim = append(trim, [capId, key == "PB_NC" ? color(0.85, 0.1, 0.08) : (ref == "S3" ? color(0.15, 0.35, 0.85) : color(0.15, 0.65, 0.25)),
                        ref ~ " flush button cap"]);
        }
        fCylinder(context, id + "x" + "ring", { "bottomCenter" : toWorld(cs, v3(z0, z0, -doorT - mm(5))), "topCenter" : toWorld(cs, v3(z0, z0, -doorT)),
                    "radius" : mm(14) });
        trim = append(trim, [id + "x" + "ring", color(0.3, 0.3, 0.32), ref ~ " ring nut"]);
        zPin = -d;
        zShoulder = -d;
    }
    else
    {
        const stepped = !isTB && L.mount == "DIN" && key != "PSU_24V_5A";
        if (L.mount == "PANEL")
        {
            // control transformer: mounting plate, laminated core, primary + secondary coils, terminal strips top and bottom
            boxL(context, id + "b" + "base", cs, v3(-hw, -hh, z0), v3(hw, hh, mm(4)));
            boxL(context, id + "b" + "core", cs, v3(-hw * 0.85, -hh * 0.55, mm(4)), v3(hw * 0.85, hh * 0.55, d * 0.85));
            boxL(context, id + "b" + "tsTop", cs, v3(-hw * 0.6, hh * 0.55, mm(4)), v3(hw * 0.6, hh, d * 0.6));
            boxL(context, id + "b" + "tsBot", cs, v3(-hw * 0.6, -hh, mm(4)), v3(hw * 0.6, -hh * 0.55, d * 0.6));
            for (var side in [-1, 1])
            {
                const cId = id + "x" + ("coil" ~ (side + 1));
                boxL(context, cId, cs, v3(side > 0 ? mm(2) : -hw * 0.7, -hh * 0.45, mm(10)), v3(side > 0 ? hw * 0.7 : -mm(2), hh * 0.45, d));
                trim = append(trim, [cId, color(0.72, 0.42, 0.15), ref ~ (side > 0 ? " secondary coil" : " primary coil")]);
            }
            zPin = d * 0.4;
            zShoulder = d * 0.6;
        }
        else if (stepped)
        {
            boxL(context, id + "b" + "base", cs, v3(-hw, -hh, z0), v3(hw, hh, d * 0.6));
            boxL(context, id + "b" + "face", cs, v3(-hw, -hh * 0.5, d * 0.6 - mm(1)), v3(hw, hh * 0.5, d));
            zPin = d * 0.45;
            zShoulder = d * 0.6;
        }
        else
        {
            boxL(context, id + "b" + "base", cs, v3(-hw, -hh, z0), v3(hw, hh, d));
            zPin = d * 0.6;
            zShoulder = d;
        }
        // device-specific front details
        if (key == "DISC_3P_25A" || key == "DISC_3P_63A")
        {
            fCylinder(context, id + "x" + "shaft", { "bottomCenter" : toWorld(cs, v3(z0, z0, d)), "topCenter" : toWorld(cs, v3(z0, z0, d + mm(25))), "radius" : mm(3) });
            trim = append(trim, [id + "x" + "shaft", color(0.7, 0.7, 0.7), ref ~ " operator shaft 6 mm (door handle coupling)"]);
        }
        else if (key == "MPCB_10A" || key == "CB_3P_32A" || key == "CB_3P_10A")
        {
            fCylinder(context, id + "x" + "knob", { "bottomCenter" : toWorld(cs, v3(z0, mm(8), d)), "topCenter" : toWorld(cs, v3(z0, mm(8), d + mm(8))), "radius" : mm(10) });
            trim = append(trim, [id + "x" + "knob", color(0.1, 0.1, 0.1), ref ~ " rotary ON / OFF knob"]);
            fCylinder(context, id + "x" + "dial", { "bottomCenter" : toWorld(cs, v3(z0, -mm(14), d)), "topCenter" : toWorld(cs, v3(z0, -mm(14), d + mm(2))), "radius" : mm(4) });
            trim = append(trim, [id + "x" + "dial", color(0.2, 0.4, 0.8), ref ~ " current setting dial"]);
        }
        else if (key == "CONT_12A_24VDC" || key == "CONT_40A_24VDC" || key == "SAFETY_RLY")
        {
            boxL(context, id + "x" + "win", cs, v3(-hw * 0.5, mm(2), d), v3(hw * 0.5, mm(10), d + mm(1)));
            trim = append(trim, [id + "x" + "win", key == "SAFETY_RLY" ? color(0.2, 0.8, 0.3) : color(0.2, 0.2, 0.25),
                        ref ~ (key == "SAFETY_RLY" ? " status LEDs" : " contact position window")]);
        }
        else if ((key == "PSU_24V_5A" || key == "PSU_24V_20A"))
        {
            for (var v = 0; v < 5; v += 1)
                boxL(context, id + "vent" + ("v" ~ v), cs, v3(-hw - mm(1), hh * 0.2 + mm(8) * v, d * 0.3), v3(hw + mm(1), hh * 0.2 + mm(8) * v + mm(3), d * 0.9));
            boxL(context, id + "x" + "led", cs, v3(-mm(3), -hh * 0.2, d), v3(mm(3), -hh * 0.2 + mm(4), d + mm(1)));
            trim = append(trim, [id + "x" + "led", color(0.2, 0.8, 0.3), ref ~ " DC OK LED"]);
        }
        else if (key == "PLC_CPU_14_10" || key == "AI_8CH" || key == "AO_4CH" || key == "FCPU" || key == "FDI_16" || key == "FDQ_8" || key == "DIDQ_16" || key == "ETH_SWITCH_8")
        {
            boxL(context, id + "x" + "leds", cs, v3(-hw + mm(6), -mm(12), d), v3(hw - mm(6), mm(12), d + mm(1)));
            trim = append(trim, [id + "x" + "leds", color(0.15, 0.55, 0.2), ref ~ " I/O status LED strip"]);
            for (var side in [-1, 1])
            {
                const plugId = id + "x" + ("plug" ~ (side + 1));
                boxL(context, plugId, cs, v3(-hw + mm(2), side > 0 ? hh - mm(14) : -hh + mm(2), d * 0.6 - mm(1)),
                    v3(hw - mm(2), side > 0 ? hh - mm(2) : -hh + mm(14), d * 0.6 + mm(9)));
                trim = append(trim, [plugId, color(0.1, 0.35, 0.15), ref ~ " removable terminal plug"]);
            }
        }
        // after the device-specific details so every id + "x" op stays contiguous
        if (L.mount == "DIN")
        {
            // orange DIN rail release clip at the bottom of the rear face
            const clipId = id + "x" + "clip";
            boxL(context, clipId, cs, v3(-min(hw, mm(6)), -hh - mm(4), mm(1)), v3(min(hw, mm(6)), -hh + mm(1), mm(9)));
            trim = append(trim, [clipId, color(0.95, 0.5, 0.1), ref ~ " DIN clip"]);
        }
    }
    if (size(evaluateQuery(context, qCreatedBy(id + "b", EntityType.BODY))) > 1)
        opBoolean(context, id + "union", { "tools" : qCreatedBy(id + "b", EntityType.BODY), "operationType" : BooleanOperationType.UNION });
    const body = qCreatedBy(id + "b", EntityType.BODY);

    // Pin rows
    var topPins = L.top;
    var botPins = L.bottom;
    if (isTB)
    {
        topPins = [];
        botPins = [];
        for (var i = 1; i <= qty; i += 1)
        {
            topPins = append(topPins, toString(i));
            botPins = append(botPins, toString(i) ~ "F");
        }
    }
    // Terminal detail cuts: wire entry on the pin face, screw access on the shoulder front,
    // and the grooves between terminal-block positions. All tool bodies live under id + "cut".
    var pinUV = [];
    for (var side in [1, -1])
    {
        const row = side == 1 ? topPins : botPins;
        const n = size(row);
        for (var i = 0; i < n; i += 1)
        {
            var u;
            if (L.mount == "DOOR")
                u = -mm(8) + mm(16) * (i + 0.5) / max(n, 1);
            else
                u = isTB ? (-hw + mm(TB_END / 2) + mm(TB_PITCH) * (i + 0.5)) : (-hw + w * (i + 0.5) / n);
            pinUV = append(pinUV, [u, side, row[i]]);
        }
    }
    const cutW = isTB ? mm(1.8) : min(mm(3.5), w / (max(size(topPins), size(botPins)) + 1) * 0.6);
    var c = 0;
    if (L.mount != "DOOR")
    {
        for (var p in pinUV)
        {
            const u = p[0];
            const side = p[1];
            // wire entry: square pocket down into the pin face
            boxL(context, id + "cut" + ("e" ~ c), cs, v3(u - cutW / 2, side > 0 ? hh - mm(6) : -hh - mm(1), zPin - cutW / 2),
                v3(u + cutW / 2, side > 0 ? hh + mm(1) : -hh + mm(6), zPin + cutW / 2));
            // screw access: round hole in the shoulder front, just inside the pin face
            fCylinder(context, id + "cut" + ("s" ~ c), { "bottomCenter" : toWorld(cs, v3(u, (hh - mm(7)) * side, zShoulder - mm(5))),
                        "topCenter" : toWorld(cs, v3(u, (hh - mm(7)) * side, zShoulder + mm(1))), "radius" : cutW / 2 + mm(0.3) });
            c += 1;
        }
        if (isTB)
            for (var i = 1; i < qty; i += 1)
            {
                const ug = -hw + mm(TB_END / 2) + mm(TB_PITCH) * i;
                boxL(context, id + "cut" + ("g" ~ i), cs, v3(ug - mm(0.3), -hh * 0.7, d - mm(12)), v3(ug + mm(0.3), hh * 0.7, d + mm(1)));
            }
        if ((key == "PSU_24V_5A" || key == "PSU_24V_20A"))
            opBoolean(context, id + "vents", { "tools" : qCreatedBy(id + "vent", EntityType.BODY), "targets" : body,
                        "operationType" : BooleanOperationType.SUBTRACTION });
        opBoolean(context, id + "cutAll", { "tools" : qCreatedBy(id + "cut", EntityType.BODY), "targets" : body,
                    "operationType" : BooleanOperationType.SUBTRACTION });
    }

    var names = [];
    var k = 0;
    for (var p in pinUV)
    {
        const u = p[0];
        const side = p[1];
        var p0;
        var p1;
        var dir;
        if (L.mount == "DOOR")
        {
            p0 = v3(u, mm(6) * side, zPin);
            p1 = v3(u, mm(6) * side, zPin - mm(PIN_STUB));
            dir = -cs.zAxis;
        }
        else
        {
            p0 = v3(u, hh * side, zPin);
            p1 = v3(u, (hh + mm(PIN_STUB)) * side, zPin);
            dir = yAxis(cs) * side;
        }
        const pid = id + ("pin" ~ toString(k));
        opFitSpline(context, pid, { "points" : [toWorld(cs, p0), toWorld(cs, p1)] });
        setProperty(context, { "entities" : qCreatedBy(pid, EntityType.BODY), "propertyType" : PropertyType.NAME,
                    "value" : ref ~ ":" ~ p[2] });
        setAttribute(context, { "entities" : qCreatedBy(pid, EntityType.BODY), "name" : "elecPinCurve", "attribute" : ref ~ "/" ~ p[2] });
        const mid = id + ("pinMC" ~ toString(k));
        opMateConnector(context, mid, { "coordSystem" : coordSystem(toWorld(cs, p0), cs.xAxis, dir), "owner" : body });
        setProperty(context, { "entities" : qCreatedBy(mid, EntityType.BODY), "propertyType" : PropertyType.NAME,
                    "value" : "PIN " ~ ref ~ " " ~ p[2] });
        setAttribute(context, { "entities" : qCreatedBy(mid, EntityType.BODY), "name" : "elecPin", "attribute" : ref ~ "/" ~ p[2] });
        names = append(names, p[2]);
        k += 1;
    }

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : ref ~ " " ~ L.desc });
    var col = color(0.82, 0.83, 0.85);
    if (key == "TB_PE")
        col = color(0.2, 0.62, 0.3);
    else if (L.mount == "DOOR")
        col = color(0.75, 0.76, 0.78);
    else if (key == "PLC_CPU_14_10" || key == "AI_8CH" || key == "AO_4CH" || key == "FCPU" || key == "FDI_16" || key == "FDQ_8" || key == "DIDQ_16" || key == "ETH_SWITCH_8")
        col = color(0.3, 0.32, 0.36);
    else if (key == "SAFETY_RLY")
        col = color(0.95, 0.8, 0.1);
    else if (key == "TB_2_5" || key == "TB_10")
        col = color(0.55, 0.58, 0.62);
    else if (key == "XFMR_250VA")
        col = color(0.35, 0.36, 0.38);
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : col });
    for (var tr in trim)
    {
        setProperty(context, { "entities" : qCreatedBy(tr[0], EntityType.BODY), "propertyType" : PropertyType.APPEARANCE, "value" : tr[1] });
        setProperty(context, { "entities" : qCreatedBy(tr[0], EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : tr[2] });
    }
    setAttribute(context, { "entities" : body, "name" : "elecRef", "attribute" : ref });     // the routing library's Wire ref part assignment
    setAttribute(context, { "entities" : body, "name" : "elecDevice",
                "attribute" : { "ref" : ref, "devType" : key, "pins" : names, "heatW" : L.heat * (isTB ? qty : 1), "mount" : L.mount,
                                "w" : w / millimeter, "h" : L.h, "d" : L.d } });
    return { "body" : body, "pins" : names, "trim" : qCreatedBy(id + "x", EntityType.BODY) };
}

function hDuct(context is Context, id is Id, pcs is CoordSystem, uStart is ValueWithUnits, vTop is ValueWithUnits,
    hLen is ValueWithUnits, dw is ValueWithUnits, dh is ValueWithUnits)
{
    const hcs = coordSystem(toWorld(pcs, v3(uStart, vTop - dw / 2, 0 * meter)), pcs.xAxis, pcs.zAxis);
    buildWireDuct(context, id, hcs, hLen, dw, dh, mm(2), mm(12.7), mm(5), mm(8));
}

// -----------------------------------------------------------------------------
// Feature: DIN rail
// -----------------------------------------------------------------------------
annotation { "Feature Type Name" : "DIN rail", "Feature Type Description" : "TS35 top-hat rail, 7.5 or 15 mm, optional mounting slots" }
export const dinRail = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Start mate connector", "Filter" : BodyType.MATE_CONNECTOR, "MaxNumberOfPicks" : 1 }
        definition.start is Query;
        annotation { "Name" : "Length" }
        isLength(definition.length, RAIL_LEN_BOUNDS);
        annotation { "Name" : "15 mm deep" }
        definition.deep is boolean;
        annotation { "Name" : "Slotted", "Default" : true }
        definition.slotted is boolean;
    }
    {
        const cs = evMateConnector(context, { "mateConnector" : definition.start });
        const rail = buildDinRail(context, id + "rail", cs, definition.length, definition.deep, definition.slotted);
        setProperty(context, { "entities" : rail, "propertyType" : PropertyType.NAME, "value" : "DIN rail TS35 " ~ (definition.deep ? "x 15" : "x 7.5") });
        setProperty(context, { "entities" : rail, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.75, 0.76, 0.78) });
    });

// -----------------------------------------------------------------------------
// Feature: Wire duct
// -----------------------------------------------------------------------------
annotation { "Feature Type Name" : "Wire duct", "Feature Type Description" : "Slotted wire duct with fingers, open front for cover" }
export const wireDuct = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Start mate connector", "Filter" : BodyType.MATE_CONNECTOR, "MaxNumberOfPicks" : 1 }
        definition.start is Query;
        annotation { "Name" : "Length" }
        isLength(definition.length, RAIL_LEN_BOUNDS);
        annotation { "Name" : "Width" }
        isLength(definition.width, DUCT_W_BOUNDS);
        annotation { "Name" : "Height" }
        isLength(definition.height, DUCT_H_BOUNDS);
        annotation { "Name" : "Finger pitch" }
        isLength(definition.pitch, { (inch) : [0.25, 0.5, 2] } as LengthBoundSpec);
        annotation { "Name" : "Slot width" }
        isLength(definition.slotW, { (inch) : [0.1, 0.25, 1] } as LengthBoundSpec);
    }
    {
        if (definition.slotW >= definition.pitch)
            throw regenError("Slot width must be smaller than finger pitch", ["slotW"]);
        const cs = evMateConnector(context, { "mateConnector" : definition.start });
        const duct = buildWireDuct(context, id + "duct", cs, definition.length, definition.width, definition.height,
            mm(2), definition.pitch, definition.slotW, mm(8));
        setProperty(context, { "entities" : duct, "propertyType" : PropertyType.NAME, "value" : "Wire duct" });
    });

// -----------------------------------------------------------------------------
// Feature: Electrical device (build the library document with this)
// -----------------------------------------------------------------------------
annotation { "Feature Type Name" : "Electrical device", "Feature Type Description" : "Library part with named pin curves for from-to wiring" }
export const electricalDevice = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Device type" }
        definition.deviceType is ElecDeviceType;
        annotation { "Name" : "Reference designator", "Default" : "K1" }
        definition.ref is string;
        if (definition.deviceType == ElecDeviceType.TB_2_5 || definition.deviceType == ElecDeviceType.TB_PE)
        {
            annotation { "Name" : "Terminal count" }
            isInteger(definition.qty, TB_COUNT_BOUNDS);
        }
    }
    {
        const key = toString(definition.deviceType);
        const qty = isTerminalType(key) ? definition.qty : 1;
        const cs = coordSystem(vector(0, 0, 0) * meter, vector(1, 0, 0), vector(0, -1, 0));
        const res = buildDevice(context, id + "dev", cs, key, qty, definition.ref);
        opMateConnector(context, id + "mount", { "coordSystem" : cs, "owner" : res.body });
        setProperty(context, { "entities" : qCreatedBy(id + "mount", EntityType.BODY), "propertyType" : PropertyType.NAME,
                    "value" : DEVICE_LIB[key].mount == "DOOR" ? "DOOR MOUNT" : "RAIL" });
        reportFeatureInfo(context, id, definition.ref ~ " pins, in pin-curve order: " ~ joinStrings(res.pins, ", "));
    });


// -----------------------------------------------------------------------------
// Enclosure hardware (Design Agent, 2026-09-28)
// World frame of the cabinet: x right, y = 0 at the back face (+y behind), front opening
// at y = -D, z up from the enclosure bottom. All builder inputs are mm numbers.
// -----------------------------------------------------------------------------
const ENC_R = 6;             // mm, radius on the body's back and side edges and on the door
const FLANGE_W = 15;         // mm, formed return flange around the opening
const DOOR_PAN = 20;         // mm, door return depth
const GASKET_T = 6;          // mm
const HINGE_X = -8;          // mm, hinge axis left of the body
const STRUT = 41.3;          // mm, 1-5/8 in strut channel
const STRUT_T = 2.5;         // mm, 12 ga
const STRUT_LIP = 7;         // mm
const IEC_HOLE = 22.3;       // mm, IEC 60947-5-1 operator hole
const IEC_NOTCH_W = 3.2;     // mm, anti-rotation notch width
const IEC_NOTCH_TO = 24.1;   // mm, hole edge to notch bottom

export function wbox(context is Context, id is Id, x0 is number, y0 is number, z0 is number, x1 is number, y1 is number, z1 is number)
{
    fCuboid(context, id, { "corner1" : vector(min(x0, x1), min(y0, y1), min(z0, z1)) * millimeter,
                           "corner2" : vector(max(x0, x1), max(y0, y1), max(z0, z1)) * millimeter });
}

export function wcyl(context is Context, id is Id, a is Vector, b is Vector, r is number)
{
    fCylinder(context, id, { "bottomCenter" : a * millimeter, "topCenter" : b * millimeter, "radius" : r * millimeter });
}

/** Regular hexagonal prism across flats `af`, axis from `a` to `b` (mm vectors). */
export function whex(context is Context, id is Id, a is Vector, b is Vector, af is number)
{
    const ax = normalize(b - a);
    const ref = abs(ax[2]) > 0.9 ? vector(1, 0, 0) : vector(0, 0, 1);
    const xd = normalize(cross(ax, cross(ref, ax)));
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : plane(a * millimeter, ax, xd) });
    const r = af / sqrt(3);
    var pts = [];
    for (var i = 0; i < 6; i += 1)
        pts = append(pts, vector(r * cos((60 * i + 30) * degree), r * sin((60 * i + 30) * degree)) * millimeter);
    for (var i = 0; i < 6; i += 1)
        skLineSegment(sk, "e" ~ i, { "start" : pts[i], "end" : pts[(i + 1) % 6] });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : ax,
                "endBound" : BoundingType.BLIND, "endDepth" : norm(b - a) * millimeter });
    opDeleteBodies(context, id + "delSk", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
}

export function paint(context is Context, q is Query, c is Color)
{
    setProperty(context, { "entities" : q, "propertyType" : PropertyType.APPEARANCE, "value" : c });
}

export function nameIt(context is Context, q is Query, n is string)
{
    setProperty(context, { "entities" : q, "propertyType" : PropertyType.NAME, "value" : n });
}

/** Union every body created under `id` into one; returns a live query for it (found by a point inside). */
export function unionUnder(context is Context, id is Id, inside is Vector) returns Query
{
    const all = qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SOLID);
    if (size(evaluateQuery(context, all)) > 1)
        opBoolean(context, id + "u", { "tools" : all, "operationType" : BooleanOperationType.UNION });
    return qContainsPoint(qBodyType(qEverything(EntityType.BODY), BodyType.SOLID), inside * millimeter);
}

/** 14 ga body: radiused back/side edges, shelled open at the front, formed return flange. */
export function buildEnclosureBody(context is Context, id is Id, W is number, H is number, D is number, t is number) returns Query
{
    wbox(context, id + "s", 0, -D, 0, W, 0, H);
    const body0 = qCreatedBy(id + "s", EntityType.BODY);
    const front = qContainsPoint(qOwnedByBody(body0, EntityType.FACE), vector(W / 2, -D, H / 2) * millimeter);
    opFillet(context, id + "r", { "entities" : qSubtraction(qOwnedByBody(body0, EntityType.EDGE),
                qAdjacent(front, AdjacencyType.EDGE, EntityType.EDGE)), "radius" : ENC_R * millimeter });
    opShell(context, id + "sh", { "entities" : qContainsPoint(qOwnedByBody(body0, EntityType.FACE), vector(W / 2, -D, H / 2) * millimeter),
                "thickness" : -t * millimeter });
    // formed return flange inside the walls at the opening
    wbox(context, id + "fl1", t, -D, t, t + FLANGE_W, -D + t, H - t);
    wbox(context, id + "fl2", W - t - FLANGE_W, -D, t, W - t, -D + t, H - t);
    wbox(context, id + "fl3", t, -D, H - t - FLANGE_W, W - t, -D + t, H - t);
    wbox(context, id + "fl4", t, -D, t, W - t, -D + t, t + FLANGE_W);
    return unionUnder(context, id, vector(W / 2, -t / 2, H / 2));
}

/** 22.3 mm operator hole with the IEC 60947-5-1 anti-rotation notch (notch up). Tool bodies under id. */
function iecHoleTool(context is Context, id is Id, x is number, z is number, y0 is number, y1 is number)
{
    wcyl(context, id + "c", vector(x, y0, z), vector(x, y1, z), IEC_HOLE / 2);
    wbox(context, id + "n", x - IEC_NOTCH_W / 2, y0, z + IEC_HOLE / 2 - 1, x + IEC_NOTCH_W / 2, y1, z - IEC_HOLE / 2 + IEC_NOTCH_TO);
}

/**
 * Door pan (flanged, radiused corners), gasket, door-side hinge parts, quarter-turn latch with key slot,
 * padlock hasp. `holes` = [[x, z, kind]] kind "IEC" or "HANDLE"; `yf` = door outer face.
 * Returns { "door" : Query of the door pan, "parts" : Query of everything that swings with it }.
 */
export function buildDoor(context is Context, id is Id, W is number, H is number, D is number, t is number, holes is array) returns map
{
    const yf = -D - DOOR_PAN;
    wbox(context, id + "pan", 0, yf, 0, W, -D, H);
    const pan0 = qCreatedBy(id + "pan", EntityType.BODY);
    opFillet(context, id + "panR", { "entities" : qParallelEdges(qOwnedByBody(pan0, EntityType.EDGE), vector(0, 1, 0)), "radius" : ENC_R * millimeter });
    opShell(context, id + "panSh", { "entities" : qContainsPoint(qOwnedByBody(pan0, EntityType.FACE), vector(W / 2, -D, H / 2) * millimeter),
                "thickness" : -t * millimeter });
    // operator and handle cut-outs
    var n = 0;
    for (var h in holes)
    {
        if (h[2] == "HANDLE")
        {
            // rotary disconnect through-door handle: 12 mm shaft hole + 4 x 5.5 mm screws on a 48 mm square
            wcyl(context, id + "cut" + ("h" ~ n) + "c", vector(h[0], yf - 1, h[1]), vector(h[0], yf + t + 1, h[1]), 6);
            for (var s in [[-24, -24], [24, -24], [24, 24], [-24, 24]])
                wcyl(context, id + "cut" + ("h" ~ n) + ("s" ~ (s[0] + 50) ~ "_" ~ (s[1] + 50)), vector(h[0] + s[0], yf - 1, h[1] + s[1]),
                    vector(h[0] + s[0], yf + t + 1, h[1] + s[1]), 2.75);
        }
        else
            iecHoleTool(context, id + "cut" + ("h" ~ n), h[0], h[1], yf - 1, yf + t + 1);
        n += 1;
    }
    if (n > 0)
        opBoolean(context, id + "cutAll", { "tools" : qCreatedBy(id + "cut", EntityType.BODY), "targets" : pan0,
                    "operationType" : BooleanOperationType.SUBTRACTION });
    const pan = qContainsPoint(qBodyType(qEverything(EntityType.BODY), BodyType.SOLID), vector(W / 2, yf + t / 2, 5) * millimeter);
    nameIt(context, pan, "Door, 14 ga, radiused corners");
    paint(context, pan, color(0.85, 0.86, 0.84));

    // gasket ring on the door return, bears on the body flange
    const gi = t + 1;
    const gw = 12;
    wbox(context, id + "gk" + "a", gi, -D - GASKET_T, gi, gi + gw, -D, H - gi);
    wbox(context, id + "gk" + "b", W - gi - gw, -D - GASKET_T, gi, W - gi, -D, H - gi);
    wbox(context, id + "gk" + "c", gi + gw, -D - GASKET_T, H - gi - gw, W - gi - gw, -D, H - gi);
    wbox(context, id + "gk" + "d", gi + gw, -D - GASKET_T, gi, W - gi - gw, -D, gi + gw);
    const gk = unionUnder(context, id + "gk", vector(gi + gw / 2, -D - GASKET_T / 2, H / 2));
    nameIt(context, gk, "Door gasket, closed-cell neoprene 12 x 6");
    paint(context, gk, color(0.08, 0.08, 0.08));

    // door-side hinge leaves + upper knuckles (the body-side halves are built by buildHingeBody)
    var parts = [pan, gk];
    for (var zc in [H * 0.2, H * 0.8])
    {
        const hid = id + ("hinge" ~ round(zc));
        wbox(context, hid + "leaf", -3, yf, zc - 30, 0, -D - 8, zc + 30);
        wbox(context, hid + "web", HINGE_X, -D - 12, zc, -2, -D - 8, zc + 30);
        wcyl(context, hid + "knuckle", vector(HINGE_X, -D - 10, zc), vector(HINGE_X, -D - 10, zc + 30), 6);
        const q = unionUnder(context, hid, vector(-1.5, yf + 3, zc - 20));
        nameIt(context, q, "Lift-off hinge, door leaf");
        paint(context, q, color(0.72, 0.73, 0.75));
        parts = append(parts, q);
    }

    // quarter-turn latch with key slot, right side at mid height
    const lx = W - 40;
    const lz = H / 2;
    wcyl(context, id + "latch" + "boss", vector(lx, yf + t, lz), vector(lx, yf - 10, lz), 16);
    wcyl(context, id + "latch" + "insert", vector(lx, yf - 10, lz), vector(lx, yf - 14, lz), 10);
    const latch = unionUnder(context, id + "latch", vector(lx, yf - 5, lz));
    wbox(context, id + "latchSlot", lx - 1.5, yf - 15, lz - 8, lx + 1.5, yf - 11.5, lz + 8);
    opBoolean(context, id + "latchCut", { "tools" : qCreatedBy(id + "latchSlot", EntityType.BODY), "targets" : latch,
                "operationType" : BooleanOperationType.SUBTRACTION });
    wbox(context, id + "cam", lx - 12, -D - 4, lz - 6, lx + 22, -D - 1, lz + 6);   // cam engages the body flange
    nameIt(context, latch, "Quarter-turn latch, key operated");
    paint(context, latch, color(0.15, 0.15, 0.16));
    nameIt(context, qCreatedBy(id + "cam", EntityType.BODY), "Latch cam");
    parts = append(parts, latch);
    parts = append(parts, qCreatedBy(id + "cam", EntityType.BODY));

    // padlock hasp below the latch
    wbox(context, id + "hasp" + "plate", lx - 12, yf - 3, lz - 70, lx + 12, yf, lz - 30);
    wbox(context, id + "hasp" + "loop", lx - 4, yf - 28, lz - 62, lx + 4, yf - 3, lz - 38);
    const hasp = unionUnder(context, id + "hasp", vector(lx, yf - 1.5, lz - 65));
    wbox(context, id + "haspEye", lx - 5, yf - 24, lz - 56, lx + 5, yf - 12, lz - 44);
    opBoolean(context, id + "haspCut", { "tools" : qCreatedBy(id + "haspEye", EntityType.BODY), "targets" : hasp,
                "operationType" : BooleanOperationType.SUBTRACTION });
    nameIt(context, hasp, "Padlock hasp");
    paint(context, hasp, color(0.72, 0.73, 0.75));
    parts = append(parts, hasp);
    return { "door" : pan, "parts" : qUnion(parts), "yf" : yf };
}

/** Body-side hinge leaves, lower knuckles and pins (do not swing). */
export function buildHingeBody(context is Context, id is Id, H is number, D is number)
{
    for (var zc in [H * 0.2, H * 0.8])
    {
        const hid = id + ("h" ~ round(zc));
        wbox(context, hid + "leaf", -3, -D + 35, zc - 30, 0, -D - 8, zc + 30);
        wbox(context, hid + "web", HINGE_X, -D - 12, zc - 30, -2, -D - 8, zc);
        wcyl(context, hid + "knuckle", vector(HINGE_X, -D - 10, zc - 30), vector(HINGE_X, -D - 10, zc), 6);
        const q = unionUnder(context, hid, vector(-1.5, -D + 20, zc - 20));
        nameIt(context, q, "Lift-off hinge, body leaf");
        paint(context, q, color(0.72, 0.73, 0.75));
        wcyl(context, hid + "pin", vector(HINGE_X, -D - 10, zc - 34), vector(HINGE_X, -D - 10, zc + 34), 2.5);
        nameIt(context, qCreatedBy(hid + "pin", EntityType.BODY), "Hinge pin, stainless 5 mm");
        paint(context, qCreatedBy(hid + "pin", EntityType.BODY), color(0.8, 0.8, 0.82));
    }
}

/** Rotary disconnect through-door operator: yellow plate + red handle, on the door face at (x, z). */
export function buildDisconnectHandle(context is Context, id is Id, x is number, z is number, yf is number) returns Query
{
    wbox(context, id + "plate", x - 34, yf - 3, z - 34, x + 34, yf, z + 34);
    nameIt(context, qCreatedBy(id + "plate", EntityType.BODY), "Disconnect operator plate, ON / OFF");
    paint(context, qCreatedBy(id + "plate", EntityType.BODY), color(0.95, 0.8, 0.1));
    wcyl(context, id + "h" + "hub", vector(x, yf - 3, z), vector(x, yf - 16, z), 17);
    wbox(context, id + "h" + "grip", x - 8, yf - 30, z - 8, x + 8, yf - 3, z + 52);
    const h = unionUnder(context, id + "h", vector(x, yf - 10, z));
    nameIt(context, h, "Disconnect handle, padlockable OFF");
    paint(context, h, color(0.8, 0.12, 0.1));
    return qUnion([qCreatedBy(id + "plate", EntityType.BODY), h]);
}

/** Cable gland (hex body + dome cap below the bottom, lock nut inside). Axis vertical at (x, y). */
export function buildGland(context is Context, id is Id, x is number, y is number, t is number, thread is number, af is number, cable is string) returns Query
{
    whex(context, id + "g" + "body", vector(x, y, 0), vector(x, y, -10), af);
    wcyl(context, id + "g" + "dome", vector(x, y, -10), vector(x, y, -26), af * 0.47);
    const g = unionUnder(context, id + "g", vector(x, y, -5));
    nameIt(context, g, "Cable gland M" ~ thread ~ " nylon, " ~ cable);
    paint(context, g, color(0.2, 0.2, 0.22));
    whex(context, id + "nut", vector(x, y, t), vector(x, y, t + 5), af + 2);
    nameIt(context, qCreatedBy(id + "nut", EntityType.BODY), "Gland lock nut M" ~ thread ~ ", " ~ cable);
    paint(context, qCreatedBy(id + "nut", EntityType.BODY), color(0.2, 0.2, 0.22));
    opMateConnector(context, id + "mc", { "coordSystem" : coordSystem(vector(x, y, -26) * millimeter, vector(1, 0, 0), vector(0, 0, -1)), "owner" : g });
    nameIt(context, qCreatedBy(id + "mc", EntityType.BODY), "GLAND " ~ cable);
    return g;
}

/** Hex bolt + flat washer (+ optional hex nut) along +dir from the head seat `a`, mm. */
export function buildBolt(context is Context, id is Id, a is Vector, dir is Vector, d is number, len is number, nutAt is number, label is string)
{
    const af = d * 1.5;
    whex(context, id + "b" + "head", a - dir * (d * 0.65 + 2), a - dir * 2, af);
    wcyl(context, id + "b" + "shank", a - dir * 2.1, a + dir * len, d / 2);
    const b = unionUnder(context, id + "b", a + dir * (len * 0.5));
    nameIt(context, b, label);
    paint(context, b, color(0.62, 0.62, 0.6));
    wcyl(context, id + "wsh", a - dir * 2, a, d * 1.05);
    nameIt(context, qCreatedBy(id + "wsh", EntityType.BODY), "Flat washer, " ~ label);
    paint(context, qCreatedBy(id + "wsh", EntityType.BODY), color(0.7, 0.7, 0.68));
    if (nutAt > 0)
    {
        whex(context, id + "nut", a + dir * nutAt, a + dir * (nutAt + d * 0.85), af);
        nameIt(context, qCreatedBy(id + "nut", EntityType.BODY), "Hex nut, " ~ label);
        paint(context, qCreatedBy(id + "nut", EntityType.BODY), color(0.62, 0.62, 0.6));
    }
}

/**
 * 1-5/8 in strut channel (P1000 style), world-axis aligned. `axis` 0 = along x, 2 = along z.
 * The open side (with lips) faces `openDir` (+1 / -1 along y). (x0, y0, z0) = start of the web face
 * nearest the open side corner: the channel occupies y in [y0, y0 + openDir * -STRUT] ... built explicitly below.
 */
export function buildStrut(context is Context, id is Id, axis is number, s0 is number, s1 is number, a is number, yOpen is number, openDir is number, label is string) returns Query
{
    // cross-section local coords: c across (x or z), yy from the open face yOpen into the channel
    const yBack = yOpen - openDir * STRUT;
    const seg = function(sid is Id, c0 is number, c1 is number, ya is number, yb is number)
        {
            if (axis == 0)
                wbox(context, sid, s0, ya, a + c0, s1, yb, a + c1);
            else
                wbox(context, sid, a + c0, ya, s0, a + c1, yb, s1);
        };
    const hw = STRUT / 2;
    seg(id + "c" + "web", -hw, hw, yBack, yBack + openDir * STRUT_T);
    seg(id + "c" + "f1", -hw, -hw + STRUT_T, yBack, yOpen);
    seg(id + "c" + "f2", hw - STRUT_T, hw, yBack, yOpen);
    seg(id + "c" + "l1", -hw, -hw + STRUT_LIP, yOpen - openDir * STRUT_T, yOpen);
    seg(id + "c" + "l2", hw - STRUT_LIP, hw, yOpen - openDir * STRUT_T, yOpen);
    const mid = (s0 + s1) / 2;
    const q = unionUnder(context, id + "c", axis == 0 ? vector(mid, yBack + openDir * STRUT_T / 2, a) : vector(a, yBack + openDir * STRUT_T / 2, mid));
    nameIt(context, q, label);
    paint(context, q, color(0.55, 0.6, 0.58));
    return q;
}

/** Channel (strut) nut + spring inside a strut, under the bolt at `p` (mm) with the channel opening along -dir. */
export function buildStrutNut(context is Context, id is Id, p is Vector, dir is Vector, axis is number, label is string)
{
    const q0 = p + dir * STRUT_T;
    const q1 = q0 + dir * 10;
    if (axis == 0)
        wbox(context, id, q0[0] - 20, min(q0[1], q1[1]), q0[2] - 10.5, q0[0] + 20, max(q0[1], q1[1]), q0[2] + 10.5);
    else
        wbox(context, id, q0[0] - 10.5, min(q0[1], q1[1]), q0[2] - 20, q0[0] + 10.5, max(q0[1], q1[1]), q0[2] + 20);
    nameIt(context, qCreatedBy(id, EntityType.BODY), "Channel nut with spring, " ~ label);
    paint(context, qCreatedBy(id, EntityType.BODY), color(0.62, 0.62, 0.6));
}

/**
 * Four external mounting feet on the back corners (slotted), a two-post strut floor stand with base plates,
 * wedge anchors and rear kicker braces, and every bolt / washer / channel nut. `elev` = enclosure bottom
 * above the floor (mm). Returns the post x positions.
 */
export function buildMounting(context is Context, id is Id, W is number, H is number, D is number, elev is number) returns array
{
    const zf = -elev;                       // floor
    const yH = 3;                           // horizontal strut open face (just behind the feet)
    const yP = yH + STRUT;                  // post open face (behind the horizontals)
    const posts = [150, W - 150];
    var k = 0;
    // feet: 3 mm steel, 40 wide, protrude 30 mm past the top / bottom, 11 x 20 mm slot
    for (var fz in [[H - 30, H + 30, H + 15], [-30, 30, -15]])
    {
        for (var fx in [25, W - 25])
        {
            const fid = id + ("foot" ~ k);
            wbox(context, fid + "p", fx - 20, 0, fz[0], fx + 20, 3, fz[1]);
            const foot = qCreatedBy(fid + "p", EntityType.BODY);
            wbox(context, fid + "slot" + "b", fx - 5.5, -1, fz[2] - 4.5, fx + 5.5, 4, fz[2] + 4.5);
            wcyl(context, fid + "slot" + "c1", vector(fx, -1, fz[2] - 4.5), vector(fx, 4, fz[2] - 4.5), 5.5);
            wcyl(context, fid + "slot" + "c2", vector(fx, -1, fz[2] + 4.5), vector(fx, 4, fz[2] + 4.5), 5.5);
            opBoolean(context, fid + "cut", { "tools" : qCreatedBy(fid + "slot", EntityType.BODY), "targets" : foot,
                        "operationType" : BooleanOperationType.SUBTRACTION });
            nameIt(context, foot, "Wall-mount foot, 3 mm steel, 11 mm slot");
            paint(context, foot, color(0.85, 0.86, 0.84));
            buildBolt(context, fid + "bolt", vector(fx, 0, fz[2]), vector(0, 1, 0), 9.525, 25, 0, "Hex bolt 3/8-16 x 1 in, zinc");
            buildStrutNut(context, fid + "nut", vector(fx, yH, fz[2]), vector(0, 1, 0), 0, "3/8-16");
            k += 1;
        }
    }
    // horizontal struts on the foot bolt lines, open side toward the enclosure
    buildStrut(context, id + "hTop", 0, -150, W + 150, H + 15, yH, -1, "Strut 1-5/8 in 12 ga, horizontal (top feet)");
    buildStrut(context, id + "hBot", 0, -150, W + 150, -15, yH, -1, "Strut 1-5/8 in 12 ga, horizontal (bottom feet)");
    // posts, open side toward the horizontals; one bolt + channel nut per crossing
    var j = 0;
    for (var px in posts)
    {
        const pid = id + ("post" ~ j);
        buildStrut(context, pid + "s", 2, zf + 12, H + 150, px, yP, -1, "Strut 1-5/8 in 12 ga, post");
        for (var bz in [H + 15, -15])
        {
            buildBolt(context, pid + ("bolt" ~ round(bz + 100)), vector(px, yP - STRUT_T, bz), vector(0, 1, 0), 9.525, 25, 0,
                "Hex bolt 3/8-16 x 1 in, zinc");
            buildStrutNut(context, pid + ("nut" ~ round(bz + 100)), vector(px, yP, bz), vector(0, 1, 0), 2, "3/8-16");
        }
        // base plate + 4 wedge anchors
        const yc = yP + STRUT / 2;
        wbox(context, pid + "base", px - 100, yc - 100, zf, px + 100, yc + 100, zf + 12);
        nameIt(context, qCreatedBy(pid + "base", EntityType.BODY), "Base plate 200 x 200 x 12, welded to post");
        paint(context, qCreatedBy(pid + "base", EntityType.BODY), color(0.55, 0.6, 0.58));
        var a = 0;
        for (var o in [[-70, -70], [70, -70], [70, 70], [-70, 70]])
        {
            const ap = vector(px + o[0], yc + o[1], zf + 12);
            buildBolt(context, pid + ("anchor" ~ a), ap + vector(0, 0, 13), vector(0, 0, -1), 12.7, 85, 0, "Wedge anchor 1/2 x 3-3/4 in");
            a += 1;
        }
        // rear kicker brace from mid-height of the post to the floor, 700 mm behind
        const zTop = H * 0.5;
        const yb = yP + STRUT + 700;
        const L = sqrt(700 * 700 + (zTop - zf - 12) * (zTop - zf - 12));
        const brace = buildStrut(context, pid + "brace", 2, zf + 12, zf + 12 + L, px, yb - STRUT / 2, -1, "Strut 1-5/8 in 12 ga, kicker brace");
        opTransform(context, pid + "braceRot", { "bodies" : brace,
                    "transform" : rotationAround(line(vector(px, yb, zf + 12) * millimeter, vector(1, 0, 0)), asin(700 / L)) });
        wbox(context, pid + "bbase", px - 60, yb - 60, zf, px + 60, yb + 60, zf + 10);
        nameIt(context, qCreatedBy(pid + "bbase", EntityType.BODY), "Brace base plate 120 x 120 x 10");
        paint(context, qCreatedBy(pid + "bbase", EntityType.BODY), color(0.55, 0.6, 0.58));
        buildBolt(context, pid + "banchor", vector(px, yb + 35, zf + 23), vector(0, 0, -1), 12.7, 85, 0, "Wedge anchor 1/2 x 3-3/4 in");
        j += 1;
    }
    return posts;
}

/** Nominal jacket OD (mm) from a cable type such as "4/C 12 AWG TC-ER" or "1 pr 18 AWG shielded PLTC". */
export function cableOD(ctype is string) returns number
{
    if (match(ctype, ".*4/C 10.*").hasMatch) return 14.5;
    if (match(ctype, ".*4/C 12.*").hasMatch) return 12.7;
    if (match(ctype, ".*4/C 14.*").hasMatch) return 11.2;
    if (match(ctype, ".*2/C 18.*").hasMatch) return 6.9;
    if (match(ctype, ".*pr 18.*").hasMatch) return 6.6;
    return 8;
}

// -----------------------------------------------------------------------------
// Feature: Electrical cabinet
// -----------------------------------------------------------------------------
annotation { "Feature Type Name" : "Electrical cabinet", "Feature Type Description" : "Hoffman enclosure, back panel, DIN rails and wire duct sized from a device list and from-to CSV" }
export const electricalCabinet = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Device list CSV", "Filter" : "CSV" }
        definition.devices is TableData;
        annotation { "Name" : "From-to CSV", "Filter" : "CSV" }
        definition.fromTo is TableData;
        annotation { "Name" : "Field cable schedule CSV (optional, adds glands)", "Filter" : "CSV" }
        definition.cables is TableData;

        annotation { "Group Name" : "Enclosure", "Collapsed By Default" : false }
        {
            annotation { "Name" : "Auto-select size", "Default" : true }
            definition.autoSize is boolean;
            if (!definition.autoSize)
            {
                annotation { "Name" : "Size (H x W in)" }
                definition.encSize is HoffmanSize;
                annotation { "Name" : "Depth" }
                definition.depth is HoffmanDepth;
            }
            annotation { "Name" : "Spare rail capacity" }
            isReal(definition.spare, SPARE_BOUNDS);
            annotation { "Name" : "Ambient (C)" }
            isReal(definition.ambient, AMBIENT_BOUNDS);
            annotation { "Name" : "Max internal (C)" }
            isReal(definition.tMax, TMAX_BOUNDS);
            annotation { "Name" : "Show door", "Default" : true }
            definition.showDoor is boolean;
            if (definition.showDoor)
            {
                annotation { "Name" : "Door open angle" }
                isAngle(definition.doorOpen, CAB_DOOR_ANGLE);
            }
            annotation { "Name" : "Floor stand (strut, anchored)", "Default" : true }
            definition.stand is boolean;
            if (definition.stand)
            {
                annotation { "Name" : "Enclosure bottom above floor" }
                isLength(definition.standElev, CAB_STAND_ELEV);
            }
        }
        annotation { "Group Name" : "Layout", "Collapsed By Default" : true }
        {
            annotation { "Name" : "Duct width" }
            isLength(definition.ductW, DUCT_W_BOUNDS);
            annotation { "Name" : "Duct height" }
            isLength(definition.ductH, DUCT_H_BOUNDS);
            annotation { "Name" : "Device-to-duct clearance" }
            isLength(definition.clear, CLEAR_BOUNDS);
            annotation { "Name" : "Max duct fill" }
            isReal(definition.fillMax, FILL_BOUNDS);
            annotation { "Name" : "15 mm deep rail" }
            definition.deepRail is boolean;
            annotation { "Name" : "Show device envelopes", "Default" : true }
            definition.showDevices is boolean;
        }
    }
    {
        if (definition.devices == undefined || definition.devices.csvData == undefined)
            throw regenError("Select the device list CSV", ["devices"]);
        if (definition.fromTo == undefined || definition.fromTo.csvData == undefined)
            throw regenError("Select the from-to CSV", ["fromTo"]);

        // ---------------- Parse device list ----------------
        var devs = {};           // ref -> { key, qty, loc }
        var order = [];          // refs in CSV order
        var rowRefs = {};        // "1" -> [refs]
        var doorRefs = [];
        var heat = 0;
        var errors = [];
        for (var r in definition.devices.csvData)
        {
            const ref = cellStr(r, 0);
            if (ref == "" || ref == "Ref")
                continue;
            const key = cellStr(r, 1);
            const loc = cellStr(r, 2);
            if (key == "FIELD")
            {
                devs[ref] = { "key" : key, "qty" : 0, "loc" : "F" };
                continue;
            }
            if (DEVICE_LIB[key] == undefined)
            {
                errors = append(errors, ref ~ ": unknown type " ~ key);
                continue;
            }
            const qty = isTerminalType(key) ? cellNum(r, 3, 1) : 1;
            devs[ref] = { "key" : key, "qty" : qty, "loc" : loc };
            order = append(order, ref);
            heat += DEVICE_LIB[key].heat * qty;
            if (loc == "D")
                doorRefs = append(doorRefs, ref);
            else
            {
                if (rowRefs[loc] == undefined)
                    rowRefs[loc] = [];
                rowRefs[loc] = append(rowRefs[loc], ref);
            }
        }

        // ---------------- Validation gate: from-to references ----------------
        var wireCount = 0;
        var wireArea = 0;  // mm^2
        for (var r in definition.fromTo.csvData)
        {
            const wid = cellStr(r, 0);
            if (wid == "" || wid == "Wire")
                continue;
            wireCount += 1;
            for (var e in [[1, 2], [3, 4]])
            {
                const ref = cellStr(r, e[0]);
                const pin = cellStr(r, e[1]);
                if (devs[ref] == undefined)
                    errors = append(errors, wid ~ ": " ~ ref ~ " not in device list");
                else if (devs[ref].key != "FIELD" && !isIn(pin, devicePins(devs[ref].key, devs[ref].qty)))
                    errors = append(errors, wid ~ ": " ~ ref ~ " has no pin " ~ pin);
            }
            const od = WIRE_OD[cellStr(r, 6)];
            const odmm = od == undefined ? 2.6 : od;
            wireArea += PI * odmm * odmm / 4;
        }
        if (size(errors) > 0)
        {
            var msg = toString(size(errors)) ~ " from-to error(s): ";
            for (var i = 0; i < min(size(errors), 6); i += 1)
                msg = msg ~ errors[i] ~ (i < min(size(errors), 6) - 1 ? "; " : "");
            throw regenError(msg, ["fromTo"]);
        }

        // ---------------- Row requirements ----------------
        var rows = [];
        for (var n = 1; n <= 9; n += 1)
        {
            const refs = rowRefs[toString(n)];
            if (refs == undefined)
                continue;
            // DIN devices first, panel-mounted devices at the right end
            var din = [];
            var pnl = [];
            for (var ref in refs)
            {
                if (DEVICE_LIB[devs[ref].key].mount == "PANEL")
                    pnl = append(pnl, ref);
                else
                    din = append(din, ref);
            }
            const seq = concatenateArrays([din, pnl]);
            var wsum = 0;
            var hmax = 0;
            var dmax = 0;
            for (var ref in seq)
            {
                const L = DEVICE_LIB[devs[ref].key];
                wsum += deviceWidth(devs[ref].key, devs[ref].qty);
                hmax = max(hmax, L.h);
                dmax = max(dmax, L.d + (L.mount == "PANEL" ? 0 : (definition.deepRail ? 15 : 7.5)));
            }
            wsum += DEV_GAP * (size(seq) - 1) + 2 * END_STOP;
            rows = append(rows, { "refs" : seq, "nDin" : size(din), "w" : wsum, "h" : hmax, "d" : dmax });
        }
        if (size(rows) == 0)
            throw regenError("Device list has no rail rows (Location 1..9)", ["devices"]);

        const ductW = definition.ductW / millimeter;
        const clr = definition.clear / millimeter;
        var maxRowW = 0;
        var sumRowH = 0;
        var maxD = 0;
        for (var rw in rows)
        {
            maxRowW = max(maxRowW, rw.w);
            sumRowH += rw.h + 2 * clr;
            maxD = max(maxD, rw.d);
        }
        const reqW = maxRowW * (1 + definition.spare) + 2 * ductW + 2 * EDGE_MARGIN;
        const reqH = sumRowH + (size(rows) + 1) * ductW + 2 * EDGE_MARGIN;
        const doorClr = size(doorRefs) > 0 ? 50 : 15;

        // ---------------- Enclosure selection ----------------
        var candidates = [];
        for (var s in HOFFMAN_SIZES)
        {
            for (var dIn in s[2])
            {
                candidates = append(candidates, { "H" : s[0], "W" : s[1], "D" : dIn, "pH" : s[3], "pW" : s[4], "vol" : s[0] * s[1] * dIn });
            }
        }
        candidates = sort(candidates, function(a, b) { return a.vol - b.vol; });
        if (definition.minH != undefined)
        {
            var keep = [];
            for (var c in candidates)
                if (c.H >= definition.minH - 0.01 && c.W >= definition.minW - 0.01)
                    keep = append(keep, c);
            candidates = keep;
        }

        const evaluate = function(c is map) returns map
            {
                const usableD = c.D * 25.4 - 2 * WALL_T - PANEL_STANDOFF - PANEL_T - doorClr;
                const A = (c.H * c.W + 2 * c.W * c.D + 2 * c.H * c.D) * 0.0254 * 0.0254;
                const dT = heat / (K_ENCL * A);
                var fails = [];
                if (c.pW * 25.4 < reqW)
                    fails = append(fails, "panel width " ~ toString(c.pW) ~ " in < " ~ toString(roundToPrecision(reqW / 25.4, 1)) ~ " in");
                if (c.pH * 25.4 < reqH)
                    fails = append(fails, "panel height " ~ toString(c.pH) ~ " in < " ~ toString(roundToPrecision(reqH / 25.4, 1)) ~ " in");
                if (usableD < maxD)
                    fails = append(fails, "usable depth " ~ toString(roundToPrecision(usableD, 0)) ~ " mm < " ~ toString(maxD) ~ " mm");
                if (definition.ambient + dT > definition.tMax)
                    fails = append(fails, "internal " ~ toString(roundToPrecision(definition.ambient + dT, 1)) ~ " C > " ~ toString(definition.tMax) ~ " C; add fan or A/C");
                return { "fails" : fails, "dT" : dT };
            };

        var pick = undefined;
        var pickEval = undefined;
        if (definition.autoSize)
        {
            for (var c in candidates)
            {
                const ev = evaluate(c);
                if (size(ev.fails) == 0)
                {
                    pick = c;
                    pickEval = ev;
                    break;
                }
            }
            if (pick == undefined)
                throw regenError("No standard wall-mount enclosure fits: needs panel " ~ toString(roundToPrecision(reqW / 25.4, 1)) ~
                        " x " ~ toString(roundToPrecision(reqH / 25.4, 1)) ~ " in and " ~ toString(roundToPrecision(heat, 1)) ~ " W dissipation");
        }
        else
        {
            const sizeMap = {
                    (HoffmanSize.S16x12) : 0, (HoffmanSize.S20x16) : 1, (HoffmanSize.S20x20) : 2, (HoffmanSize.S24x20) : 3,
                    (HoffmanSize.S24x24) : 4, (HoffmanSize.S30x24) : 5, (HoffmanSize.S30x30) : 6, (HoffmanSize.S36x24) : 7,
                    (HoffmanSize.S36x30) : 8, (HoffmanSize.S42x30) : 9, (HoffmanSize.S42x36) : 10, (HoffmanSize.S48x36) : 11,
                    (HoffmanSize.S60x36) : 12 };
            const depthMap = { (HoffmanDepth.D6) : 6, (HoffmanDepth.D8) : 8, (HoffmanDepth.D10) : 10, (HoffmanDepth.D12) : 12, (HoffmanDepth.D16) : 16 };
            const sizeIdx = sizeMap[definition.encSize];
            const depthIn = depthMap[definition.depth];
            const s = HOFFMAN_SIZES[sizeIdx];
            if (!isIn(depthIn, s[2]))
                throw regenError(toString(s[0]) ~ " x " ~ toString(s[1]) ~ " is not offered " ~ toString(depthIn) ~ " in deep", ["depth"]);
            pick = { "H" : s[0], "W" : s[1], "D" : depthIn, "pH" : s[3], "pW" : s[4] };
            pickEval = evaluate(pick);
            if (size(pickEval.fails) > 0)
                throw regenError("Selected enclosure fails: " ~ joinStrings(pickEval.fails, "; "), ["encSize"]);
        }

        // ---------------- Geometry ----------------
        const H = mm(pick.H * 25.4);
        const W = mm(pick.W * 25.4);
        const D = mm(pick.D * 25.4);
        const t = mm(WALL_T);
        const z0 = 0 * meter;
        const world = coordSystem(vector(0, 0, 0) * meter, vector(1, 0, 0), vector(0, 0, 1));

        // Enclosure: 14 ga body with radiused edges and formed flange, body-side hinges, feet + strut stand
        const Wn = pick.W * 25.4;
        const Hn = pick.H * 25.4;
        const Dn = pick.D * 25.4;
        const encl = buildEnclosureBody(context, id + "encl", Wn, Hn, Dn, WALL_T);
        setProperty(context, { "entities" : encl, "propertyType" : PropertyType.NAME,
                    "value" : "Enclosure " ~ toString(pick.H) ~ "x" ~ toString(pick.W) ~ "x" ~ toString(pick.D) ~ (pick.H > 70 ? " floor-standing (Rittal TS 8 class), plinth 100" : " nVent HOFFMAN wall-mount, 14 ga") });
        setProperty(context, { "entities" : encl, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.88, 0.88, 0.86) });
        buildHingeBody(context, id + "hingeBody", Hn, Dn);
        var posts = [];
        if (definition.stand)
            posts = buildMounting(context, id + "mount", Wn, Hn, Dn, definition.standElev / millimeter);

        // Cable glands in the bottom, one per field cable (sized from the cable type), 2 rows
        var glands = [];
        if (definition.cables != undefined && definition.cables.csvData != undefined)
        {
            for (var r in definition.cables.csvData)
            {
                const cab = cellStr(r, 0);
                if (cab == "" || cab == "Cable")
                    continue;
                glands = append(glands, { "cable" : cab, "od" : cableOD(cellStr(r, 3)), "ctype" : cellStr(r, 3), "field" : cellStr(r, 2) });
            }
        }
        const nPerRow = ceil(size(glands) / 2);
        var glandInfo = [];
        for (var gi = 0; gi < size(glands); gi += 1)
        {
            const g = glands[gi];
            const thread = g.od <= 8 ? 16 : (g.od <= 12 ? 20 : 25);
            const af = thread == 16 ? 19 : (thread == 20 ? 24 : 30);
            const rowN = gi < nPerRow ? 0 : 1;
            const col = rowN == 0 ? gi : gi - nPerRow;
            const nIn = rowN == 0 ? nPerRow : size(glands) - nPerRow;
            const gx = Wn / 2 + (col - (nIn - 1) / 2) * 42;
            const gy = rowN == 0 ? -Dn * 0.35 : -Dn * 0.7;
            buildGland(context, id + ("gland" ~ gi), gx, gy, WALL_T, thread, af, g.cable);
            glandInfo = append(glandInfo, { "cable" : g.cable, "thread" : thread, "od" : g.od, "x" : gx, "y" : gy, "field" : g.field, "ctype" : g.ctype });
        }
        if (size(glands) > 0)
        {
            for (var gi = 0; gi < size(glandInfo); gi += 1)
            {
                wcyl(context, id + "glandHole" + ("g" ~ gi), vector(glandInfo[gi].x, glandInfo[gi].y, -1), vector(glandInfo[gi].x, glandInfo[gi].y, WALL_T + 1),
                    glandInfo[gi].thread / 2 + 0.25);
            }
            opBoolean(context, id + "glandCut", { "tools" : qCreatedBy(id + "glandHole", EntityType.BODY), "targets" : encl,
                        "operationType" : BooleanOperationType.SUBTRACTION });
        }

        // Back panel
        const pW = mm(pick.pW * 25.4);
        const pH = mm(pick.pH * 25.4);
        const yFace = -(t + mm(PANEL_STANDOFF) + mm(PANEL_T));
        const x0 = (W - pW) / 2;
        const zb = (H - pH) / 2;
        boxL(context, id + "panel", world, v3(x0, yFace, zb), v3(x0 + pW, yFace + mm(PANEL_T), zb + pH));
        const panel = qCreatedBy(id + "panel", EntityType.BODY);
        setProperty(context, { "entities" : panel, "propertyType" : PropertyType.NAME,
                    "value" : "Back panel A" ~ toString(pick.H) ~ "P" ~ toString(pick.W) ~ " " ~ toString(pick.pH) ~ "x" ~ toString(pick.pW) });
        setProperty(context, { "entities" : panel, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.97, 0.97, 0.97) });

        // Panel frame: x right, y up, z out of panel
        const pcs = coordSystem(vector(x0, yFace, zb), vector(1, 0, 0), vector(0, -1, 0));
        const m = mm(EDGE_MARGIN);
        const dw = definition.ductW;
        const dh = definition.ductH;
        const pitch = mm(12.7);
        const slotW = mm(5);   // 12.7 mm pitch, 5 mm slots -> 7.7 mm fingers
        const railH = definition.deepRail ? mm(15) : mm(7.5);

        // Vertical ducts left and right
        const vLen = pH - 2 * m;
        for (var sideIdx in [0, 1])
        {
            const uC = sideIdx == 0 ? m + dw / 2 : pW - m - dw / 2;
            const vcs = coordSystem(toWorld(pcs, v3(uC, m, z0)), yAxis(pcs), pcs.zAxis);
            buildWireDuct(context, id + ("vduct" ~ toString(sideIdx)), vcs, vLen, dw, dh, mm(2), pitch, slotW, mm(8));
        }

        // Rows stacked from the top, spare height spread evenly into clearances
        const hLen = pW - 2 * m - 2 * dw;
        const uStart = m + dw;
        const extra = (pH / millimeter - reqH) / (2 * size(rows));
        const clrEff = mm(clr + max(extra, 0));
        var vCursor = pH - m;
        var slotCount = 0;
        var devPos = {};
        var rowGeom = [];
        var hDuctZ = [toWorld(pcs, v3(z0, vCursor - dw / 2, z0))[2] / millimeter];
        hDuct(context, id + "hduct0", pcs, uStart, vCursor, hLen, dw, dh);
        vCursor -= dw;
        for (var ri = 0; ri < size(rows); ri += 1)
        {
            const rw = rows[ri];
            const rowH = mm(rw.h);
            const vC = vCursor - clrEff - rowH / 2;
            // Devices along the row
            var u = uStart + mm(5) + mm(END_STOP);
            var railEnd = uStart + hLen - mm(5);
            for (var k = 0; k < size(rw.refs); k += 1)
            {
                const ref = rw.refs[k];
                const dv = devs[ref];
                const L = DEVICE_LIB[dv.key];
                const wDev = mm(deviceWidth(dv.key, dv.qty));
                if (k == rw.nDin && L.mount == "PANEL")
                    railEnd = u - mm(DEV_GAP);
                const uC = u + wDev / 2;
                const zDev = L.mount == "PANEL" ? z0 : railH;
                const scs = coordSystem(toWorld(pcs, v3(uC, vC, zDev)), pcs.xAxis, pcs.zAxis);
                devPos[ref] = { "x" : toWorld(pcs, v3(uC, vC, zDev))[0] / millimeter, "z" : toWorld(pcs, v3(uC, vC, zDev))[2] / millimeter,
                                "front" : toWorld(pcs, v3(uC, vC, zDev + mm(L.d)))[1] / millimeter };
                const mcId = id + ("slot" ~ toString(slotCount));
                opMateConnector(context, mcId, { "coordSystem" : scs, "owner" : panel });
                setProperty(context, { "entities" : qCreatedBy(mcId, EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "SLOT " ~ ref });
                if (definition.showDevices)
                    buildDevice(context, id + ("dev" ~ toString(slotCount)), scs, dv.key, dv.qty, ref);
                slotCount += 1;
                u += wDev + mm(DEV_GAP);
            }
            rowGeom = append(rowGeom, { "refs" : rw.refs, "zc" : toWorld(pcs, v3(uStart, vC, z0))[2] / millimeter, "h" : rw.h,
                        "clrEff" : clrEff / millimeter });
            // Rail for this row
            const rcs = coordSystem(toWorld(pcs, v3(uStart + mm(5), vC, z0)), pcs.xAxis, pcs.zAxis);
            const rail = buildDinRail(context, id + ("rail" ~ toString(ri)), rcs, railEnd - uStart - mm(5), definition.deepRail, true);
            setProperty(context, { "entities" : rail, "propertyType" : PropertyType.NAME, "value" : "DIN rail row " ~ toString(ri + 1) });
            setProperty(context, { "entities" : rail, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.75, 0.76, 0.78) });
            vCursor = vCursor - 2 * clrEff - rowH;
            hDuctZ = append(hDuctZ, toWorld(pcs, v3(z0, vCursor - dw / 2, z0))[2] / millimeter);
            hDuct(context, id + ("hduct" ~ toString(ri + 1)), pcs, uStart, vCursor, hLen, dw, dh);
            vCursor -= dw;
        }

        // Door: flanged pan, gasket, IEC 22.3 mm cut-outs with anti-rotation notch, disconnect handle, hinges,
        // quarter-turn latch + hasp. Operators: grid of 4 per row, 60 mm pitch, 75 mm rows, upper half.
        var doorPts = [];
        const perRow = 4;
        for (var i = 0; i < size(doorRefs); i += 1)
        {
            const col = i % perRow;
            const rowN = floor(i / perRow);
            const nInRow = min(perRow, size(doorRefs) - rowN * perRow);
            doorPts = append(doorPts, [Wn / 2 + (col - (nInRow - 1) / 2) * 60, Hn - 120 - rowN * 75, "IEC"]);
        }
        var handleRef = undefined;
        for (var ref in order)
        {
            if ((devs[ref].key == "DISC_3P_25A" || devs[ref].key == "DISC_3P_63A") && devPos[ref] != undefined && handleRef == undefined)
                handleRef = ref;
        }
        var cutouts = doorPts;
        if (handleRef != undefined)
            cutouts = append(cutouts, [devPos[handleRef].x, devPos[handleRef].z, "HANDLE"]);
        var doorInfo = { "operators" : [], "handle" : undefined };
        if (definition.showDoor)
        {
            const dr = buildDoor(context, id + "door", Wn, Hn, Dn, WALL_T, cutouts);
            const door = dr.door;
            const yfN = dr.yf;
            var swing = [dr.parts];
            for (var i = 0; i < size(doorRefs); i += 1)
            {
                const dcs = coordSystem(vector(doorPts[i][0], yfN, doorPts[i][1]) * millimeter, vector(1, 0, 0), vector(0, -1, 0));
                const mcId = id + ("doorMC" ~ toString(i));
                opMateConnector(context, mcId, { "coordSystem" : dcs, "owner" : door });
                setProperty(context, { "entities" : qCreatedBy(mcId, EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "DOOR " ~ doorRefs[i] });
                swing = append(swing, qCreatedBy(mcId, EntityType.BODY));
            }
            for (var i = 0; i < size(doorRefs); i += 1)
            {
                const dv = devs[doorRefs[i]];
                const L = DEVICE_LIB[dv.key];
                doorInfo.operators = append(doorInfo.operators, { "ref" : doorRefs[i], "key" : dv.key, "x" : doorPts[i][0], "z" : doorPts[i][1],
                            "depth" : L.d, "bezel" : L.w });
                if (definition.showDevices)
                {
                    const dcs = coordSystem(vector(doorPts[i][0], yfN, doorPts[i][1]) * millimeter, vector(1, 0, 0), vector(0, -1, 0));
                    const res = buildDevice(context, id + ("doorDev" ~ toString(i)), dcs, dv.key, dv.qty, doorRefs[i]);
                    swing = append(swing, qCreatedBy(id + ("doorDev" ~ toString(i)), EntityType.BODY));
                    if (dv.key == "ESTOP")
                    {
                        // yellow 60 mm legend plate "EMERGENCY STOP" behind the mushroom (IEC 60947-5-5)
                        wcyl(context, id + ("legend" ~ i), vector(doorPts[i][0], yfN, doorPts[i][1]), vector(doorPts[i][0], yfN - 1, doorPts[i][1]), 30);
                        setProperty(context, { "entities" : qCreatedBy(id + ("legend" ~ i), EntityType.BODY), "propertyType" : PropertyType.NAME,
                                    "value" : "Legend plate 60 mm EMERGENCY STOP" });
                        paint(context, qCreatedBy(id + ("legend" ~ i), EntityType.BODY), color(0.95, 0.8, 0.1));
                        swing = append(swing, qCreatedBy(id + ("legend" ~ i), EntityType.BODY));
                    }
                }
            }
            // door bonding jumper (NFPA 79 8.2.1.3): 1/4-20 studs on the body side wall and the door, 6 AWG flat braid
            const bz = Hn * 0.2 + 70;
            wcyl(context, id + "bondStudBody", vector(WALL_T, -Dn + 30, bz), vector(WALL_T + 14, -Dn + 30, bz), 3.2);
            wcyl(context, id + "bondStudDoor", vector(26, yfN + WALL_T, bz), vector(26, yfN + WALL_T + 14, bz), 3.2);
            wbox(context, id + "bondBraid" + "a", 22, yfN + WALL_T + 10, bz - 6, 29, -Dn + 33, bz + 6);
            wbox(context, id + "bondBraid" + "b", WALL_T + 8, -Dn + 27, bz - 6, 29, -Dn + 33, bz + 6);
            const braid = unionUnder(context, id + "bondBraid", vector(25, -Dn + 30, bz));
            for (var bq in [qCreatedBy(id + "bondStudBody", EntityType.BODY), qCreatedBy(id + "bondStudDoor", EntityType.BODY)])
            {
                setProperty(context, { "entities" : bq, "propertyType" : PropertyType.NAME, "value" : "Ground stud 1/4-20, welded" });
                paint(context, bq, color(0.72, 0.6, 0.3));
            }
            setProperty(context, { "entities" : braid, "propertyType" : PropertyType.NAME, "value" : "Door bonding jumper, 6 AWG tinned flat braid" });
            paint(context, braid, color(0.75, 0.7, 0.55));
            swing = append(swing, qCreatedBy(id + "bondStudDoor", EntityType.BODY));
            if (handleRef != undefined)
            {
                swing = append(swing, buildDisconnectHandle(context, id + "discHandle", devPos[handleRef].x, devPos[handleRef].z, yfN));
                doorInfo.handle = { "ref" : handleRef, "x" : devPos[handleRef].x, "z" : devPos[handleRef].z };
            }
            if (definition.doorOpen > 0.5 * degree)
                opTransform(context, id + "doorSwing", { "bodies" : qUnion(swing),
                            "transform" : rotationAround(line(vector(HINGE_X, -Dn - 10, 0) * millimeter, vector(0, 0, 1)), -definition.doorOpen) });
        }
        // published for the electrical checks (Panel Electrical Checks feature)
        setVariable(context, "cabinetLayout", { "W" : Wn, "H" : Hn, "D" : Dn, "doorFace" : -Dn - DOOR_PAN, "doorPts" : doorPts,
                    "operators" : doorInfo.operators, "handle" : doorInfo.handle, "devPos" : devPos, "glands" : glandInfo,
                    "rows" : rows, "heat" : heat, "posts" : posts, "stand" : definition.stand,
                    "standElev" : definition.stand ? definition.standElev / millimeter : 0, "panelFace" : yFace / millimeter,
                    "railH" : railH / millimeter, "ductW" : ductW, "ductH" : definition.ductH / millimeter, "clear" : clr, "rowGeom" : rowGeom,
                    "panelW" : pick.pW * 25.4, "panelH" : pick.pH * 25.4, "tMax" : definition.tMax, "ambient" : definition.ambient,
                    "dT" : pickEval.dT, "wireCount" : wireCount, "bonding" : definition.showDoor,
                    "hDuctZ" : hDuctZ, "vDuctX" : [(x0 + m + dw / 2) / millimeter, (x0 + pW - m - dw / 2) / millimeter],
                    "ductDepth" : dh / millimeter, "ductWidth" : dw / millimeter, "hDuctX" : [(x0 + uStart) / millimeter, (x0 + uStart + hLen) / millimeter],
                    "doorOpen" : definition.showDoor ? definition.doorOpen / degree : 0 });

        // ---------------- Duct fill (conservative: every wire through one duct) ----------------
        const ductInner = (definition.ductW / millimeter - 4) * (definition.ductH / millimeter - 2);
        const fill = wireArea / ductInner;
        if (fill > definition.fillMax)
            reportFeatureWarning(context, id, "Duct fill " ~ toString(roundToPrecision(fill * 100, 0)) ~ " % exceeds " ~
                    toString(roundToPrecision(definition.fillMax * 100, 0)) ~ " % if all wires share one duct; widen duct");

        setVariable(context, "cabinetHeat", heat);
        setVariable(context, "cabinetDeltaT", pickEval.dT);
        setVariable(context, "cabinetDuctFill", fill);
        setVariable(context, "cabinetH", H);
        setVariable(context, "cabinetW", W);
        setVariable(context, "cabinetD", D);
        reportFeatureInfo(context, id, "Enclosure " ~ toString(pick.H) ~ "x" ~ toString(pick.W) ~ "x" ~ toString(pick.D) ~
                " in, panel A" ~ toString(pick.H) ~ "P" ~ toString(pick.W) ~ " | " ~ toString(roundToPrecision(heat, 1)) ~ " W, dT " ~
                toString(roundToPrecision(pickEval.dT, 1)) ~ " K | " ~ toString(wireCount) ~ " wires checked, fill " ~
                toString(roundToPrecision(fill * 100, 0)) ~ " %");
    });

// -----------------------------------------------------------------------------
// Feature: Electrical library demo (no inputs; REST-insertable review of the library)
// One slotted DIN rail with every DIN device, a wire duct above it, the panel-mount
// transformer beside it and the door devices in a row below.
// -----------------------------------------------------------------------------
annotation { "Feature Type Name" : "Electrical Library Demo", "Feature Type Description" : "Every library device on a DIN rail with a wire duct, for review" }
export const electricalLibraryDemo = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Prompt", "Default" : "Set up the an earlier project electrical files as a series of Onshape documents: library document with this Feature Studio" }
        definition.prompt is string;
    }
    {
        // local frame: x along the rail, y up the panel, z out of the panel (world -Y)
        const X = vector(1, 0, 0);
        const Z = vector(0, -1, 0);
        var xRail = 0;
        var xDoor = 0;
        var n = 0;
        var dinKeys = [];
        for (var key in keys(DEVICE_LIB))
        {
            const L = DEVICE_LIB[key];
            const qty = isTerminalType(key) ? 8 : 1;
            const w = deviceWidth(key, qty);
            var org;
            if (L.mount == "DOOR")
            {
                org = vector(xDoor + w / 2, 0, -260);
                xDoor = xDoor + w + 20;
            }
            else if (L.mount == "PANEL")
                org = vector(-(w / 2 + 40), 0, 0);
            else
            {
                org = vector(xRail + w / 2, 0, 0);
                xRail = xRail + w + DEV_GAP;
                dinKeys = append(dinKeys, key);
            }
            buildDevice(context, id + ("dev" ~ n), coordSystem(org * millimeter, X, Z), key, qty, key);
            n += 1;
        }
        const railLen = mm(xRail + 2 * END_STOP);
        buildDinRail(context, id + "rail", coordSystem(vector(-END_STOP, 0, 0) * millimeter, X, Z), railLen, false, true);
        buildWireDuct(context, id + "duct", coordSystem(vector(-END_STOP, 0, 120) * millimeter, X, Z), railLen,
            1.5 * inch, 3 * inch, mm(2), mm(12.7), mm(5), mm(8));
        reportFeatureInfo(context, id, toString(n) ~ " library devices (" ~ toString(size(dinKeys)) ~ " on the DIN rail), rail " ~
            toString(roundToPrecision(xRail + 2 * END_STOP, 0)) ~ " mm");
    }, { "prompt" : "Set up the an earlier project electrical files as a series of Onshape documents: library document with this Feature Studio" });
