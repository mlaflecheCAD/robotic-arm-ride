"""Rider Fit Check features in the seat-station studio (seat 1: 95th male shown, seat 2: 5th female shown); prints the fit table."""
import sys, json; import rc, addfeat, gondola_values as gv
E = rc.IDS["seatPs"]; G = gv.V
def num(v): return float(str(v).split()[0])
FOOT_DROP = G.get("footDrop", "0.45 m")
V0 = {k: G[k] for k in ("seats", "pitch", "flangeAboveSeat", "backboneTop", "bd", "tA", "tH")}
V0.update({"footDrop": FOOT_DROP, "footFwd": f"{num(G['platDepth']) - num(G['pb']) / 2 + 0.30:.3f} m", "headTop": G.get("headTop", "0.83 m"), "closeLimit": -14})
def val(x):
    if isinstance(x, dict) and "btType" in x and "value" in x:
        v = x["value"]
        if isinstance(v, list) and v and isinstance(v[0], dict) and v[0].get("btType", "").startswith("BTFSValueMapEntry"): return {val(e["key"]): val(e["value"]) for e in v}
        return val(v)
    if isinstance(x, list): return [val(i) for i in x]
    return x
if __name__ == "__main__":
    addfeat.use_studio(rc.IDS["seatFs"])
    fids = rc.IDS.get("fitFids", {})
    for n, rider in ((1, "P95M"), (2, "P5F")):
        V = dict(V0); V.update({"seatNo": n, "rider": rider})
        if str(n) in fids: st = addfeat.update(E, fids[str(n)], "riderFitCheck", f"Rider fit seat {n}", V)
        else:
            fid, st = addfeat.add(E, "riderFitCheck", f"Rider fit seat {n}", V); fids[str(n)] = fid
        print("fit", n, st.get("featureStatus") if st else st)
    rc.save(fitFids=fids)
    r = rc.fs_eval(E, 'function(context is Context, queries){ return [getVariable(context,"riderFit1"), getVariable(context,"riderFit2")]; }')
    res = val(r.get("result"))
    if res is None: print([x["message"] for x in r.get("notices", [])][:4]); sys.exit()
    for n, rows in enumerate(res, 1):
        for f in rows:
            print(f"seat {n} {f['set']:5s} contact {f['thC'] if f['thC'] is None else round(f['thC'], 1):>6} ({f['who']}) lap {f['lap']*1000:6.0f} sh {f['sh']*1000:6.0f} headTube {f['headTube']*1000:5.0f} headC {f['headC']:.3f} headOk {f['headOk']} hip {f['hip']*1000:4.0f} foot {f['foot']*1000:5.0f}  {f['status']}")
