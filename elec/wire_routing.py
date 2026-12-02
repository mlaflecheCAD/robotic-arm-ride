"""the public Onshape Cable/Wire Routing custom features (public doc, BY REFERENCE, v1.220.0) driven over REST for the ride control panels.
Ported from an earlier routing script. Steps: csv | data | ref | routes [refs...] | states"""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json, csv, time, re, requests
import rc, osapi
E = f"{ROOT}/elec/"
ROUTING_DID, ROUTING_VID = "3599036701247d65f0106997", "c3ac3d436ce90657d2519d7c"
ROUTING_MV = json.load(open(f"{ROOT}/data/ids.json"))["routing_mv"]  # wire-routing library microversion (copied from the van project)
DATA_EID, REF_EID, ROUTE_EID = "3493d7f9f7db22bc9937d346", "a4b246adf2488506c9b89956", "ff10e486e64d9057ac2b6471"
T = json.load(open(E + "wire_routing_templates.json"))["features"]
ids = rc.IDS["elec"]; PS = ids["ps"]
CSV = E + "out/RC_wire_data_panel.csv"

def ns(eid): return f"d{ROUTING_DID}::v{ROUTING_VID}::e{eid}::m{ROUTING_MV[eid]}"
def q(s): return {"btType": "BTMIndividualQuery-138", "queryString": f"query = {s};", "deterministicIds": []}
def model_pin(pin): return re.sub(r"^(\d+)_([DdFf])$", r"\1\2", pin)
def pinq(ref, pin): return q(f'qHasAttributeWithValue(qBodyType(qEverything(EntityType.BODY), BodyType.MATE_CONNECTOR), "elecPin", "{ref}/{model_pin(pin)}")')
def save(): rc.save(elec=ids)
def wires(): return list(csv.DictReader(open(CSV)))
def feats(): return rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{PS}/features").json()

def post_feature(f, key):
    base = f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{PS}/features"
    if key in ids:
        f["featureId"] = ids[key]
        r = rc.post(base + "/featureid/" + requests.utils.quote(ids[key], safe=""), json={"feature": f})
    else:
        r = rc.post(base, json={"feature": f})
        if r.ok: ids[key] = r.json()["feature"]["featureId"]; save()
    return r.json() if r.ok else {"_error": r.text[:400]}

def st(r): return r.get("featureState", {}).get("featureStatus", r.get("_error", "")[:300])

def _strip(o):
    if isinstance(o, dict): return {k: _strip(v) for k, v in o.items() if k not in ("nodeId", "featureId")}
    if isinstance(o, list): return [_strip(v) for v in o]
    return o

def _renamespace(o, n):
    if isinstance(o, dict):
        if o.get("btType", "").startswith("BTMParameterEnum") and o.get("namespace", "").startswith("e"): o["namespace"] = n
        for v in o.values(): _renamespace(v, n)
    elif isinstance(o, list):
        for v in o: _renamespace(v, n)

def upload_csv():
    # panel wires only for now (field device pins come with the field layout)
    rows = list(csv.reader(open(E + "out/RC_wire_data.csv")))
    keep = rows
    with open(CSV, "w", newline="") as f: csv.writer(f, lineterminator="\n").writerows(keep)
    name = "RC_wire_data.csv"
    if "csvBlob" in ids:
        r = requests.post(osapi.BASE + f"/blobelements/d/{rc.DID}/w/{rc.WID}/e/{ids['csvBlob']}", auth=osapi.AUTH, headers={"Accept": "application/json"},
                          files={"file": (name, open(CSV, "rb"), "text/csv")}, data={"encodedFilename": name})
    else:
        r = requests.post(osapi.BASE + f"/blobelements/d/{rc.DID}/w/{rc.WID}", auth=osapi.AUTH, headers={"Accept": "application/json"},
                          files={"file": (name, open(CSV, "rb"), "text/csv")}, data={"encodedFilename": name})
        if r.ok: ids["csvBlob"] = r.json()["id"]; save()
    print("csv", r.status_code, len(keep) - 1, "wires")

def wire_data():
    f = _strip(next(x for x in T if x["featureType"] == "wireData"))
    n = ns(DATA_EID); f["namespace"] = n; _renamespace(f, n); f["name"] = "Wire data (RC_wire_data.csv)"
    time.sleep(3)   # fromToData needs the CSV tab's ELEMENT microversion (the document microversion gives a silent ERROR)
    mv = rc.get(f"/documents/d/{rc.DID}/w/{rc.WID}/elements?elementId={ids['csvBlob']}").json()[0]["microversionId"]
    for p in f["parameters"]:
        if p["parameterId"] == "fromToData": p["namespace"] = f"e{ids['csvBlob']}::m{mv}"
    return post_feature(f, "routingDataFid")

def ref_pins():
    out = {}
    for w in wires():
        for r, p in ((w["From Ref"], w["From Pin"]), (w["To Ref"], w["To Pin"])):
            out.setdefault(r, [])
            if p not in out[r]: out[r].append(p)
    return out

