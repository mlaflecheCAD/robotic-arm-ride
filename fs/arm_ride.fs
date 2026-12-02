FeatureScript 3083;
import(path : "onshape/std/geometry.fs", version : "3083.0");

/*
 * ROBOTIC ARM RIDE ARM FAMILY
 *
 * Four custom features for a robotic-arm amusement ride (industrial robot ride
 * style), linked by Part Studio variables:
 *   1. Robot Arm Specification  -> spec_*   (use-case questions, F2291 checks)
 *   2. Six-Axis Robot Arm       -> arm_*    (reads spec_*)
 *   3. Ride Seat End Effector   -> ee_*     (reads spec_*, arm_*)
 *   4. Mount Joint              -> mount_*  (reads spec_*, arm_*, ee_*)
 * Spec in, geometry out: calculations drive geometry; validation gates throw a
 * regen error naming the failed check (or report it in Design study mode).
 *
 * Basis: ASTM F2291-06a (public copy; verify against the current edition before
 * release) - Figs. 2, 6-10 acceleration limits, 8.6 patron weights, 8.16 impact
 * factor, 8.24 load factors. Rider envelope: ANSUR II (2012) seated percentiles;
 * mass cross-check CDC NHANES 2015-2018. Robot classes: typical catalog values
 * (approximate), ride ceiling = 600 kg passenger-rated six-axis class.
 *
 * CHANGELOG (newest first)
 * v0.4 2026-10-08  Feature 4 Mount Joint (pedestal column + anchors, linear track with
 *                  profile-rail guides and carriage, turntable with slewing bearing),
 *                  sized for the overturning moment and gated on anchor, guide or
 *                  bearing capacity; MOUNT_TOP, J0 (+ J0_BASE and rcJoint attributes
 *                  when moving). Footrest hangers now overlap the plate (were loose).
 *                  Torque gates allow a 1e-6 relative tie (industrial J6 equals its
 *                  limit by construction and failed on rounding).
 * v0.3 2026-10-08  Feature 3 Ride Seat End Effector (adapter + frame, FRP seat shells
 *                  from the ANSUR II envelope, OTS or lap restraint, footrest; CG, mass,
 *                  inertia with riders -> ee_*; J2-J6 re-check; EE_MOUNT). Industrial
 *                  case builds adapter + payload dummy. Arm base sized from the shoulder
 *                  section and shoulder casting hollowed (was 1385 kg). Spec J6 one-rider
 *                  eccentricity 0.33 m + 5 % of seat mass.
 * v0.2 2026-10-08  Feature 2 Six-Axis Robot Arm (7 named links, J1-J6 + J*_C mate
 *                  connectors with rcJoint range attributes, ISO 9409-1 style flange,
 *                  reach + torque gates) and Robot Arm Summary table. Spec T4/T5 now
 *                  include a wrist-link mass estimate; tables share rcReportTable.
 * v0.1 2026-10-08  Feature 1 Robot Arm Specification + Robot Spec Requirements
 *                  table. Variable contract approved 2026-10-08 (doc Notes).
 */

// ---------------------------------------------------------------- shared helpers

const RC_G = 9.80665;                 // m/s2
const RC_LB300_KG = 136.078;          // F2291 8.6.8 large adult, strength case
const RC_LB170_KG = 77.111;           // F2291 8.6.1 adult, fatigue case

/** [rated payload kg, min reach m, max reach m, arm mass kg] - typical catalog values (approx.). */
const RC_CLASSES = [[10, 0.9, 2.0, 55], [20, 1.4, 3.1, 250], [60, 2.0, 2.9, 650], [120, 2.5, 3.1, 1050],
                    [210, 2.6, 3.3, 1150], [300, 2.5, 3.1, 1200], [500, 2.8, 3.4, 2350], [600, 2.8, 3.4, 2650],
                    [1000, 3.2, 3.6, 4690]];
const RC_CEIL_RIDE_KG = 600;
const RC_CEIL_IND_KG = 1000;

/** Link proportions as fractions of reach R (J1 axis to wrist center at full extension). */
const RC_LINK_FRAC = { "a1" : 0.15, "L2" : 0.42, "L3" : 0.43, "d6" : 0.085, "h2" : 0.37 };
/** Arm mass fractions used for the spec-stage torque estimate. */
const RC_MASS_FRAC = { "upper" : 0.20, "fore" : 0.15, "wrist" : 0.07 };

