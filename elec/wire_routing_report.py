"""routing route data summary for the ride control panels (origin attribute "route")."""
import sys, re; import rc
PS = rc.IDS["elec"]["ps"]
j = rc.fs_eval(PS, '''function(context, queries) {
  const r = getAttributes(context, { "entities" : qEverything(EntityType.BODY), "name" : "route" })[0];
  var o = {};
  for (var k in keys(r.wires)) { const w = r.wires[k]; var s = ""; try silent { s = toString(w.length) ~ "|" ~ toString(w.bendError); } o[toString(k)] = s; }
  return o; }''')
def un(v):
    if isinstance(v, dict):
        if isinstance(v.get("value"), list): return [un(x) for x in v["value"]]
        return v.get("value")
    return v
res = {}
for e in j.get("result", {}).get("value", []):
    res[un(e["key"])] = un(e["value"])
routed, bend, zero, tot = [], [], [], 0
for k, v in res.items():
    m = re.match(r"([0-9.e-]+) meter\|(\w+)", v or "")
    L = float(m.group(1)) if m else 0
    (routed if L > 0 else zero).append(k); tot += L
    if m and m.group(2) == "true": bend.append(k)
print(f"{len(res)} wires in the routing library's data; routed {len(routed)} ({tot:.1f} m); bendError {len(bend)}: {sorted(bend)[:20]}")
print("not routed yet:", len(zero))
