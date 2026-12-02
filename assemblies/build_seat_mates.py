"""2026-10-13: working mates (moving part listed FIRST in each mate: Onshape measures the first connector relative
to the second, so positive = open / released / pulled / extended) in the RC-33n seat-station detail sub-assemblies (the locks were all loose parts).

Uses the mate connectors the rideSeatStation feature now creates (fs2/70_seat_station.fs, "mate connectors" block).
  RC-33n-1 Seat            one group (rigid)
  RC-33n-2 Restraint       frame group (caps + bushings) | moving group (weldment, pads, belt, buckle) | REVOLUTE 0..70 deg
  RC-33n-3 Lock 1          ground (base pin, sensor) | lever REVOLUTE on the restraint axis | rod-end pin REVOLUTE |
                           barrel REVOLUTE on the base pin | rod CYLINDRICAL in the barrel  -> lever angle drives the stroke
  RC-33n-4 Lock 2          housing group | ratchet sector REVOLUTE on the restraint axis | pawl A/B REVOLUTE 0..10 deg (+ = released)
                           | solenoid plunger A/B SLIDER 0..8 mm (+ = pulled)
  RC-33n                   sub-assemblies -2/-3/-4 FASTENED to -1 at the station connector
usage: build_seat_mates.py [1|2|all] [--dry]
"""
import json, re, sys
import rc, asmlib as al

FID = {1: "FoISJSGn9mqKLVX_0", 2: "FDDCulyQGcnsqlw_0"}
DRY = "--dry" in sys.argv
els = rc.get(f"/documents/d/{rc.DID}/w/{rc.WID}/elements").json()
ASM = {e["name"]: e["id"] for e in els if e["elementType"] == "ASSEMBLY"}


def eid(prefix):
    return next(v for k, v in ASM.items() if k.startswith(prefix + " "))


def insts(A):
    d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}").json()
    return [(i["name"], i["id"]) for i in d["rootAssembly"]["instances"]], d


def pick(lst, pat, many=False):
    hit = [i for n, i in lst if re.search(pat, n)]
    if not hit:
        raise SystemExit(f"no instance matches {pat!r}")
    return hit if many else hit[0]


def mcq(path, fid, mc):
    return {"btType": "BTMPartStudioMateConnectorQuery-1324", "path": path, "featureId": f"{fid}.{mc}", "queryData": ""}


def existing(A):
    d = rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/features").json()
    return {f["name"]: f["featureId"] for f in d.get("features", [])}


def add(A, f, have):
    """create, or update in place (same featureId) when a feature of that name exists"""
    if DRY:
        print(f"  {f['name']:28s} (dry)")
        return None, "DRY"
    if f["name"] not in have:
        return al.add(A, f)
    import urllib.parse as up
    base = f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/features"
    cur = rc.get(base).json()
    fid = have[f["name"]]
    f = dict(f, featureId=fid)
    r = rc.post(f"{base}/featureid/{up.quote(fid, safe='')}", json={"feature": f, "serializationVersion": cur["serializationVersion"], "sourceMicroversion": cur["sourceMicroversion"]})
    st = rc.get(base).json()["featureStates"].get(fid, {}).get("featureStatus")
    print(f"  {f['name']:28s} {r.status_code} {st} (updated)")
    return fid, st


def grp(A, name, ids, have):
    return add(A, al.group(A, name, [[i] for i in ids]), have)


