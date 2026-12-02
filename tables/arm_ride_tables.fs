FeatureScript 3083;
import(path : "onshape/std/table.fs", version : "3083.0");
import(path : "onshape/std/context.fs", version : "3083.0");
import(path : "onshape/std/containers.fs", version : "3083.0");
import(path : "onshape/std/math.fs", version : "3083.0");
import(path : "onshape/std/string.fs", version : "3083.0");

/* 6-Axis Robotic Arm Ride Features Tables - custom tables only (split from "arm_ride.fs" so the table does not import geometry.fs).
 * Reads the variables the features publish; add it in the Part Studio from Custom tables. */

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

annotation { "Table Type Name" : "Robot Spec Requirements" }
export const robotSpecTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "spec_report", "Robot Spec Requirements", "Robot Arm Specification");
    });

annotation { "Table Type Name" : "Robot Arm Summary" }
export const robotArmTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "arm_report", "Robot Arm Summary", "Six-Axis Robot Arm");
    });

annotation { "Table Type Name" : "Ride Seat End Effector" }
export const rideSeatTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "ee_report", "Ride Seat End Effector", "Ride Seat End Effector");
    });

annotation { "Table Type Name" : "Mount Joint" }
export const mountTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        return rcReportTable(context, "mount_report", "Mount Joint", "Mount Joint");
    });
