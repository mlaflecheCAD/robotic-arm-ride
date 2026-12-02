"""6-Axis Robotic Arm Ride REST helpers (saas, via lib/osapi.py). Counts calls in api_calls.txt."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import os, sys, json
os.environ["OSAPI_ENV"] = "saas"
import osapi
from pathlib import Path
IDS = json.loads(Path(f"{ROOT}/data/ids.json").read_text())
DID, WID = IDS["did"], IDS["wid"]
CNT = Path(f"{ROOT}/api_calls.txt")

def _n():
    n = int(CNT.read_text()) if CNT.exists() else 0
    CNT.write_text(str(n + 1))

def get(p, **k): _n(); return osapi.get(p, **k)
def post(p, **k): _n(); return osapi.post(p, **k)

def save(**kw):
    IDS.update(kw); Path(f"{ROOT}/data/ids.json").write_text(json.dumps(IDS, indent=2))

def fs_eval(eid, script):
    r = post(f"/partstudios/d/{DID}/w/{WID}/e/{eid}/featurescript", json={"script": script, "queries": {}})
    return r.json()