def station(n):
    fid = FID[n]
    S = f"RC-33{n}"
    status = {}
    # ---------------- -1 seat: rigid
    A = eid(f"{S}-1"); L, _ = insts(A); have = existing(A)
    print(f"{S}-1"); status["seat group"] = grp(A, "Seat (rigid)", [i for _, i in L], have)[1]
    # ---------------- -2 restraint
    A = eid(f"{S}-2"); L, _ = insts(A); have = existing(A)
    frame = [i for nm, i in L if re.search(r"Bearing cap|composite bushing", nm)]
    moving = [i for nm, i in L if i not in frame]
    cap = pick(L, r"Bearing cap inboard"); weld = pick(L, r"restraint weldment")
    print(f"{S}-2")
    grp(A, "Restraint frame side", frame, have)
    grp(A, "Restraint (moving)", moving, have)
    status["restraint"] = add(A, al.mate(A, "Restraint pivot", "REVOLUTE", mcq([weld], fid, "mcRestPiv"), mcq([cap], fid, "mcStnRest"), (0, 70, "deg")), have)[1]
    # ---------------- -3 lock 1
    A = eid(f"{S}-3"); L, _ = insts(A); have = existing(A)
    base = pick(L, r"x 48, base"); lever = pick(L, r"Lock lever"); clev = pick(L, r"Rod-end clevis")
    capE = pick(L, r"Cap end with rear eye"); bar = pick(L, r"Barrel "); rod = pick(L, r"Piston rod")
    ground = [i for nm, i in L if re.search(r"x 48, base|Split pin.*base|Sensor B|Hex lock nut", nm)]
    rodg = [i for nm, i in L if re.search(r"Piston rod|Piston with|Rod-end clevis|x 48, rod end|Split pin.*rod end", nm)]
    barg = [i for nm, i in L if i not in ground + rodg + [lever]]
    print(f"{S}-3")
    grp(A, "Lock 1 ground (base pin, B sensor)", ground, have)
    grp(A, "Lock 1 piston rod", rodg, have)
    grp(A, "Lock 1 barrel", barg, have)
    status["lever"] = add(A, al.mate(A, "Lock lever pivot", "REVOLUTE", mcq([lever], fid, "mcL1Lever"), mcq([base], fid, "mcStnL1"), (0, 70, "deg")), have)[1]
    status["rod end"] = add(A, al.mate(A, "Rod-end pin", "REVOLUTE", mcq([lever], fid, "mcL1RodL"), mcq([clev], fid, "mcL1RodC")), have)[1]
    status["base pin"] = add(A, al.mate(A, "Cylinder base pin", "REVOLUTE", mcq([base], fid, "mcL1BaseP"), mcq([capE], fid, "mcL1BaseC")), have)[1]
    status["stroke"] = add(A, al.mate(A, "Cylinder stroke", "CYLINDRICAL", mcq([rod], fid, "mcL1Rod"), mcq([bar], fid, "mcL1Bar")), have)[1]
    # ---------------- -4 lock 2
    A = eid(f"{S}-4"); L, _ = insts(A); have = existing(A)
    plate = pick(L, r"Pawl housing outer plate"); sector = pick(L, r"Ratchet sector")
    print(f"{S}-4")
    mov = {}
    for ab in "AB":
        mov[ab] = (pick(L, rf"Pawl {ab}, 42CrMo4"), pick(L, rf"Pawl {ab} release solenoid"), pick(L, rf"plunger rod.*pawl {ab}"))
    links = pick(L, r"Link pin 6 mm", many=True)
    housing = [i for nm, i in L if i not in [sector] + [x for t in mov.values() for x in (t[0], t[2])] + links]
    grp(A, "Lock 2 housing", housing, have)
    for k, ab in enumerate("AB"):
        if k < len(links):
            grp(A, f"Plunger {ab} + link pin", [mov[ab][2], links[k]], have)
    status["sector"] = add(A, al.mate(A, "Ratchet sector pivot", "REVOLUTE", mcq([sector], fid, "mcL2Sector"), mcq([plate], fid, "mcStnL2"), (0, 70, "deg")), have)[1]
    for ab in "AB":
        pawl, sol, plg = mov[ab]
        status[f"pawl {ab}"] = add(A, al.mate(A, f"Pawl {ab} pivot", "REVOLUTE", mcq([pawl], fid, f"mcPawl{ab}M"), mcq([plate], fid, f"mcPawl{ab}G"), (0, 10, "deg")), have)[1]
        status[f"plunger {ab}"] = add(A, al.mate(A, f"Solenoid {ab} plunger", "SLIDER", mcq([plg], fid, f"mcSol{ab}M"), mcq([sol], fid, f"mcSol{ab}G"), (0, 0.008, "m")), have)[1]
    # ---------------- station: fasten -2/-3/-4 to -1
    A = eid(S); L, _ = insts(A); have = existing(A)
    sub = {k: pick(L, rf"^{S}-{k} ") for k in "1234"}
    inner = {}
    for k, pat in (("1", r"Bucket shell"), ("2", r"Bearing cap inboard"), ("3", r"x 48, base"), ("4", r"Pawl housing outer plate")):
        Ls, _ = insts(eid(f"{S}-{k}"))
        inner[k] = pick(Ls, pat)
    print(S)
    for k, mc, nm in (("2", "mcStnRest", "Restraint to seat"), ("3", "mcStnL1", "Lock 1 to seat"), ("4", "mcStnL2", "Lock 2 to seat")):
        status[nm] = add(A, al.mate(A, nm, "FASTENED", mcq([sub["1"], inner["1"]], fid, "mcStnSeat"), mcq([sub[k], inner[k]], fid, mc)), have)[1]
    return status


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] in ("1", "2", "all") else "1"
    for n in ([1, 2] if which == "all" else [int(which)]):
        print(json.dumps(station(n), indent=1))
