"""RC-500 safety fence sub-assembly (whole fence Part Studio, rigid group) placed in RC-000 by a fastened mate ORIGIN -> foundation ORIGIN."""
import sys, time; import rc, asmlib as al
I = [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
E, A, FF = rc.IDS["fencePs"], rc.IDS["fenceAsm"], rc.IDS["fenceFid"]
B = f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{A}"
if not rc.get(B).json()["rootAssembly"]["instances"]:
    rc.post(B + "/instances", json={"documentId": rc.DID, "workspaceId": rc.WID, "elementId": E, "isAssembly": False, "isWholePartStudio": True, "includePartTypes": ["PARTS"]}); time.sleep(2)
    inst = rc.get(B).json()["rootAssembly"]["instances"]
    al.add(A, al.group(A, "RC-500 fence rigid", [[i["id"]] for i in inst]))
inst = rc.get(B).json()["rootAssembly"]["instances"]
print("RC-500 parts", len(inst))
# owner of the ORIGIN connector = the post at the first fence corner (SW)
s = 'function(context is Context, queries){ return evaluateQuery(context, qOwnerBody(qCreatedBy(makeId("%s") + "mc", EntityType.BODY))); }' % FF
r = rc.fs_eval(E, 'function(context is Context, queries){ const o = evMateConnector(context, {"mateConnector": qCreatedBy(makeId("%s") + "mc", EntityType.BODY)}); return o.origin / meter; }' % FF)
T = rc.IDS["mfg"]["RC-000"]; TB = f"/assemblies/d/{rc.DID}/w/{rc.WID}/e/{T}"
td = rc.get(TB).json(); top = {i["elementId"]: i["id"] for i in td["rootAssembly"]["instances"]}
if A not in top:
    rc.post(TB + "/transformedinstances", json={"transformGroups": [{"transform": I, "instances": [{"documentId": rc.DID, "workspaceId": rc.WID, "elementId": A, "isAssembly": True, "isWholePartStudio": False}]}]}); time.sleep(3)
    td = rc.get(TB).json(); top = {i["elementId"]: i["id"] for i in td["rootAssembly"]["instances"]}
fnd = next(i["id"] for i in td["rootAssembly"]["instances"] if i["type"] == "Part" and i.get("elementId") == rc.IDS["foundationPs"])
# try each fence part as connector owner until the mate resolves (the owner is the first corner post)
posts = [i for i in inst if i["name"].startswith("RC-510")]
for p in posts:
    fid, st = al.add(T, al.mate(T, "RC-500 safety fence to site origin", "FASTENED", al.q(None, None, f"{FF}.mc", [top[A], p["id"]]), al.q(None, None, f"{rc.IDS['foundationFid']}.mc", [fnd])))
    if st == "OK":
        rc.save(fenceMate=fid); break
    import osapi, urllib.parse as up; osapi.delete(TB + f"/features/featureid/{up.quote(fid, safe='')}")
print("mate", st)
