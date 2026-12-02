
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
        "promptSummary" : "Spec-in feature for a robotic-arm amusement ride (6-axis KUKA robotic arm ride): use-case questions drive payload, reach, joint torques, speeds, ranges and ASTM F2291 checks; publishes spec_* variables.",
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

annotation { "Table Type Name" : "Robot Spec Requirements" }
export const robotSpecTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "spec_report", "Robot Spec Requirements", "Robot Arm Specification");
    });
