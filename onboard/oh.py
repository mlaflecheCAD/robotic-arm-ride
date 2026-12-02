"""Onboard harness (Artifact bridge) helpers - saas doc, branch workspace."""
import json, os, sys
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "lib"))
os.environ["OSAPI_ENV"] = "saas"
from osapi import get, post, AUTH, BASE, _count
import requests
DID = "fdb55a122da594a648094528"
V17 = "ff701a5e1401bd4e618ee1ec"
HERE = os.path.dirname(os.path.abspath(__file__))
IDF = os.path.join(HERE, "ids.json")
def ids(): return json.load(open(IDF)) if os.path.exists(IDF) else {}
def save(**kw):
    d = ids(); d.update(kw); json.dump(d, open(IDF, "w"), indent=1); return d
def W(): return os.environ.get("OH_WID") or ids()["wid"]
def fs_eval(eid, script, wid=None, vid=None):
    wv = f"v/{vid}" if vid else f"w/{wid or W()}"
    r = post(f"/partstudios/d/{DID}/{wv}/e/{eid}/featurescript", json={"script": script, "queries": {}})
    return r.json()
def unpack(v):
    """BTFSValue JSON -> python"""
    if isinstance(v, dict):
        t = v.get("typeTag", ""); bt = v.get("btType", "")
        if "BTFSValueArray" in bt: return [unpack(x) for x in v["value"]]
        if "BTFSValueMap" in bt: return {unpack(e["key"]): unpack(e["value"]) for e in v["value"]}
        if "value" in v: 
            x = v["value"]
            return unpack(x) if isinstance(x, (dict, list)) else x
    if isinstance(v, list): return [unpack(x) for x in v]
    return v
