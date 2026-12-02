"""Upload the onboard cable package to the saas Onshape doc, update Notes, cut v0.17 version + branch.
Run from the repo root: python release_pkg/release_onshape.py
"""
import json, os, sys
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "lib"))
import requests
from osapi import AUTH, BASE, get, post, _count

DID, WID = "fdb55a122da594a648094528", "7a0045c4fa1c9b73bff65e36"
HERE = os.path.dirname(os.path.abspath(__file__))
VNAME = "v0.17 Onboard cable package (Artifact)"
FILES = [
    ("6-Axis Robotic Arm Ride - Onboard Cable Package Rev A.pdf", "application/pdf"),
    ("6-Axis Robotic Arm Ride - Gondola Onboard Cables Schematic Rev A.pdf", "application/pdf"),
    ("Onboard Cable Package data.zip", "application/zip"),
]
CALLS_BEFORE = 5  # lookups made earlier in this task (versions x2, elements, workspaces, notes)

SECTION = """
## Onboard cable package (v0.17, 2026-11-03)
Cable drawing package for the cables carried on the robot and gondola, built in Artifact (app.artifact.engineer, project 6-Axis Robotic Arm Ride, diagram Gondola Onboard Cables, draft Variant A) and released here as three tabs:
- **6-Axis Robotic Arm Ride - Onboard Cable Package Rev A.pdf** - cable schedule, point-to-point wire list, XR / XG terminal maps with ferrules, BOM with purchasing notes, verification, open items, part references.
- **6-Axis Robotic Arm Ride - Gondola Onboard Cables Schematic Rev A.pdf** - the Artifact schematic, one A2 sheet.
- **Onboard Cable Package data.zip** - bom.csv, connections.csv, netlist.csv (Artifact API exports), README.md and make_pkg.py (regenerates the PDF from the CSVs).

**Scope:** W12 robot dress pack 16 x 0.5 mm2 (XR robot base to XG gondola backbone, through A1-A6) and seat cables W41-W44 (seat 1) / W51-W54 (seat 2) from XG to restraint sensors B11/B12/B21/B22, lock 1 valve coils Y11/Y21 and lock 2 pawl solenoids Y12/Y22. 48 conductors.

**Catalog parts (Schneider Electric / Telemecanique):** sensor cordsets XZCP1141L2 (M12 4-pin, 2 m PUR); valve plug XZCC43FCP40B (DIN 43650 form A); pawl plug XZCC12FDM40B (M12 field-wireable); Linergy TR push-in terminals NSYTRP22 x56 + NSYTRP22PE x2, end covers NSYTRACR22 x3, end stops NSYTRAABV35 x6, DIN rail NSYSDR200BD x2; ferrules DZ5CE003 / DZ5CE005 / DZ5CE007, twin AZ5DE007 at X2.6, X2.12, X2.14.4, X2.14.8.

**XG layout:** X1 1-16 receives W12 terminal-for-terminal; field-side X2 carries the seat cables (X2.1-12 bridged to X1.1-12, X2.13.1-13.4 +24 V, X2.14.1-14.8 0 V, PE1/PE2), so no terminal carries more than 2 conductors.

**Verified:** all 48 conductors match the ride electrical model (elec/model.py); Artifact rules check passes except the intentional W12 spares 15/16 (cap and stow in Artifact).

**Open:** cap and stow W12 15/16; confirm estimated lengths (W12 7.0 m, W43/W44 1.5 m, W53/W54 2.0 m) against the routed gondola; XZCC12FDM40B may be discontinued and its gland is at the limit for the 6.0 mm cable; source the bulk PUR cables; release the Artifact diagram to get harness drawings and PLMXML.
"""


def changelog(calls):
    return ("- **v0.17 (2026-11-03) Onboard cable package.** Added the Onboard Cable Package PDF, the Gondola Onboard "
            "Cables schematic PDF and the data zip (see the Onboard cable package section). Built in Artifact with its "
            "Copilot plus manual library edits; Schneider Electric / Telemecanique catalog parts; XG field-side terminal "
            "row X2; A2 single-sheet layout; 48/48 connections verified against elec/model.py. Note: the v0.16 entry "
            "below was never cut as an Onshape version, so this is the first version after v0.15. "
            "Prompt: create a cable drawing package for the onboard cables in Artifact, fix the XG 0 V overload and "
            f"layout, fill lengths, pick Schneider (or FANUC) catalog parts, fix the duplicated cordset lines in the BOM, "
            f"add terminal blocks, ferrules, end plates and DIN rail, clean up overlapping sheets, then create a "
            f"documentation package in the Onshape doc and version it. "
            f"REST calls (saas key user, counted by hand): {calls} for this version (5 lookups, 3 tab uploads, "
            f"3 Notes calls, 1 version, 1 branch). Artifact REST API: about 12 read-only export calls. "
            f"Claude tokens: not tracked for this task.\n")


def upload(name, ctype):
    path = os.path.join(HERE, name)
    url = f"{BASE}/blobelements/d/{DID}/w/{WID}"
    with open(path, "rb") as f:
        r = requests.post(url, auth=AUTH, headers={"Accept": "application/vnd.onshape.v1+json"},
                          files={"file": (name, f, ctype)},
                          data={"encodedFilename": name, "fileContentLength": str(os.path.getsize(path)),
                                "translate": "false", "storeInDocument": "true"})
    _count("POST", url, r.status_code)
    r.raise_for_status()
    return r.json()["id"]


ids = {n: upload(n, t) for n, t in FILES}
print("tabs", json.dumps(ids, indent=1))

calls = CALLS_BEFORE + len(FILES) + 3 + 2
old = get(f"/documents/{DID}/notes").json()["notes"]
entry = changelog(calls)
marker = "## Change log\n"
assert marker in old
new = old.replace(marker, marker + entry, 1).rstrip() + "\n" + SECTION
assert "<" not in entry + SECTION and ">" not in (entry + SECTION).replace("->", "")
r = post(f"/documents/{DID}/notes", json={"notes": new, "oldClientNotes": old})
r.raise_for_status()
check = get(f"/documents/{DID}/notes").json()["notes"]
print("notes ok", "v0.17 (2026-11-03)" in check and "Onboard cable package (v0.17" in check)

desc = "# " + VNAME + "\n" + entry + SECTION
v = post(f"/documents/d/{DID}/versions",
         json={"documentId": DID, "workspaceId": WID, "name": VNAME, "description": desc})
v.raise_for_status()
vid = v.json()["id"]
print("version", vid)
b = post(f"/documents/d/{DID}/workspaces", json={"name": VNAME, "versionId": vid, "isPublic": False})
b.raise_for_status()
print("branch", b.json()["id"], b.json()["name"])
json.dump({"tabs": ids, "version": vid, "branch": b.json()["id"]},
          open(os.path.join(HERE, "onshape_release_ids.json"), "w"), indent=1)