/** F2291-06a sustained limits, [duration s, |g|] break points (Figs. 8-10). */
const RC_GZ_POS = [[0.2, 6.0], [1.0, 6.0], [2.0, 4.0], [4.0, 4.0], [5.0, 3.0], [11.8, 3.0], [12.0, 2.0]];
const RC_GZ_POS_AFTER_NEG = [[0.2, 5.0], [1.0, 5.0], [2.5, 2.0], [6.0, 2.0]];
const RC_GZ_NEG = [[0.2, 2.0], [0.5, 1.5], [4.0, 1.5], [7.0, 1.1]];
const RC_GY = [[0.2, 3.0], [1.0, 3.0], [2.0, 2.0]];

/** ANSUR II (2012) seated dimensions, m. */
const RC_ENVELOPE = { "sitHeight" : 0.977, "shoulderHeight" : 0.653, "shoulderHeightMin" : 0.515, "seatWidth" : 0.456,
                      "shoulderBreadth" : 0.567, "seatDepth" : 0.548, "buttockKnee" : 0.669, "kneeHeight" : 0.602,
                      "footLength" : 0.293, "minRiderHeight" : 1.219 };

function rcF(v is number, places is number) returns string
{
    return toString(roundToPrecision(v, places));
}

function rcJoin(a is array, sep is string) returns string
{
    var out = "";
    for (var i = 0; i < size(a); i += 1)
        out = out ~ (i == 0 ? "" : sep) ~ a[i];
    return out;
}

/** Piecewise-linear limit curve, clamped at both ends. */
function rcCurve(pts is array, t is number) returns number
{
    if (t <= pts[0][0])
        return pts[0][1];
    for (var i = 0; i < size(pts) - 1; i += 1)
    {
        if (t <= pts[i + 1][0])
            return pts[i][1] + (pts[i + 1][1] - pts[i][1]) * (t - pts[i][0]) / (pts[i + 1][0] - pts[i][0]);
    }
    return pts[size(pts) - 1][1];
}

function rcGate(name is string, ok is boolean, value is string, limit is string, fix is string) returns map
{
    return { "name" : name, "ok" : ok, "value" : value, "limit" : limit, "fix" : fix };
}

function rcRow(q is string, v is string, l is string) returns map
{
    return { "q" : q, "v" : v, "l" : l, "s" : "" };
}

// ================================================================ 1. ROBOT ARM SPECIFICATION

export enum RcApp
{
    annotation { "Name" : "Amusement ride" }
    RIDE,
    annotation { "Name" : "Pick and place" }
    PICK_PLACE,
    annotation { "Name" : "Palletizing" }
    PALLETIZING,
    annotation { "Name" : "Welding" }
    WELDING
}

export enum RcMount
{
    annotation { "Name" : "Floor pedestal" }
    PEDESTAL,
    annotation { "Name" : "Linear track (7th axis)" }
    TRACK,
    annotation { "Name" : "Turntable" }
    TURNTABLE
}

export enum RcRiders
{
    annotation { "Name" : "1 rider" }
    ONE,
    annotation { "Name" : "2 riders" }
    TWO
}

export enum RcRestraint
{
    annotation { "Name" : "Over-shoulder + lap (Class 5)" }
    OTS,
    annotation { "Name" : "Lap bar (Class 4)" }
    LAP
}

const RC_APP_TEXT = { RcApp.RIDE : "RIDE", RcApp.PICK_PLACE : "PICK_PLACE", RcApp.PALLETIZING : "PALLETIZING", RcApp.WELDING : "WELDING" };
const RC_MOUNT_TEXT = { RcMount.PEDESTAL : "PEDESTAL", RcMount.TRACK : "TRACK", RcMount.TURNTABLE : "TURNTABLE" };
/** Industrial recommended values: payload kg, CG offset along tool axis m, reach m. */
const RC_IND_DEFAULTS = { "PICK_PLACE" : [10, 0.10, 1.4], "PALLETIZING" : [180, 0.30, 3.2], "WELDING" : [8, 0.12, 1.8] };

