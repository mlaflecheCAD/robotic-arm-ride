"""Assign Arena-mapped PLM categories to every part / assembly of the realistic ride (saas metadata API)."""
import sys, json
import rc
CAT = "57f3fb8efa3416c06701d625"
cats, nxt = {}, "/metadatacategory?limit=100"
while nxt:
    j = rc.get(nxt.replace("https://saas.onshape.com/api/v12", "").replace("/api/v12", "")).json()
    for c in j.get("items", []): cats[c["name"]] = c
    nxt = j.get("next")
need = ["Fabricated Metal", "Fabricated Plastic", "Hardware", "Purchased (COTS)", "Assembly", "Product Assembly"]
print({n: (n in cats) for n in need})

def part_cat(name, eid):
    n = name.lower()
    if eid == rc.IDS["kuka"]["KR600_R2830"]: return "Purchased (COTS)"
    if eid == rc.IDS["gondolaPs"]: return "Fabricated Plastic" if "frp" in n else "Fabricated Metal"
    if eid == rc.IDS["pedestalPs"]: return "Fabricated Metal"
    if eid == rc.IDS["controlsPs"]:
        if "fabricated" in n or "desk plate" in n: return "Fabricated Metal"
        if "din rail" in n or "legend plate" in n or "plinth" in n: return "Hardware"
        return "Purchased (COTS)"
    return None

out = {}
for eid in (() if len(sys.argv) > 1 else (rc.IDS["kuka"]["KR600_R2830"], rc.IDS["gondolaPs"], rc.IDS["pedestalPs"], rc.IDS["controlsPs"])):
    parts = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{eid}").json()
    items = []
    for p in parts:
        if p.get("bodyType") not in ("solid", "composite"): continue
        c = part_cat(p["name"], eid)
        if not c: continue
        items.append({"href": f"https://saas.onshape.com/api/v12/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}/p/{p['partId']}",
                      "properties": [{"propertyId": CAT, "value": [cats[c]]}]})
        out[c] = out.get(c, 0) + 1
    for s in range(0, len(items), 80):
        r = rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "items": items[s:s + 80]})
        if r.status_code != 200: print("  parts", eid, r.status_code, r.text[:200])
asms = {} if len(sys.argv) > 1 else {rc.IDS["rideAsm"]: "Product Assembly", rc.IDS["kukaAsm"]: "Assembly"}
for v in ([] if len(sys.argv) > 1 else rc.IDS["kukaLinkAsm"].values()): asms[v] = "Assembly"
for eid, c in asms.items():
    r = rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "properties": [{"propertyId": CAT, "value": [cats[c]]}]})
    out[c] = out.get(c, 0) + 1
    if r.status_code != 200: print("  asm", eid, r.status_code, r.text[:200])
print(out)

# ---- v0.7 detailed control system (elec PS) ----
def elec_cat(n):
    l = n.lower()
    if l.startswith("enclosure") or l.startswith("back panel") or "door" in l: return "Purchased (COTS)"
    if any(k in l for k in ("post", "base plate", "pedestal", "trench", "gate leaf", "pole", "hinge post", "plinth")): return "Fabricated Metal"
    if any(k in l for k in ("din rail", "wire duct", "gland", "lock nut", "terminal", "end stop", "bolt", "nut", "washer", "anchor", "hinge", "gasket", "braid", "screw", "clip", "conduit", "cable")): return "Hardware"
    if "wall (reference)" in l: return None
    return "Purchased (COTS)"
if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "elec":
    eid = rc.IDS["elec"]["ps"]; out = {}
    parts = rc.get(f"/parts/d/{rc.DID}/w/{rc.WID}/e/{eid}?includeCompositeParts=true").json()
    items = []
    for p in parts:
        if p.get("bodyType") not in ("solid", "composite"): continue
        c = "Hardware" if p.get("bodyType") == "composite" else elec_cat(p["name"])
        if not c: continue
        items.append({"href": f"https://saas.onshape.com/api/v12/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}/p/{p['partId']}", "properties": [{"propertyId": CAT, "value": [cats[c]]}]})
        out[c] = out.get(c, 0) + 1
    for s in range(0, len(items), 80):
        r = rc.post(f"/metadata/d/{rc.DID}/w/{rc.WID}/e/{eid}", json={"jsonType": "metadata-element", "items": items[s:s + 80]})
        if r.status_code != 200: print("err", r.status_code, r.text[:200])
    print(out)
