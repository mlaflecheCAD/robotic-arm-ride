"""Drive the RC-200 robot assembly (and with it RC-000) to a ride program position:  python assemblies/pose.py LOAD   (names: python assemblies/pose.py list)"""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import sys, json; import rc, asmlib as al
P = {s["name"].replace(" ", "_").upper(): s for s in json.load(open(f"{ROOT}/data/ride_program.json"))}
n = sys.argv[1].replace(" ", "_").upper() if len(sys.argv) > 1 else "LIST"
if n == "LIST": print(list(P)); sys.exit()
s = P[n]; R = rc.IDS["kukaAsm"]; M = rc.IDS["kukaMates"]   # RC-200 robot assembly: named positions live here
for k in range(6): al.drive(R, M[f"J{k+1}"], s["mate"][k])
print(n, "KUKA", s["kuka"], "-> mates", s["mate"])