annotation { "Feature Type Name" : "Robot Arm Specification", "Feature Type Description" :
        "Use-case questions for a six-axis robot (amusement ride or industrial). Derives payload, reach, link lengths, joint torques, speeds and ranges, checks ASTM F2291 rider limits, and publishes spec_* variables for the arm, seat and mount features." }
export const robotArmSpec = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Group Name" : "Use case", "Collapsed By Default" : false }
        {
            annotation { "Name" : "Application" }
            definition.app is RcApp;
            annotation { "Name" : "Mounting" }
            definition.mount is RcMount;
            annotation { "Name" : "Number of axes" }
            isInteger(definition.axes, { (unitless) : [4, 6, 7] } as IntegerBoundSpec);
            annotation { "Name" : "Use recommended values", "Default" : true }
            definition.useRecommended is boolean;
        }

        if (definition.app == RcApp.RIDE)
        {
            annotation { "Group Name" : "Riders and g-loads", "Collapsed By Default" : false }
            {
                annotation { "Name" : "Riders per arm", "UIHint" : ["HORIZONTAL_ENUM"] }
                definition.riders is RcRiders;
                annotation { "Name" : "Restraint" }
                definition.restraint is RcRestraint;
                annotation { "Name" : "Inversions (riders upside-down)", "Default" : true }
                definition.inversions is boolean;
                annotation { "Name" : "Peak g, eyes down (net, incl. gravity)" }
                isReal(definition.gPeak, { (unitless) : [1.0, 2.0, 7.0] } as RealBoundSpec);
                annotation { "Name" : "Peak duration (s)" }
                isReal(definition.gPeakDur, { (unitless) : [0.2, 1.0, 60] } as RealBoundSpec);
                annotation { "Name" : "Max sustained g (net)" }
                isReal(definition.gSustained, { (unitless) : [1.0, 1.5, 6.0] } as RealBoundSpec);
                annotation { "Name" : "Max lift g, eyes up (magnitude)" }
                isReal(definition.gLift, { (unitless) : [0.0, 1.0, 3.0] } as RealBoundSpec);
                annotation { "Name" : "Longest inverted / lift hold (s)" }
                isReal(definition.liftHold, { (unitless) : [0.2, 2.0, 90] } as RealBoundSpec);
                annotation { "Name" : "Max lateral g (magnitude)" }
                isReal(definition.gLateral, { (unitless) : [0.0, 1.0, 3.0] } as RealBoundSpec);
                annotation { "Name" : "Max joint speed, J1-J3 (deg/s)" }
                isReal(definition.jointSpeed, { (unitless) : [5, 60, 180] } as RealBoundSpec);
                annotation { "Name" : "Ride duration (s)" }
                isReal(definition.rideDuration, { (unitless) : [10, 120, 600] } as RealBoundSpec);
                if (!definition.useRecommended)
                {
                    annotation { "Name" : "Design rider mass (kg)" }
                    isReal(definition.riderMass, { (unitless) : [40, 136.078, 200] } as RealBoundSpec);
                    annotation { "Name" : "Seat + restraint + adapter mass (kg)" }
                    isReal(definition.eeMass, { (unitless) : [20, 200, 600] } as RealBoundSpec);
                    annotation { "Name" : "Seat CG from flange, along tool axis" }
                    isLength(definition.eeCgZ, { (meter) : [0.0, 0.6, 2.0] } as LengthBoundSpec);
                    annotation { "Name" : "Seat CG from flange, lateral" }
                    isLength(definition.eeCgX, { (meter) : [0.0, 0.0, 1.0] } as LengthBoundSpec);
                }
            }
        }
        else
        {
            annotation { "Group Name" : "Payload", "Collapsed By Default" : false }
            {
                annotation { "Name" : "Peak tool acceleration (g, excl. gravity)" }
                isReal(definition.toolAccel, { (unitless) : [0.0, 0.5, 5.0] } as RealBoundSpec);
                if (!definition.useRecommended)
                {
                    annotation { "Name" : "Payload incl. tooling (kg)" }
                    isReal(definition.payloadMass, { (unitless) : [0.5, 10, 1500] } as RealBoundSpec);
                    annotation { "Name" : "Payload CG from flange, along tool axis" }
                    isLength(definition.payCgZ, { (meter) : [0.0, 0.1, 1.5] } as LengthBoundSpec);
                    annotation { "Name" : "Payload CG from flange, lateral" }
                    isLength(definition.payCgX, { (meter) : [0.0, 0.0, 1.0] } as LengthBoundSpec);
                }
            }
        }

        annotation { "Group Name" : "Reach and height", "Collapsed By Default" : false }
        {
            if (!definition.useRecommended)
            {
                annotation { "Name" : "Required reach (J1 axis to wrist center)" }
                isLength(definition.reach, { (meter) : [0.5, 2.83, 5.0] } as LengthBoundSpec);
                annotation { "Name" : "Shoulder (J2) height above floor" }
                isLength(definition.j2Height, { (meter) : [0.2, 2.05, 6.0] } as LengthBoundSpec);
            }
            if (definition.mount == RcMount.TRACK)
            {
                annotation { "Name" : "Track length" }
                isLength(definition.trackLength, { (meter) : [1.0, 8.0, 60.0] } as LengthBoundSpec);
            }
        }

        annotation { "Group Name" : "Safety and checks", "Collapsed By Default" : true }
        {
            if (!definition.useRecommended)
            {
                annotation { "Name" : "Impact / dynamic factor on payload" }
                isReal(definition.dynFactor, { (unitless) : [1.0, 1.2, 3.0] } as RealBoundSpec);
                annotation { "Name" : "Torque safety factor" }
                isReal(definition.sfTorque, { (unitless) : [1.0, 1.33, 4.0] } as RealBoundSpec);
            }
            annotation { "Name" : "Design study (publish and report instead of blocking)", "Default" : false }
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
        const r = rcSpecCompute(definition);
        var failed = [];
        for (var g in r.gates)
            if (!g.ok)
                failed = append(failed, g);
        if (size(failed) > 0 && !definition.studyMode)
        {
            const g = failed[0];
            throw regenError("Check failed - " ~ g.name ~ ": " ~ g.value ~ " (limit " ~ g.limit ~ "). " ~ g.fix);
        }
        rcSpecPublish(context, r);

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
            reportFeatureInfo(context, id, r.appText ~ ": payload " ~ rcF(r.mP, 0) ~ " kg, " ~ r.classText ~ ", reach " ~
                                           rcF(r.R, 2) ~ " m, J2 torque " ~ rcF(r.T[1] / 1000, 1) ~ " kN m; all checks pass");
    }, {
        "app" : RcApp.RIDE, "mount" : RcMount.PEDESTAL, "axes" : 6, "useRecommended" : true,
        "riders" : RcRiders.TWO, "restraint" : RcRestraint.OTS, "inversions" : true, "gPeak" : 2.0, "gPeakDur" : 1.0,
        "gSustained" : 1.5, "gLift" : 1.0, "liftHold" : 2.0, "gLateral" : 1.0, "jointSpeed" : 60, "rideDuration" : 120,
        "riderMass" : 136.078, "eeMass" : 200, "eeCgZ" : 0.6 * meter, "eeCgX" : 0 * meter,
        "toolAccel" : 0.5, "payloadMass" : 10, "payCgZ" : 0.1 * meter, "payCgX" : 0 * meter,
        "reach" : 2.83 * meter, "j2Height" : 2.05 * meter, "trackLength" : 8 * meter,
        "dynFactor" : 1.2, "sfTorque" : 1.33, "studyMode" : false,
        "promptSummary" : "Spec-in feature for a robotic-arm amusement ride (industrial-robot ride style): use-case questions drive payload, reach, joint torques, speeds, ranges and ASTM F2291 checks; publishes spec_* variables.",
        "promptV1" : "Build 4 FS features (spec, 6-axis arm, ride seat EE, mount joint); F1 asks application, riders, restraint, g-loads, joint speed, duration, payload, reach, axes, mounting; summary table with pass/fail; gates block generation."
    });

