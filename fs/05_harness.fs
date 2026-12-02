
// ---- TEST HARNESS (not deployed): runs cases, throws a compact report
annotation { "Feature Type Name" : "RC harness" }
export const rcHarness = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
    }
    {
        var rep = [];
        const cases = [
            ["ride2", { "app" : RcApp.RIDE }],
            ["ride1lap", { "app" : RcApp.RIDE, "riders" : RcRiders.ONE, "restraint" : RcRestraint.LAP, "inversions" : false, "gLift" : 0.5, "studyMode" : true }],
            ["pallet", { "app" : RcApp.PALLETIZING, "mount" : RcMount.TRACK }],
            ["pick", { "app" : RcApp.PICK_PLACE }],
            ["tripLap", { "app" : RcApp.RIDE, "restraint" : RcRestraint.LAP, "studyMode" : true }],
            ["tripG", { "app" : RcApp.RIDE, "gPeak" : 5.0, "gPeakDur" : 3.0, "gSustained" : 2.5, "jointSpeed" : 120, "studyMode" : true }],
            ["tripPay", { "app" : RcApp.RIDE, "useRecommended" : false, "eeMass" : 450, "reach" : 2.83 * meter, "j2Height" : 2.0 * meter, "studyMode" : true }],
            ["tripReach", { "app" : RcApp.PICK_PLACE, "useRecommended" : false, "payloadMass" : 10, "reach" : 4.5 * meter, "j2Height" : 1 * meter, "studyMode" : true }]
        ];
        var n = 0;
        for (var c in cases)
        {
            n += 1;
            var e = "";
            try
            {
                robotArmSpec(context, id + ("c" ~ n), c[1]);
            }
            catch (err)
            {
                e = "ERR";
            }
            if (e != "")
            {
                rep = append(rep, c[0] ~ ":ERR");
                continue;
            }
            const rows = getVariable(context, "spec_report");
            var fails = [];
            for (var r in rows)
                if (r.s == "FAIL")
                    fails = append(fails, splitByRegexp(r.q, " ")[0]);
            const t = getVariable(context, "spec_torqueReq");
            rep = append(rep, c[0] ~ ":" ~ rcF(getVariable(context, "spec_payloadStatic") / kilogram, 0) ~ "/" ~
                              rcF(getVariable(context, "spec_classPayload") / kilogram, 0) ~ "/" ~ rcF(t[1] / (newton * meter) / 1000, 1) ~
                              "/" ~ rcF(t[4] / (newton * meter) / 1000, 2) ~ "/" ~ rcJoin(fails, "|"));
        }
        const tb = robotSpecTable(context, {});
        rep = append(rep, "tbl=" ~ size(tb.rows));
        throw regenError(rcJoin(rep, " ; "));
    }, {});
