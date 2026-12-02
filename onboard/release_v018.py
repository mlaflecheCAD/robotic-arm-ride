"""Notes entry + v0.18 version on the onboard-harness work branch."""
from oh import *
VNAME = "v0.18 Onboard harness (Artifact bridge)"
CALLS = 76
ENTRY = ("- **v0.18 (2026-11-03) Onboard harness linked to Artifact (branch).** On branch 'v0.18 Onboard harness (Artifact bridge) - work' "
 "(from v0.17): new tabs Onboard Harness FS + Onboard Harness (Artifact bridge) Part Studio + Onboard Harness.csv (uploaded by Artifact). "
 "Artifact 3D CAD Bridge round trip verified: Initiate pushed 44 wires, routing routed 9 cables, Sync pulled routed lengths back into Artifact. "
 "Prompt: build the harness and set up the bridge as a new Artifact design and link to Onshape, on a branch of this document; redo the harness in Onshape if needed. "
 f"REST calls (saas key user, from the call log): about {CALLS}. Artifact REST API: about 6 read-only calls. Claude tokens: not tracked for this task.\n")
SECTION = """
## Onboard harness - Artifact 3D CAD Bridge (v0.18, 2026-11-03, branch)
Live link between Artifact and Onshape for the onboard cables. Work is on the branch **v0.18 Onboard harness (Artifact bridge) - work**; Main is unchanged.

**Artifact side:** design **Gondola Onboard Harness (Onshape)** (a copy of Gondola Onboard Cables; the v0.17 design is untouched), one harness **Onboard Harness** = W12 + W41-W44 + W51-W54, 44 wires. The bridge names each wire cable.color, so the cables were swapped to color-coded copies (W12 cores 1-10 DIN 47100, 11-16 GRY/BLK, RED/BLU, BLU/WHT, BRN/WHT, BLK/WHT, BRN/BLK - nearest codes Artifact has; W43/W53 BRN, BLU, GRN/YEL; W44/W54 WHT, BRN, GRN, YEL) so every wire ID is unique. Connections are identical to v0.17 (44/44 checked via the Artifact API).

**Onshape side (Part Studio Onboard Harness (Artifact bridge)):**
- Onboard Harness (Artifact bridge) feature: connector proxies named exactly as the Artifact refs (XR-X1, XG-X1, XG-X2, P-B11 ... P-Y22), 88 pin mate connectors (elecPin), 9 guide curves (rcGuide). Ride frame, robot at HOME, gondola on the flange as in RC-000; positions measured from the KUKA, pedestal and seat-station studios.
- public wire routing wire routing by reference: Wire data reads **Onboard Harness.csv** (the blob Artifact writes), Wire ref, 9 Cable routes.
- routing reads only IEC or full color names; Artifact writes 3-letter codes (BRN), so the feature unmaps the routing library's color column and wires draw gray. Artifact's CSV stays the live source.

**Routed lengths (synced to Artifact):** W12 7175 mm; W41 555, W42 1370, W43 605, W44 1330; W51 505, W52 1325, W53 660, W54 1390 mm.

**How to use:** change pinouts in Artifact, press Sync (uploads the CSV, routing re-routes here), press Sync again to pull lengths. Change routing by editing the guide points in onboard/gen_fs.py (~/robotic-arm-ride/onboard, deploy.py) and press Sync in Artifact.

**Open:** dress pack is routed at HOME without service loops at A1 / A3 / A4-A6 - add the KUKA energy-supply loop allowance before ordering W12. W41/W42/W51/W52 are fixed 2 m molded cordsets (XZCP1141L2): the routed 0.5-1.4 m means the excess has to be coiled - consider 1 m cordsets for W41/W51. Valve plug glands are turned outboard and pass through the lock housing cover (needs a grommet). Guides were clearance-checked against bounding boxes only. routing flags minimum bend radius at the pin fan-outs in its table (3 x wire diameter). Merge to Main after review.
"""
old = get(f"/documents/{DID}/notes").json()["notes"]
marker = "## Change log\n"; assert marker in old
txt = ENTRY + SECTION
assert "<" not in txt and ">" not in txt
new = old.replace(marker, marker + ENTRY, 1).rstrip() + "\n" + SECTION
post(f"/documents/{DID}/notes", json={"notes": new, "oldClientNotes": old}).raise_for_status()
v = post(f"/documents/d/{DID}/versions", json={"documentId": DID, "workspaceId": W(), "name": VNAME, "description": "# " + VNAME + "\n" + ENTRY + SECTION})
v.raise_for_status(); save(v018=v.json()["id"]); print("version", v.json()["id"])