/** Fill hidden parameters with their recommended values and derive everything. */
function rcSpecCompute(def is map) returns map
{
    var r = {};
    const ride = def.app == RcApp.RIDE;
    const rec = def.useRecommended;
    r.ride = ride;
    r.appText = RC_APP_TEXT[def.app];
    r.mountText = RC_MOUNT_TEXT[def.mount];
    r.axes = def.axes;
    r.warnings = [];
    var gates = [];

    // ---- payload
    if (ride)
    {
        r.riders = def.riders == RcRiders.TWO ? 2 : 1;
        r.restraint = def.restraint == RcRestraint.OTS ? "OTS" : "LAP";
        r.riderMass = rec ? RC_LB300_KG : def.riderMass;
        r.eeMass = rec ? 60 + 70 * r.riders : def.eeMass;
        r.cgZ = rec ? 0.6 : def.eeCgZ / meter;
        r.cgX = rec ? 0 : def.eeCgX / meter;
        r.mP = r.riders * r.riderMass + r.eeMass;
        r.impact = rec ? 1.2 : def.dynFactor;
        r.gNet = def.gPeak;
    }
    else
    {
        const d = RC_IND_DEFAULTS[r.appText];
        r.riders = 0;
        r.restraint = "NONE";
        r.riderMass = 0;
        r.eeMass = 0;
        r.mP = rec ? d[0] : def.payloadMass;
        r.cgZ = rec ? d[1] : def.payCgZ / meter;
        r.cgX = rec ? 0 : def.payCgX / meter;
        r.impact = rec ? 1.0 : def.dynFactor;
        r.gNet = 1 + def.toolAccel;
    }
    r.sf = rec ? (ride ? 1.33 : 1.25) : def.sfTorque;

    // ---- reach, links, class
    const defaultReach = ride ? 2.83 : RC_IND_DEFAULTS[r.appText][2];
    r.R = rec ? defaultReach : def.reach / meter;
    r.link = { "a1" : RC_LINK_FRAC.a1 * r.R, "L2" : RC_LINK_FRAC.L2 * r.R, "L3" : RC_LINK_FRAC.L3 * r.R,
               "d6" : RC_LINK_FRAC.d6 * r.R, "h2" : RC_LINK_FRAC.h2 * r.R };
    var baseRise = 0;
    if (ride)
        baseRise = def.mount == RcMount.PEDESTAL ? 1.0 : (def.mount == RcMount.TRACK ? 0.8 : 0.6);
    else
        baseRise = def.mount == RcMount.TRACK ? 0.3 : (def.mount == RcMount.TURNTABLE ? 0.25 : 0);
    r.j2Height = rec ? baseRise + r.link.h2 : def.j2Height / meter;
    r.trackLength = def.mount == RcMount.TRACK ? def.trackLength / meter : 0;

    const ceiling = ride ? RC_CEIL_RIDE_KG : RC_CEIL_IND_KG;
    var cls = undefined;
    var payloadOk = false;
    for (var c in RC_CLASSES)
    {
        if (c[0] > ceiling || c[0] < r.mP)
            continue;
        payloadOk = true;
        if (r.R >= c[1] && r.R <= c[2])
        {
            cls = c;
            break;
        }
    }
    gates = append(gates, rcGate("Payload class", r.mP <= ceiling, rcF(r.mP, 0) ~ " kg", rcF(ceiling, 0) ~ " kg " ~ (ride ? "ride" : "industrial") ~ " ceiling",
                                 ride ? "Reduce riders or seat mass, or use a 600 kg passenger-rated class." : "Reduce the payload or split the task."));
    gates = append(gates, rcGate("Reach achievable", !payloadOk || cls != undefined, rcF(r.R, 2) ~ " m",
                                 "reach range of a class carrying " ~ rcF(r.mP, 0) ~ " kg", "Change the required reach or the payload."));
    if (cls == undefined)                                   // a gate has failed: fall back to the largest class allowed
    {
        for (var c in RC_CLASSES)
            if (c[0] <= ceiling)
                cls = c;
    }
    r.classKg = cls[0];
    r.armMass = cls[3];
    r.classText = rcF(cls[0], 0) ~ " kg class";
    gates = append(gates, rcGate("Number of axes", def.axes == 6, def.axes ~ "", "6", "Feature 2 builds six-axis arms only; set 6."));

    // ---- torques (N m), lever arms at full horizontal extension
    const L = r.link;
    const mU = RC_MASS_FRAC.upper * r.armMass;
    const mF = RC_MASS_FRAC.fore * r.armMass;
    const mW = RC_MASS_FRAC.wrist * r.armMass;
    const lever = L.d6 + r.cgZ;
    const rp2 = L.L2 + L.L3 + lever;
    const m2 = r.impact * r.mP * rp2 + mU * L.L2 / 2 + mF * (L.L2 + 0.4 * L.L3) + mW * (L.L2 + L.L3);
    const m3 = r.impact * r.mP * (L.L3 + lever) + mF * 0.4 * L.L3 + mW * L.L3;
    const m1 = r.impact * r.mP * (L.a1 + rp2) + mU * (L.a1 + L.L2 / 2) + mF * (L.a1 + L.L2 + 0.4 * L.L3) + mW * (L.a1 + L.L2 + L.L3);
    const aH = sqrt(max(r.gNet * r.gNet - 1, 0.09));       // horizontal share of the peak, at least 0.3 g
    var ecc = max(r.cgX, 0.05) * r.mP;
    if (r.riders == 2)
        ecc = max(ecc, r.riderMass * 0.33 + r.eeMass * 0.05); // one rider in a two-seat gondola, 0.33 m off axis
    const k = r.sf * RC_G;
    r.Tstatic = [0, RC_G * (r.mP * rp2 + mU * L.L2 / 2 + mF * (L.L2 + 0.4 * L.L3) + mW * (L.L2 + L.L3)),
                 RC_G * (r.mP * (L.L3 + lever) + mF * 0.4 * L.L3 + mW * L.L3), RC_G * r.mP * lever, RC_G * r.mP * lever, RC_G * ecc];
    const mWrist = 0.03 * r.armMass * 0.6 * L.d6;           // wrist + flange links beyond J5 (estimate)
    r.T = [k * aH * m1, k * r.gNet * m2, k * r.gNet * m3, k * r.gNet * (r.impact * r.mP * lever + mWrist),
           k * r.gNet * (r.impact * r.mP * lever + mWrist), k * r.gNet * r.impact * ecc];
    r.mPDesignN = r.mP * RC_G * r.gNet * r.impact;

    // ---- joint speeds and ranges
    if (ride)
    {
        const v = def.jointSpeed;
        r.speed = [v, v, v, 1.5 * v, 1.5 * v, 2 * v];
    }
    else
        r.speed = r.mP <= 20 ? [220, 210, 270, 380, 380, 520] : [105, 101, 107, 136, 130, 206];
    r.jMin = [-185, -75, -150, -350, -125, -350];
    r.jMax = [185, 105, 120, 350, 125, 350];

    // ---- rider g checks (ASTM F2291-06a)
    r.envelope = RC_ENVELOPE;
    if (ride)
    {
        const lift = def.inversions ? max(def.gLift, 1.0) : def.gLift;
        r.gLift = lift;
        r.gSustained = def.gSustained;
        r.gLateral = def.gLateral;
        r.gPeakDur = def.gPeakDur;
        r.liftHold = def.liftHold;
        r.inversions = def.inversions;
        const afterNeg = lift > 0 && def.liftHold >= 3;
        const gzLim = afterNeg ? min(rcCurve(RC_GZ_POS, def.gPeakDur), rcCurve(RC_GZ_POS_AFTER_NEG, def.gPeakDur)) : rcCurve(RC_GZ_POS, def.gPeakDur);
        gates = append(gates, rcGate("Peak g vs F2291 +Gz", def.gPeak <= gzLim, rcF(def.gPeak, 2) ~ " g for " ~ rcF(def.gPeakDur, 1) ~ " s",
                                     rcF(gzLim, 2) ~ " g (Fig. 10" ~ (afterNeg ? ", after 3 s+ of -Gz" : "") ~ ")", "Lower the peak g or shorten it."));
        gates = append(gates, rcGate("Sustained g vs F2291 +Gz steady", def.gSustained <= 2.0, rcF(def.gSustained, 2) ~ " g", "2.0 g beyond 12 s (Fig. 10)",
                                     "Lower the sustained g."));
        gates = append(gates, rcGate("Sustained g not above peak", def.gSustained <= def.gPeak, rcF(def.gSustained, 2) ~ " g", "peak " ~ rcF(def.gPeak, 2) ~ " g",
                                     "Sustained g cannot exceed the peak."));
        const liftLim = rcCurve(RC_GZ_NEG, def.liftHold);
        gates = append(gates, rcGate("Lift g vs F2291 -Gz", lift <= liftLim, rcF(lift, 2) ~ " g for " ~ rcF(def.liftHold, 1) ~ " s" ~ (def.inversions ? " (inverted hang = 1 g)" : ""),
                                     rcF(liftLim, 2) ~ " g base case (Fig. 9)", "Shorten the lift hold or reduce lift g; extended -Gz needs special restraints."));
        const gyLim = rcCurve(RC_GY, def.gPeakDur);
        gates = append(gates, rcGate("Lateral g vs F2291 Gy", def.gLateral <= gyLim, rcF(def.gLateral, 2) ~ " g", rcF(gyLim, 2) ~ " g (Fig. 8)", "Lower the lateral g."));
        const needClass5 = lift > 0.7;
        gates = append(gates, rcGate("Restraint class (F2291 Fig. 2)", !(needClass5 && r.restraint == "LAP"), r.restraint == "OTS" ? "Class 5" : "Class 4 lap bar",
                                     needClass5 ? "Class 5 (lift beyond 0.7 g, 6.4.3.8)" : "Class 4", "Use the over-shoulder + lap restraint."));
        const omega = def.jointSpeed * PI / 180;
        const rRider = r.R + lever;
        const aC = omega * omega * rRider / RC_G;
        r.gCentripetal = sqrt(1 + aC * aC);
        gates = append(gates, rcGate("J1 speed vs sustained g", r.gCentripetal <= def.gSustained, rcF(r.gCentripetal, 2) ~ " g net at " ~ rcF(def.jointSpeed, 0) ~ " deg/s",
                                     rcF(def.gSustained, 2) ~ " g sustained", "Lower the J1 speed or raise the sustained g limit."));
        if (def.rideDuration > 90)
            r.warnings = append(r.warnings, "Ride " ~ rcF(def.rideDuration, 0) ~ " s: F2291 does not address sustained exposure over 90 s; include a biodynamic review");
        r.rideDuration = def.rideDuration;
    }
    r.gates = gates;
    return r;
}

