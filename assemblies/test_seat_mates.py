"""Drive the RC-33n seat-station joints and read the results back (then return everything to 0 = closed/locked)."""
import math, sys, rc
from build_seat_mates import eid
n = sys.argv[1] if len(sys.argv) > 1 else "1"

def mv(A):
    return {m["mateName"]: m for m in rc.get(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/matevalues").json().get("mateValues", [])}

def drive(A, name, val):
    m = mv(A)[name]
    body = {"featureId": m["featureId"], "jsonType": m["jsonType"], "ownerOccurrencePath": []}
    body["rotationZ" if m["jsonType"] in ("Revolute",) else "translationZ"] = val
    r = rc.post(f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}/matevalues", json={"mateValues": [body]})
    return r.status_code

def show(A, names):
    m = mv(A)
    return {k: (round(math.degrees(m[k]["rotationZ"]), 2) if "rotationZ" in m[k] and m[k]["jsonType"] == "Revolute" else round(m[k].get("translationZ", 0) * 1000, 2)) for k in names if k in m}

if __name__ == "__main__":
  A2 = eid(f"RC-33{n}-2"); A3 = eid(f"RC-33{n}-3"); A4 = eid(f"RC-33{n}-4")
  print("restraint open 40:", drive(A2, "Restraint pivot", math.radians(40)), show(A2, ["Restraint pivot"]))
  lev, th = 0.1, math.radians(40)
  exp = math.hypot(lev * math.cos(th) - lev, 0.32 + lev * math.sin(th)) - 0.32
  print("lock 1 lever 40:", drive(A3, "Lock lever pivot", th), show(A3, ["Lock lever pivot", "Rod-end pin", "Cylinder base pin", "Cylinder stroke"]), f"expected stroke {exp*1000:.1f} mm")
  print("lock 2 sector 30:", drive(A4, "Ratchet sector pivot", math.radians(30)), show(A4, ["Ratchet sector pivot"]))
  print("pawl A 8 / plunger A 5 mm:", drive(A4, "Pawl A pivot", math.radians(8)), drive(A4, "Solenoid A plunger", 0.005), show(A4, ["Pawl A pivot", "Solenoid A plunger", "Pawl B pivot"]))
  print("limit test pawl B 25 (limit 10):", drive(A4, "Pawl B pivot", math.radians(25)), show(A4, ["Pawl B pivot"]))
  for A, names in ((A2, ["Restraint pivot"]), (A3, ["Lock lever pivot"]), (A4, ["Ratchet sector pivot", "Pawl A pivot", "Pawl B pivot", "Solenoid A plunger", "Solenoid B plunger"])):
      for nm in names:
          drive(A, nm, 0.0)
  print("reset:", show(A3, ["Lock lever pivot", "Cylinder stroke"]), show(A4, ["Ratchet sector pivot", "Pawl A pivot", "Solenoid A plunger"]))
