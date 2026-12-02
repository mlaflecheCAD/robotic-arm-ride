"""Drive the routing library's wire routing (by reference) in the Onboard Harness Part Studio on the branch, from Artifact's CSV blob."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json
from oh import ids as _ids, save as _save, W, DID
sys.path.insert(0, f"{ROOT}/elec"); import rc
rc.WID = W(); rc.DID = DID
import wire_routing as N
N.rc.WID = W()
N.PS = _ids()["ps"]
N.ids = _ids()
N.save = lambda: _save(**N.ids)
N.CSV = f"{ROOT}/onboard/artifact_bridge.csv"
_pf = N.post_feature
NAMES = {"routingDataFid": "Wire data (Onboard Harness.csv from Artifact)", "routingRefFid": "Wire ref (onboard connectors)"}
def _post(f, key):
    if key in NAMES: f["name"] = NAMES[key]
    return _pf(f, key)
N.post_feature = _post
step = sys.argv[1]
if step == "data":
    r = N.wire_data(); print("wireData", N.st(r))
if step == "ref":
    r, n = N.wire_ref(); print("wireRef", n, N.st(r))
if step == "cables":
    cab = {}
    for w in N.wires(): cab.setdefault(w["Wire ID"].split(".")[0], []).append(w)
    for c, ws in sorted(cab.items()):
        if len(sys.argv) > 2 and c not in sys.argv[2:]: continue
        r = N.route(f"Cable route {c}", ws, f"croute_{c}", cable=True, cid=c)
        print(c, len(ws), N.st(r))
if step == "states":
    print(N.states(""))