/** Publish the spec_* contract and the table rows. */
function rcSpecPublish(context is Context, r is map)
{
    const Nm = newton * meter;
    var env = {};
    for (var key in keys(r.envelope))
        env[key] = r.envelope[key] * meter;
    var tq = [];
    var sp = [];
    var jmin = [];
    var jmax = [];
    for (var i = 0; i < 6; i += 1)
    {
        tq = append(tq, r.T[i] * Nm);
        sp = append(sp, r.speed[i] * degree / second);
        jmin = append(jmin, r.jMin[i] * degree);
        jmax = append(jmax, r.jMax[i] * degree);
    }
    setVariable(context, "spec_app", r.appText);
    setVariable(context, "spec_mount", r.mountText);
    setVariable(context, "spec_axes", r.axes);
    setVariable(context, "spec_riders", r.riders);
    setVariable(context, "spec_restraint", r.restraint);
    setVariable(context, "spec_riderEnvelope", env);
    setVariable(context, "spec_riderMass", r.riderMass * kilogram);
    setVariable(context, "spec_eeMassEst", r.eeMass * kilogram);
    setVariable(context, "spec_eeCgEst", vector(r.cgX, 0, r.cgZ) * meter);
    setVariable(context, "spec_payloadStatic", r.mP * kilogram);
    setVariable(context, "spec_dynFactor", r.impact);
    setVariable(context, "spec_payloadDesign", r.mPDesignN * newton);
    setVariable(context, "spec_reach", r.R * meter);
    setVariable(context, "spec_j2Height", r.j2Height * meter);
    setVariable(context, "spec_trackLength", r.trackLength * meter);
    setVariable(context, "spec_gNet", r.gNet);
    setVariable(context, "spec_gSustained", r.ride ? r.gSustained : 0);
    setVariable(context, "spec_gPeak", r.ride ? r.gNet : 0);
    setVariable(context, "spec_gPeakDuration", (r.ride ? r.gPeakDur : 0) * second);
    setVariable(context, "spec_gLift", r.ride ? r.gLift : 0);
    setVariable(context, "spec_inversions", r.ride ? r.inversions : false);
    setVariable(context, "spec_rideDuration", (r.ride ? r.rideDuration : 0) * second);
    setVariable(context, "spec_jointMin", jmin);
    setVariable(context, "spec_jointMax", jmax);
    setVariable(context, "spec_jointSpeed", sp);
    setVariable(context, "spec_torqueReq", tq);
    setVariable(context, "spec_sfTorque", r.sf);
    setVariable(context, "spec_classPayload", r.classKg * kilogram);
    setVariable(context, "spec_armMassEst", r.armMass * kilogram);
    setVariable(context, "spec_linkLength", [r.link.a1 * meter, r.link.L2 * meter, r.link.L3 * meter, r.link.d6 * meter, r.link.h2 * meter]);

    // table rows
    var rows = [];
    rows = append(rows, rcRow("Application / mount", r.appText ~ " / " ~ r.mountText, ""));
    if (r.ride)
    {
        rows = append(rows, rcRow("Riders x design mass", r.riders ~ " x " ~ rcF(r.riderMass, 1) ~ " kg", "F2291 8.6.8 (300 lb); fatigue " ~ rcF(RC_LB170_KG, 1) ~ " kg (8.6.1)"));
        rows = append(rows, rcRow("Seat + restraint + adapter (est.)", rcF(r.eeMass, 0) ~ " kg", "Feature 3 replaces with actual"));
        rows = append(rows, rcRow("Restraint", r.restraint == "OTS" ? "Over-shoulder + lap (Class 5)" : "Lap bar (Class 4)", ""));
    }
    rows = append(rows, rcRow("Static payload", rcF(r.mP, 1) ~ " kg", r.classText));
    rows = append(rows, rcRow("Payload CG from flange (lateral, axial)", rcF(r.cgX, 3) ~ ", " ~ rcF(r.cgZ, 3) ~ " m", ""));
    rows = append(rows, rcRow("Design payload force", rcF(r.mPDesignN / 1000, 2) ~ " kN", rcF(r.gNet, 2) ~ " g net x impact " ~ rcF(r.impact, 2) ~ (r.ride ? " (F2291 8.16.1)" : "")));
    rows = append(rows, rcRow("Reach / J2 height", rcF(r.R, 3) ~ " m / " ~ rcF(r.j2Height, 3) ~ " m", ""));
    rows = append(rows, rcRow("Links a1 / L2 / L3 / d6 / h2", rcF(r.link.a1, 3) ~ " / " ~ rcF(r.link.L2, 3) ~ " / " ~ rcF(r.link.L3, 3) ~ " / " ~ rcF(r.link.d6, 3) ~ " / " ~ rcF(r.link.h2, 3) ~ " m", "fractions of reach"));
    rows = append(rows, rcRow("Arm mass (class estimate)", rcF(r.armMass, 0) ~ " kg", "Feature 2 replaces with actual"));
    for (var i = 0; i < 6; i += 1)
        rows = append(rows, rcRow("J" ~ (i + 1) ~ " torque req. / speed / range", rcF(r.T[i] / 1000, 2) ~ " kN m / " ~ rcF(r.speed[i], 0) ~ " deg/s / " ~ rcF(r.jMin[i], 0) ~ " to " ~ rcF(r.jMax[i], 0) ~ " deg",
                                  "SF " ~ rcF(r.sf, 2) ~ (i == 0 ? ", horizontal share of peak" : "")));
    if (r.ride)
    {
        rows = append(rows, rcRow("Rider envelope (P95 sit height / hip width / shoulder ht)", "977 / 456 / 653 mm", "ANSUR II; shoulder restraint adjusts to 515 mm (P5 female)"));
        rows = append(rows, rcRow("Minimum rider height", "1219 mm (48 in)", "F2291 7.1.4.3 limits basis"));
        rows = append(rows, rcRow("Headrest", "required", "+Gx above 1.5 g (Fig. 6 note 1)"));
    }
    for (var g in r.gates)
        rows = append(rows, { "q" : g.name, "v" : g.value, "l" : g.limit, "s" : g.ok ? "PASS" : "FAIL", "fix" : g.fix });
    for (var w in r.warnings)
        rows = append(rows, { "q" : "Warning", "v" : w, "l" : "", "s" : "WARN", "fix" : w });
    setVariable(context, "spec_report", rows);
}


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

