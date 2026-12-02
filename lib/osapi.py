"""Onshape REST helper for this repo (saas.onshape.com). Logs every non-2xx with the response body.

Keys come from, in order:
  1. ONSHAPE_ACCESS_KEY / ONSHAPE_SECRET_KEY already set in the environment
  2. <repo>/.env.saas  (gitignored - copy .env.saas.example and fill it in)
  3. ~/recip-saw/.env.saas (the original author's machine)
"""
import os, json, time, sys, requests
from pathlib import Path
from dotenv import load_dotenv

ROOT = Path(__file__).resolve().parent.parent
if not os.getenv("ONSHAPE_ACCESS_KEY"):
    for env in (ROOT / ".env.saas", Path.home() / "recip-saw" / ".env.saas"):
        if env.exists():
            load_dotenv(env, override=True)
            break
AUTH = (os.getenv("ONSHAPE_ACCESS_KEY"), os.getenv("ONSHAPE_SECRET_KEY"))
BASE = os.getenv("ONSHAPE_BASE_URL", "https://saas.onshape.com") + "/api/v12"
H = {"Content-Type": "application/json", "Accept": "application/vnd.onshape.v1+json"}
APILOG = ROOT / "api_errors.log"
CALLLOG = Path.home() / ".onshape_api_calls.log"   # one line per REST call: time, host, script, method, path (ids stripped), status


def _count(method, url, status):
    try:
        import re as _re
        host = url.split("/")[2]
        path = _re.sub(r"/[0-9a-f]{24}", "/:id", url.split("/api/", 1)[-1].split("?")[0])
        with open(CALLLOG, "a") as f:
            f.write(f"{time.strftime('%Y-%m-%d %H:%M:%S')}\t{host}\t{Path(sys.argv[0]).name}\t{method}\t{path}\t{status}\n")
    except Exception:
        pass


def call(method, path, **kw):
    if not AUTH[0]:
        sys.exit("No Onshape API keys: set ONSHAPE_ACCESS_KEY/ONSHAPE_SECRET_KEY or create .env.saas (see README).")
    url = path if path.startswith("http") else BASE + path
    r = requests.request(method, url, auth=AUTH, headers=H, **kw)
    _count(method, url, r.status_code)
    if not r.ok:
        msg = (f"\n=== {time.strftime('%Y-%m-%d %H:%M:%S')} {method} {url} -> {r.status_code}\n"
               f"--- request: {json.dumps(kw.get('json'))[:3000]}\n"
               f"--- response: {r.text[:6000]}\n")
        with open(APILOG, "a") as f:
            f.write(msg)
        print(f"!! HTTP {r.status_code} {method} {url}\n{r.text[:2000]}", file=sys.stderr)
    return r


def get(p, **kw):  return call("GET", p, **kw)
def post(p, **kw): return call("POST", p, **kw)
def delete(p, **kw): return call("DELETE", p, **kw)