def wire_ref():
    tmpl = _strip(next(x for x in T if x["featureType"] == "wireRef"))
    item0 = next(p for p in tmpl["parameters"] if p["parameterId"] == "refs")["items"][0]
    items = []
    for ref, names in ref_pins().items():
        it = json.loads(json.dumps(item0))
        for p in it["parameters"]:
            pid = p["parameterId"]
            if pid == "id": p["value"] = ref
            elif pid == "order": p["value"] = ",".join(names)
            elif pid == "manualOrder": p["value"] = ""
            elif pid == "part": p["queries"] = [q(f'qHasAttributeWithValue(qBodyType(qEverything(EntityType.BODY), BodyType.SOLID), "elecRef", "{ref}")')]
            elif pid == "pins": p["queries"] = [pinq(ref, x) for x in names]
            elif pid in ("direction", "guide"): p["queries"] = []
            elif pid == "manual": p["value"] = False
            elif pid == "feedback": p["value"] = " "
        items.append(it)
    f = json.loads(json.dumps(tmpl)); n = ns(REF_EID); f["namespace"] = n; _renamespace(f, n); f["name"] = "Wire ref (all ride control devices)"
    for p in f["parameters"]:
        if p["parameterId"] == "refs": p["items"] = items
    return post_feature(f, "routingRefFid"), len(items)

def guide_edges(wid):
    return q(f'qOwnedByBody(qHasAttributeWithValue(qBodyType(qEverything(EntityType.BODY), BodyType.WIRE), "rcGuide", "{wid}"), EntityType.EDGE)')

def route(name, rows, key, cable=False, cid=None):
    tmpl = _strip(next(x for x in T if x["featureType"] == "wireRoute"))
    n = ns(ROUTE_EID); _renamespace(tmpl, n)
    item0 = next(p for p in tmpl["parameters"] if p["parameterId"] == "wires")["items"][0]
    items = []
    for k, w in enumerate(rows):
        it = json.loads(json.dumps(item0))
        for p in it["parameters"]:
            pid = p["parameterId"]
            if pid == "isFirst": p["value"] = k == 0
            elif pid == "id": p["value"] = w["Wire ID"]
            elif pid == "from": p["value"] = f"{w['From Ref']}/{w['From Pin']}"
            elif pid == "to": p["value"] = f"{w['To Ref']}/{w['To Pin']}"
            elif pid == "manual": p["value"] = False
            elif pid == "followVisible": p["value"] = True
            elif pid == "follow": p["value"] = cable and k > 0
            elif pid == "clips": p["queries"] = ([guide_edges(cid)] if k == 0 else []) if cable else [guide_edges(w["Wire ID"])]
            elif pid == "useClipOrder": p["value"] = True
            elif pid == "edit": p["value"] = False
            elif pid in ("star", "feedback"): p["value"] = " "
            elif pid in ("clip", "clipOrder", "nudge", "flipData"): p["expression"] = "[]"
            elif pid in ("points", "magnitude", "bundleOffsets"): p["expression"] = "{}"
        items.append(it)
    f = json.loads(json.dumps(tmpl)); f["name"] = name; f["namespace"] = n
    for p in f["parameters"]:
        pid = p["parameterId"]
        if pid == "wires": p["items"] = items
        elif pid == "cableName": p["value"] = cid if cable else ""
        elif pid == "cable": p["value"] = cable
        elif pid == "stripFirst" and cable: p["value"] = "CLIP"
        elif pid == "bundle": p["value"] = False
        elif pid in ("cableOffset", "bundleOffset"): p["expression"] = "{}"
        elif pid == "bundleOverrides": p["items"] = []
    r = post_feature(f, key)
    if "_error" in r: return r
    for p in f["parameters"]:
        if p["parameterId"] == "featureId": p["value"] = ids[key]
    return post_feature(f, key)

def states(prefix=""):
    j = feats(); s = j["featureStates"]
    return [(f["name"], s[f["featureId"]]["featureStatus"]) for f in j["features"] if f["name"].startswith(prefix)]

if __name__ == "__main__":
    step = sys.argv[1]
    if step == "csv": upload_csv()
    if step == "data": print("wireData", st(wire_data()))
    if step == "ref":
        r, n = wire_ref(); print("wireRef", n, st(r))
    if step == "routes":
        groups = {}
        for w in wires():
            enc = w["Wire ID"].split("-")[0]
            if enc.startswith("W"): continue
            groups.setdefault((enc, w["To Ref"]), []).append(w)
        only = set(sys.argv[2:])
        for (enc, ref), ws in groups.items():
            if only and f"{enc}:{ref}" not in only and ref not in only: continue
            r = route(f"Wire route {enc} {ref}", ws, f"route_{enc}_{ref}")
            print(enc, ref, len(ws), st(r))
    if step == "states":
        from collections import Counter
        s = states(sys.argv[2] if len(sys.argv) > 2 else "")
        print(Counter(x[1] for x in s)); print([x for x in s if x[1] not in ("OK", "INFO")][:20])

if __name__ == "__main__" and sys.argv[1] == "cables":
    cab = {}
    for w in wires():
        c = w["Wire ID"].split("-")[0]
        if c.startswith("W"): cab.setdefault(c, []).append(w)
    for c, ws in sorted(cab.items()):
        if len(sys.argv) > 2 and c not in sys.argv[2:]: continue
        r = route(f"Cable route {c}", ws, f"croute_{c}", cable=True, cid=c)
        print(c, len(ws), st(r))
