
// ---- TEST HARNESS (not deployed)
annotation { "Feature Type Name" : "RC harness" }
export const rcHarness = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
    }
    {
        var rep = [];
        const cases = [["ride", { "app" : RcApp.RIDE }], ["pal", { "app" : RcApp.PALLETIZING, "mount" : RcMount.TRACK }]];
        var n = 0;
        for (var c in cases)
        {
            n += 1;
            robotArmSpec(context, id + ("s" ~ n), c[1]);
            robotArm(context, id + ("a" ~ n), { "studyMode" : true });
            const rows = getVariable(context, "arm_report");
            var fails = [];
            for (var r in rows)
                if (r.s == "FAIL" || r.s == "WARN")
                    fails = append(fails, r.s ~ ":" ~ splitByRegexp(r.q, " ")[0]);
            const ta = getVariable(context, "arm_torqueDesign");
            const tr = getVariable(context, "spec_torqueReq");
            const Nm = newton * meter;
            const nParts = size(evaluateQuery(context, qBodyType(qEverything(EntityType.BODY), BodyType.SOLID)));
            const nMc = size(evaluateQuery(context, qBodyType(qEverything(EntityType.BODY), BodyType.MATE_CONNECTOR)));
            rep = append(rep, c[0] ~ ":m" ~ rcF(getVariable(context, "arm_massTotal") / kilogram, 0) ~ " T2 " ~ rcF(ta[1] / Nm / 1000, 1) ~ "/" ~ rcF(tr[1] / Nm / 1000, 1) ~
                              " T3 " ~ rcF(ta[2] / Nm / 1000, 1) ~ "/" ~ rcF(tr[2] / Nm / 1000, 1) ~ " T5 " ~ rcF(ta[4] / Nm / 1000, 2) ~ "/" ~ rcF(tr[4] / Nm / 1000, 2) ~
                              " P" ~ nParts ~ " MC" ~ nMc ~ " fl" ~ rcF(getVariable(context, "arm_flangePCD") / millimeter, 0) ~ " " ~ rcJoin(fails, "|"));
            opDeleteBodies(context, id + ("d" ~ n), { "entities" : qEverything(EntityType.BODY) });
        }
        throw regenError(rcJoin(rep, " ; "));
    }, {});
