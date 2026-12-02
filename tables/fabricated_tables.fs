FeatureScript 3083;
import(path : "onshape/std/table.fs", version : "3083.0");
import(path : "onshape/std/context.fs", version : "3083.0");
import(path : "onshape/std/containers.fs", version : "3083.0");
import(path : "onshape/std/math.fs", version : "3083.0");
import(path : "onshape/std/string.fs", version : "3083.0");

/* 6-Axis Robotic Arm Ride Purchased & Fabricated Tables - custom tables only (split from "fs2/10_kuka.fs" so the table does not import geometry.fs).
 * Reads the variables the features publish; add it in the Part Studio from Custom tables. */

function krF(v is number, p is number) returns string
{
    return toString(roundToPrecision(v, p));
}

annotation { "Table Type Name" : "KUKA Robot Links" }
export const kukaLinksTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        const rows = try silent(getVariable(context, "kuka_links"));
        if (rows == undefined)
            return table("KUKA Robot Links - add the KUKA Robot Links feature", [tableColumnDefinition("n", "Status")], []);
        var out = [];
        var tot = 0;
        for (var r in rows)
        {
            out = append(out, tableRow({ "n" : r.name, "b" : r.bodies ~ "", "m" : krF(r.mass, 1) ~ " kg" }));
            tot += r.mass;
        }
        return table("KUKA Robot Links - " ~ krF(tot, 0) ~ " kg", [tableColumnDefinition("n", "Link"), tableColumnDefinition("b", "Bodies"), tableColumnDefinition("m", "Mass")], out);
    });

annotation { "Table Type Name" : "Ride Gondola Gates" }
export const gondolaTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        const g = try silent(getVariable(context, "gondola"));
        if (g == undefined)
            return table("Ride Gondola - add the Ride Gondola feature", [tableColumnDefinition("n", "Status")], []);
        var rows = [];
        for (var r in g.gates)
        {
            var row = { "n" : r[0], "v" : krF(r[1], 2) ~ " " ~ r[3], "l" : krF(r[2], 2) ~ " " ~ r[3], "s" : r[4] };
            if (r[4] == "FAIL")
                rows = append(rows, tableRow(row, { "s" : tableCellError("s", "Exceeds limit") }));
            else
                rows = append(rows, tableRow(row));
        }
        rows = append(rows, tableRow({ "n" : "Seats + restraints (both stations; detail checks in the RC-330 Seat Station table)", "v" : krF(g.seatMass, 1) ~ " kg", "l" : "", "s" : "INFO" }));
        rows = append(rows, tableRow({ "n" : "Restraint locks: 1 hydraulic (variable) + 2 ratchet pawls (diverse); release energized at station only; 2 sensors per seat", "v" : "holding torque " ~ krF(g.restraintTorque, 0) ~ " N.m", "l" : "", "s" : "INFO" }));
        rows = append(rows, tableRow({ "n" : "Mass: structure / steel / FRP", "v" : krF(g.structureMass, 0) ~ " / " ~ krF(g.steelMass, 0) ~ " / " ~ krF(g.frpMass, 0) ~ " kg", "l" : "", "s" : "INFO" }));
        return table("Ride Gondola - " ~ krF(g.mass, 0) ~ " kg payload, " ~ (g.fails == 0 ? "all gates pass" : g.fails ~ " gate(s) FAIL"),
            [tableColumnDefinition("n", "Check"), tableColumnDefinition("v", "Value"), tableColumnDefinition("l", "Limit"), tableColumnDefinition("s", "Result")], rows);
    });

annotation { "Table Type Name" : "Ride Pedestal Gates" }
export const pedestalTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        const g = try silent(getVariable(context, "pedestal"));
        if (g == undefined)
            return table("Ride Pedestal - add the Ride Pedestal feature", [tableColumnDefinition("n", "Status")], []);
        var rows = [];
        for (var r in g.gates)
        {
            const row = { "n" : r[0], "v" : krF(r[1], 2) ~ " " ~ r[3], "l" : krF(r[2], 2) ~ " " ~ r[3], "s" : r[4] };
            rows = append(rows, r[4] == "FAIL" ? tableRow(row, { "s" : tableCellError("s", "Exceeds limit") }) : tableRow(row));
        }
        return table("Ride Pedestal - " ~ krF(g.mass, 0) ~ " kg, " ~ (g.fails == 0 ? "all gates pass" : g.fails ~ " gate(s) FAIL"),
            [tableColumnDefinition("n", "Check"), tableColumnDefinition("v", "Value"), tableColumnDefinition("l", "Limit"), tableColumnDefinition("s", "Result")], rows);
    });
