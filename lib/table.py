import rc, sys
def rows(table_type, eid=None):
    eid = eid or rc.IDS["ps"]
    specs = rc.get(f"/featurestudios/d/{rc.DID}/w/{rc.WID}/e/{rc.IDS['fs']}/featurespecs").json()["featureSpecs"]
    ns = specs[0]["namespace"]
    t = rc.get(f"/partstudios/d/{rc.DID}/w/{rc.WID}/e/{eid}/fstable", params={"tableType": table_type, "tableNamespace": ns}).json()
    out = []
    for tb in t.get("tables", []):
        for r in tb["rows"]:
            out.append(r["columnIdToValue"])
    return out
if __name__ == "__main__":
    for c in rows(sys.argv[1]):
        print(" | ".join(str(v) for v in c.values()))
