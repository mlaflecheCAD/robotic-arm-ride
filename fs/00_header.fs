FeatureScript 3083;
import(path : "onshape/std/geometry.fs", version : "3083.0");

/*
 * 6-AXIS ROBOTIC ARM RIDE FAMILY
 *
 * Four custom features for a robotic-arm amusement ride (KUKA 6-Axis Robotic Arm Ride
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
