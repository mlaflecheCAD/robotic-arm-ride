from oh import *
MW = "7a0045c4fa1c9b73bff65e36"
import sys
CALLS = int(sys.argv[1])
VNAME = "v0.18.1 Gondola harness in RC-300 (RC-350)"
ENTRY = ("- **v0.18.1 (2026-11-03) Gondola harness in the product structure.** New feature Onboard Harness parts (end of the Onboard Harness (Artifact bridge) "
 "Part Studio) sweeps each routed cable at its outer diameter as a normal part named with the routing library's routed length, plus connector proxies (the routing library's composites "
 "cannot be inserted over REST). New sub-assembly RC-350 Gondola onboard harness (XG + seat cables W41-W54), 18 parts placed in the gondola frame, inserted "
 "in RC-300 and added to the RC-300 rigid group, so it moves with the gondola in every pose. W12 dress pack is NOT in an assembly yet (routed at HOME only; it "
 "spans the moving robot links). Note: the RC-300 rigid group already showed ERROR at v0.17. "
 "Prompt: I merged, but I do not see how the gondola harness shows up in the top level assemblies. "
 f"REST calls (saas key user, from the call log): about {CALLS}. Claude tokens: not tracked for this task.\n")
old = get(f"/documents/{DID}/notes").json()["notes"]
marker = "## Change log\n"; assert marker in old and "<" not in ENTRY and ">" not in ENTRY
add = ("\n**Assemblies (v0.18.1):** RC-000 / RC-300 / RC-350 Gondola onboard harness holds the seat cables W41-W54, XG terminal strips and seat connector proxies "
       "(gondola frame, moves with the gondola). The parts come from the Onboard Harness parts feature, which re-reads the routing library's lengths on every regen, so after an "
       "Artifact Sync the part names update. W12 dress pack exists only in the Part Studio (HOME pose).\n")
new = old.replace(marker, marker + ENTRY, 1).rstrip() + "\n" + add
post(f"/documents/{DID}/notes", json={"notes": new, "oldClientNotes": old}).raise_for_status()
v = post(f"/documents/d/{DID}/versions", json={"documentId": DID, "workspaceId": MW, "name": VNAME, "description": "# " + VNAME + "\n" + ENTRY + add})
v.raise_for_status(); save(v0181=v.json()["id"]); print("version", v.json()["id"])
