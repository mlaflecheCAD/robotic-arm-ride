import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import os, sys, requests
from dotenv import dotenv_values
K = dotenv_values(f"{ROOT}/.env.artifact")
key = next(v for k, v in K.items() if v)
H = {"Authorization": f"Bearer {key}"}
B = "https://app.artifact.engineer/api/v1"
def g(p, **params):
    r = requests.get(B + p, headers=H, params=params); r.raise_for_status(); return r
