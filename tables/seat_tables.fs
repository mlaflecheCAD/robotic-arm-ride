FeatureScript 3083;
import(path : "onshape/std/table.fs", version : "3083.0");
import(path : "onshape/std/context.fs", version : "3083.0");
import(path : "onshape/std/containers.fs", version : "3083.0");
import(path : "onshape/std/math.fs", version : "3083.0");
import(path : "onshape/std/string.fs", version : "3083.0");

/* RC-330 Seat Station Tables - custom tables only (split from "fs2/70_seat_station.fs" so the table does not import geometry.fs).
 * Reads the variables the features publish; add it in the Part Studio from Custom tables. */

function ssF(v is number, p is number) returns string
{
    return toString(roundToPrecision(v, p));
}

annotation { "Table Type Name" : "Seat Station" }
export const seatStationTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        var rows = [];
        var title = "Seat Station - add the Ride Seat Station feature";
        for (var n in [1, 2])
        {
            const s = try silent(getVariable(context, "seatStation" ~ n));
            if (s == undefined)
                continue;
            title = "Seat Station (RC-330)";
            rows = append(rows, tableRow({ "c" : "Seat " ~ n ~ ": mass / parts", "v" : ssF(s.mass, 1) ~ " kg / " ~ s.parts, "l" : "", "r" : "INFO" }));
            for (var g in s.gates)
            {
                const row = { "c" : "Seat " ~ n ~ ": " ~ g[0], "v" : ssF(g[1], 1) ~ " " ~ g[3], "l" : ssF(g[2], 1) ~ " " ~ g[3], "r" : g[4] ? "PASS" : "FAIL" };
                rows = append(rows, g[4] ? tableRow(row) : tableRow(row, { "r" : tableCellError("FAIL", "Exceeds the limit") }));
            }
        }
        return table(title, [tableColumnDefinition("c", "Check"), tableColumnDefinition("v", "Value"), tableColumnDefinition("l", "Limit"), tableColumnDefinition("r", "Result")], rows);
    });

annotation { "Table Type Name" : "Rider Fit" }
export const riderFitTable = defineTable(function(context is Context, definition is map) returns Table
    precondition
    {
    }
    {
        var rows = [];
        for (var n in [1, 2])
        {
            const fit = try silent(getVariable(context, "riderFit" ~ n));
            if (fit == undefined)
                continue;
            for (var f in fit)
            {
                const row = { "r" : "Seat " ~ n ~ ": " ~ f.label,
                              "c" : f.thC == undefined ? "no contact" : (ssF(f.thC, 1) ~ " deg (" ~ f.who ~ ")"),
                              "l" : ssF(f.lap * 1000, 0) ~ " / " ~ ssF(f.sh * 1000, 0) ~ " mm",
                              "h" : (f.headOk ? "supported" : "head above headrest") ~ ", " ~ ssF(f.headTube * 1000, 0) ~ " mm to tube / arms",
                              "w" : ssF(f.hip * 1000, 0) ~ " mm hip room, foot " ~ ssF(f.foot * 1000, 0) ~ " mm above footrest",
                              "s" : f.status };
                rows = append(rows, f.status == "FAIL" ? tableRow(row, { "s" : tableCellError("FAIL", "Restraint cannot lock this rider within its range") }) : tableRow(row));
            }
        }
        return table("Rider Fit (restraint closes from open until first contact)", [tableColumnDefinition("r", "Rider"), tableColumnDefinition("c", "Restraint contact angle"),
                    tableColumnDefinition("l", "Lap / shoulder gap"), tableColumnDefinition("h", "Head"), tableColumnDefinition("w", "Hips / feet"), tableColumnDefinition("s", "Result")], rows);
    });
