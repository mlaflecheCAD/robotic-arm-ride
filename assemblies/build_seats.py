"""RC-330 seat stations: sync the gondola interface into the two Ride Seat Station features (seat PS), read their mass / CG."""
import sys, json; import rc, addfeat, gondola_values as gv
E = rc.IDS["seatPs"]
G = gv.V
BASE = {k: G[k] for k in ("seats", "pitch", "flangeAboveSeat", "backboneTop", "bb", "bd", "tA", "tH", "restOd", "restWall", "bendK", "lockBore", "lockLever",
                          "lockPmax", "ratR", "alloyFy", "riderMass", "nEs", "impact", "sf")}
BASE.update({"restOpen": G.get("restOpen", "0 deg"), "shaftDia": "0.04 m", "ratT": "0.018 m", "pinDia": "0.016 m", "doMbd": True,
             "promptSummary": "Manufacturable rider station for the 6-Axis Robotic Arm Ride gondola (RC-330): molded FRP bucket with radiused edges, molded cushions, over-shoulder restraint on a torque tube in split bushed pedestals, hydraulic lock 1 and two-pawl ratchet lock 2 with real hardware, sensors and gates.",
             "promptV1": "Greatly improve the seats (best comfort options); the shoulder bars need a latching mechanism - ensure they lock so a person cannot fall out.",
             "promptV2": "Another level of detail: own part studio and sub-assembly for the seat; manufacturable, no sharp edges on the seats; the locks and mechanisms were very basic - make them manufacturable."})
def val(x):
    if isinstance(x, dict) and "value" in x: return val(x["value"])
    if isinstance(x, list): return [val(i) for i in x]
    return x
if __name__ == "__main__":
    addfeat.use_studio(rc.IDS["seatFs"])
    fids = rc.IDS.get("seatFids", {})
    for n in (1, 2):
        V = dict(BASE); V["seatNo"] = n; V["buildCover"] = (n == 1)
        if str(n) in fids:
            st = addfeat.update(E, fids[str(n)], "rideSeatStation", f"Seat station {n} ({'left' if n == 1 else 'right'})", V)
        else:
            fid, st = addfeat.add(E, "rideSeatStation", f"Seat station {n} ({'left' if n == 1 else 'right'})", V); fids[str(n)] = fid
        print("station", n, st.get("featureStatus") if st else st)
    rc.save(seatFids=fids)
    r = rc.fs_eval(E, 'function(context is Context, queries){ var o=[]; for (var n in [1,2]) { const s=try silent(getVariable(context,"seatStation" ~ n)); if (s != undefined) o=append(o,[n, s.mass, s.cg, s.fails, s.parts, s.notes]); } return o; }')
    print(json.dumps(val(r.get("result"))), [x["message"] for x in r.get("notices", [])][:3])
    # push the measured station mass / CG into the Ride Gondola feature (its payload + flange gates use them)
    st = val(r.get("result"))
    m = sum(x[1] for x in st)
    cg = [sum(x[1] * x[2][k] for x in st) / m for k in range(3)]
    V = dict(G); V.update({"seatDetail": True, "stationMass": round(m, 3), "stationCgX": f"{cg[0]:.4f} m", "stationCgY": f"{cg[1]:.4f} m", "stationCgZ": f"{cg[2]:.4f} m",
                           "promptV2": "Greatly improve the seats (best comfort options); the shoulder bars need a latching mechanism - ensure they lock so a person cannot fall out."})
    addfeat.use_studio(rc.IDS["fs2"])
    print("gondola", addfeat.update(rc.IDS["gondolaPs"], rc.IDS["gondolaFid"], "rideGondola", "Ride Gondola", V).get("featureStatus"), "stations", round(m, 1), "kg CG", [round(c, 3) for c in cg])
    r = rc.fs_eval(rc.IDS["gondolaPs"], 'function(context is Context, queries){ const g=getVariable(context,"gondola"); var o=[g.mass, g.fails]; for (var x in g.gates) o=append(o, [x[0], x[1], x[2], x[4]]); return o; }')
    for x in val(r["result"]): print(x if not isinstance(x, list) else [x[0][:58], round(x[1], 1), round(x[2], 1), x[3]])
