FeatureScript 3083;
import(path : "onshape/std/table.fs", version : "3083.0");
import(path : "onshape/std/context.fs", version : "3083.0");
import(path : "onshape/std/containers.fs", version : "3083.0");
import(path : "onshape/std/math.fs", version : "3083.0");
import(path : "onshape/std/string.fs", version : "3083.0");

/* RC-500 Safety Fence Tables - custom tables only (split from "fs2/60_fence.fs" so the table does not import geometry.fs).
 * Reads the variables the features publish; add it in the Part Studio from Custom tables. */

function fnF(v is number, p is number) returns string
{
    return toString(roundToPrecision(v, p));
}

annotation { "Table Type Name" : "Safety Fence" }
export const safetyFenceTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        const f = try silent(getVariable(context, "fence"));
        if (f == undefined)
            return table("Safety Fence - add the Ride Safety Fence feature", [tableColumnDefinition("a", "Status")], []);
        var rows = [];
        rows = append(rows, tableRow({ "a" : "Fence line", "b" : "X " ~ fnF(f.x0, 2) ~ " to " ~ fnF(f.x1, 2) ~ ", Y " ~ fnF(f.y0, 2) ~ " to " ~ fnF(f.y1, 2) ~ " m (" ~ fnF(f.x1 - f.x0, 2) ~ " x " ~ fnF(f.y1 - f.y0, 2) ~ ")" }));
        rows = append(rows, tableRow({ "a" : "Clearance to required space", "b" : fnF(f.reach * 1000, 0) ~ " rider reach + " ~ fnF(f.off * 1000, 0) ~ " mm (max of reach-over c " ~ fnF(f.c * 1000, 0) ~ ", reach-through sr " ~ fnF(f.sr * 1000, 0) ~ ")" }));
        rows = append(rows, tableRow({ "a" : "Guard", "b" : fnF(f.H * 1000, 0) ~ " mm high, floor gap " ~ fnF(f.g0 * 1000, 0) ~ " mm, " ~ f.infill ~ "; " ~ f.posts ~ " posts, " ~ f.panels ~ " panels" }));
        for (var g in f.gates)
            rows = append(rows, tableRow({ "a" : g[0] ~ " (" ~ g[1] ~ ")", "b" : "center X " ~ fnF(g[2], 2) ~ ", Y " ~ fnF(g[3], 2) ~ " m, leaf " ~ fnF(g[4] * 1000, 0) ~ " mm, interlocked with guard locking" }));
        if (size(f.gates) == 0)
            rows = append(rows, tableRow({ "a" : "Gate", "b" : tableCellError("none", "At least one interlocked gate is required") }));
        for (var s in f.stations)
        {
            const txt = "(" ~ fnF(s[1], 2) ~ ", " ~ fnF(s[2], 2) ~ ") " ~ s[4];
            rows = append(rows, tableRow({ "a" : "Control " ~ s[0], "b" : s[5] == 2 ? tableCellError(txt, s[4]) : txt }));
        }
        for (var w in f.warn)
            rows = append(rows, tableRow({ "a" : "Check", "b" : tableCellError(w, w) }));
        return table("Safety Fence (RC-500)", [tableColumnDefinition("a", "Item"), tableColumnDefinition("b", "Value")], rows);
    });
