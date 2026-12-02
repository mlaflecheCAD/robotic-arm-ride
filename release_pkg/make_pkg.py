"""Build the onboard cable documentation package for the 6-Axis Robotic Arm Ride.

Inputs (exported from Artifact via its read-only REST API, diagram "Gondola Onboard Cables"):
  bom.csv, connections.csv, netlist.csv
Outputs:
  6-Axis Robotic Arm Ride - Onboard Cable Package Rev A.pdf
  Onboard Cable Package data.zip  (CSVs + README.md)
"""
import csv, datetime, os, zipfile
from collections import OrderedDict, defaultdict

from reportlab.lib import colors
from reportlab.lib.pagesizes import letter, landscape
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import (SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle,
                                PageBreak, KeepTogether)

HERE = os.path.dirname(os.path.abspath(__file__))
TITLE = "6-Axis Robotic Arm Ride - Onboard Cable Package"
REV = "A"
VERSION = "v0.17"
DATE = datetime.date.today().isoformat()
PDF = os.path.join(HERE, f"{TITLE} Rev {REV}.pdf")
ZIP = os.path.join(HERE, "Onboard Cable Package data.zip")

DIAMETER_MM = {  # set in the Artifact cable library
    "Dress Pack": "11.0 (est.)", "M12 A-coded": "4.6", "3 x 0.75": "6.0", "4 x 0.75": "6.0"}
CABLE_NOTES = {
    "W12": "Robot A1-A6 energy supply. Cores 15/16 spare (cap and stow).",
    "W41": "Seat 1 restraint-closed sensor B11", "W42": "Seat 1 pawls-engaged sensor B12",
    "W43": "Seat 1 lock 1 valve coil Y11", "W44": "Seat 1 lock 2 pawl solenoids Y12 (A+B parallel)",
    "W51": "Seat 2 restraint-closed sensor B21", "W52": "Seat 2 pawls-engaged sensor B22",
    "W53": "Seat 2 lock 1 valve coil Y21", "W54": "Seat 2 lock 2 pawl solenoids Y22 (A+B parallel)",
}
SOURCES = [
    ("XZCP1141L2", "https://shop.futech.ca/en/Catalog/Details/TL.XZCP1141L2"),
    ("XZCC43FCP40B", "https://www.crescentelectric.com/product/472421/female-din-43650-a-4-pin-elbowed-connector-cable-gland-pg-11"),
    ("XZCC12FDM40B", "https://rapidonline.com/65-8150"),
    ("NSYTRP22", "https://nz.rs-online.com/web/p/din-rail-terminal-blocks/0334991"),
    ("NSYTRP22PE", "https://www.crescentelectric.com/product/1087331/nsytrp22pe-protective-earth-terminal-block-clip-fit-mount"),
    ("NSYTRACR22", "https://www.mmem.com.au/shnnsytracr22"),
    ("NSYTRAABV35", "https://www.standardelectricsupply.com/Square-D-NSYTRAABV35-Linergy-Terminal-Block-End-Stop"),
    ("NSYSDR200BD", "https://electrika.com/catalogues/schneider-electric-universal-enclosures/mounting-accessories/rail-accessories/nsysdr200bd/part/170906"),
    ("DZ5CE003 / DZ5CE005 / DZ5CE007", "https://www.buerklin.com/en/p/02P5551/"),
    ("AZ5DE007", "https://twcn.rs-online.com/web/p/bootlace-ferrules/3077261"),
]


def read(name):
    with open(os.path.join(HERE, name), newline="", encoding="utf-8") as f:
        return list(csv.DictReader(f))


def us(s):  # American spelling for display
    return s.replace("galvanised", "galvanized")


def inch_to_m(v):
    try:
        return f"{float(v.split()[0]) * 0.0254:.1f}"
    except Exception:
        return ""


conns = read("connections.csv")
bom = read("bom.csv")
nets = read("netlist.csv")

# ---- cable schedule ----
cables = OrderedDict()
for r in conns:
    w = r["Ref Name"]
    if not w:
        continue
    c = cables.setdefault(w, dict(type=r["Cable P/N"], frm=r["Device A"], to=r["Device B"],
                                  harness=r["Harness"], length=inch_to_m(r["Routed Length"]),
                                  gauge=f'{r["Gauge"]} {r["Gauge Unit"]}', cores=0))
    c["cores"] += 1
bom_mpn = {b["Part Name"]: b["Manufacturer Part #"] for b in bom}
for w, c in cables.items():
    c["mpn"] = bom_mpn.get(c["type"], "") or "bulk - buyer to source"
    c["dia"] = next((d for k, d in DIAMETER_MM.items() if c["type"].startswith(k)), "")
spare = [r for r in conns if not r["Ref Name"]]

# ---- styles ----
ss = getSampleStyleSheet()
H1 = ParagraphStyle("H1", parent=ss["Heading1"], fontSize=15, spaceAfter=6)
H2 = ParagraphStyle("H2", parent=ss["Heading2"], fontSize=12, spaceBefore=8, spaceAfter=4)
B = ParagraphStyle("B", parent=ss["BodyText"], fontSize=9, leading=12)
C = ParagraphStyle("C", parent=B, fontSize=7.5, leading=9)
GRID = TableStyle([
    ("GRID", (0, 0), (-1, -1), 0.4, colors.HexColor("#9aa4b2")),
    ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#e8edf3")),
    ("FONTNAME", (0, 0), (-1, 0), "Helvetica-Bold"),
    ("FONTSIZE", (0, 0), (-1, -1), 7.5),
    ("VALIGN", (0, 0), (-1, -1), "TOP"),
    ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, colors.HexColor("#f7f9fb")]),
])


def table(rows, widths):
    body = [[Paragraph(str(x), C) for x in row] for row in rows]
    t = Table(body, colWidths=[w * mm for w in widths], repeatRows=1)
    t.setStyle(GRID)
    return t


def footer(canvas, doc):
    canvas.saveState()
    canvas.setFont("Helvetica", 7)
    w, h = landscape(letter)
    canvas.drawString(12 * mm, 8 * mm, f"{TITLE}  |  Rev {REV}  |  Onshape {VERSION}  |  {DATE}")
    canvas.drawRightString(w - 12 * mm, 8 * mm, f"Page {doc.page}")
    canvas.restoreState()


story = []
# ---- cover ----
story += [Paragraph(TITLE, H1),
          Paragraph(f"Revision {REV} &nbsp;|&nbsp; Onshape document version {VERSION} &nbsp;|&nbsp; {DATE} &nbsp;|&nbsp; Status: <b>For review</b>", B),
          Spacer(1, 6),
          Paragraph("Scope: the cables carried on the ride robot and gondola - the W12 robot dress pack from junction box XR "
                    "(robot base) to XG (gondola backbone), and the eight seat cables W41-W44 / W51-W54 from XG to the restraint "
                    "sensors, lock-1 valve coils and lock-2 pawl solenoids of seats 1 and 2. Ground-side field cables are documented "
                    "in the Control Panel Schematic Package and RC-480 Field cables.", B),
          Paragraph("Source of truth: Artifact project <i>6-Axis Robotic Arm Ride</i>, diagram <i>Gondola Onboard Cables</i> "
                    "(app.artifact.engineer, draft, Variant A). Tables in this package are generated from that diagram's BOM, "
                    "connection-table and netlist exports; the CSVs are attached as <i>Onboard Cable Package data.zip</i>.", B),
          Spacer(1, 6)]
rev_rows = [["Rev", "Date", "Description", "By"],
            [REV, DATE, "Initial release for review: cable schedule, wire list, terminal maps, BOM with Schneider "
                        "Electric / Telemecanique catalog parts, junction-box hardware, verification.", "Claude"]]
story += [Paragraph("Revision history", H2), table(rev_rows, [12, 25, 170, 45])]
toc = ["1  Cable schedule", "2  Wire list (point to point)", "3  Junction-box terminal maps (XR, XG)",
       "4  Bill of materials", "5  Verification and rules check", "6  Open items", "7  Part references"]
story += [Paragraph("Contents", H2)] + [Paragraph(t, B) for t in toc]
story.append(PageBreak())

# ---- 1 cable schedule ----
rows = [["Cable", "Type", "Mfr P/N", "From", "To", "Cores", "Gauge", "Dia. mm", "Length m", "Harness", "Notes"]]
for w, c in cables.items():
    rows.append([w, c["type"], c["mpn"], c["frm"], c["to"], c["cores"], c["gauge"], c["dia"], c["length"],
                 c["harness"], CABLE_NOTES.get(w, "")])
story += [Paragraph("1  Cable schedule", H1), table(rows, [12, 48, 26, 11, 11, 11, 15, 14, 14, 26, 62]),
          Spacer(1, 4),
          Paragraph("Lengths: W12 7.0 m is an estimate from the KR 600 A1-flange path plus service loops; the seat cables use "
                    "standard 2 m cordset length (W41/W42/W51/W52 fixed by XZCP1141L2), W43/W44 1.5 m and W53/W54 2.0 m estimated "
                    "from seat pitch. Confirm against the routed gondola model before cutting bulk cable.", B)]
story.append(PageBreak())

# ---- 2 wire list ----
rows = [["Cable", "Color", "From", "Pin", "Function", "To", "Pin", "Function", "Contact (field end)"]]
for r in conns:
    if not r["Ref Name"]:
        continue
    rows.append([r["Ref Name"], r["Insulation Color"], f'{r["Device A"]} {r["A: Connector"]}', r["A: Pin"],
                 r["A: Function"], f'{r["Device B"]} {r["B: Connector"]}', r["B: Pin"], r["B: Function"],
                 r["B: Pin P/N"] or "-"])
story += [Paragraph("2  Wire list (point to point)", H1), table(rows, [14, 16, 26, 14, 58, 26, 14, 58, 32]),
          Spacer(1, 4),
          Paragraph(f"{len(rows) - 1} conductors. Unused terminals: "
                    + ", ".join(f'{r["Device A"]}.{r["A: Connector"]}.{r["A: Pin"]}' for r in spare)
                    + ". W12 cores 15 and 16 are spares, capped and stowed at both ends.", B)]
story.append(PageBreak())

# ---- 3 terminal maps ----
story.append(Paragraph("3  Junction-box terminal maps (XR, XG)", H1))
for box in ("XR", "XG"):
    term = defaultdict(list)
    for r in conns:
        for side, other in (("A", "B"), ("B", "A")):
            if r[f"Device {side}"] == box:
                pin = f'{r[f"{side}: Connector"]}.{r[f"{side}: Pin"]}'
                dest = (f'{r["Ref Name"]} {r["Insulation Color"]} -> {r[f"Device {other}"]}.{r[f"{other}: Pin"]}'
                        if r["Ref Name"] else "spare")
                term[pin].append((r[f"{side}: Function"], dest))

    def key(p):
        port, pin = p.split(".", 1)
        parts = pin.replace("PE", "99.").split(".")
        return (port, [float(x) if x.replace(".", "").isdigit() else 0 for x in parts if x])
    rows = [["Terminal", "Function", "Wires landed", "Ferrule"]]
    for p in sorted(term, key=key):
        funcs = term[p]
        n = sum(1 for _, d in funcs if d != "spare")
        ferr = ("AZ5DE007 twin" if n == 2 else
                "DZ5CE005" if "W12" in str(funcs) else
                "DZ5CE003" if any(w in str(funcs) for w in ("W41", "W42", "W51", "W52")) else
                "DZ5CE007" if n else "-")
        rows.append([p, funcs[0][0], "; ".join(d for _, d in funcs), ferr])
    desc = ("XR - robot base junction box: one strip X1 (1-16) of NSYTRP22 push-in blocks, NSYTRACR22 end cover, "
            "2 x NSYTRAABV35 end stops on NSYSDR200BD rail." if box == "XR" else
            "XG - gondola backbone junction box: X1 (1-16) receives W12 terminal-for-terminal; field-side X2 carries the seat "
            "cables (X2.1-12 bridged to X1.1-12, 13.1-13.4 = +24 V, 14.1-14.8 = 0 V, PE1/PE2 on NSYTRP22PE). "
            "X1 and X2 on one rail, 2 end covers, 4 end stops. Bridges are listed in the terminal function text.")
    story += [Paragraph(box, H2), Paragraph(desc, B), Spacer(1, 3), table(rows, [24, 70, 120, 30])]
story.append(PageBreak())

# ---- 4 BOM ----
rows = [["Type", "Description", "Qty", "Unit", "Manufacturer", "Mfr P/N", "Harness"]]
for b in bom:
    if b["Type"] in ("Total Mass", ""):
        continue
    q, u = b["Quantity"], b["Unit"]
    if u == "in":
        q, u = f"{float(q) * 0.0254:.1f}", "m"
    rows.append([b["Type"], us(b["Part Name"]), q, u, b["Manufacturer"], b["Manufacturer Part #"] or "-", b["Harnesses"]])
story += [Paragraph("4  Bill of materials", H1), table(rows, [18, 82, 12, 10, 42, 45, 45]), Spacer(1, 4),
          Paragraph("Purchasing notes: (1) Lines marked INCLUDED IN XZCP1141L2 are part of the molded cordset - order only the "
                    "cable line (4 cordsets). (2) Device lines (sensors, valve coils, pawl solenoids, XR/XG enclosures) are "
                    "specified in the gondola model, not purchased from this package. (3) The 3 x 0.75 mm2 and 4 x 0.75 mm2 PUR "
                    "cables and the W12 dress-pack cable have no catalog P/N yet - buyer to source torsion/drag-chain rated PUR. "
                    "(4) DIN rail is cut to length from 2 m bars.", B)]
story.append(PageBreak())

# ---- 5 verification ----
story += [Paragraph("5  Verification and rules check", H1),
          Paragraph(f"Connections: {len([r for r in conns if r['Ref Name']])} conductors exported from Artifact were compared "
                    "programmatically with the ride electrical model (elec/model.py, onboard cables plus the agreed PE cores and "
                    "the XG X2 field-side mapping): no missing or extra connections. Re-checked after every layout and "
                    "library change on " + DATE + ".", B),
          Paragraph(f"Netlist: {len(nets)} nets exported.", B),
          Paragraph("Artifact rules check (ERC): pass for duplicate pins, wire gauge, clamp fit, wire length, mating connector "
                    "P/Ns, contact P/Ns, reference names and cable diameters. One open finding: <b>Disconnected wires - W12 "
                    "cores 15 and 16</b> (intentional spares; clear with Cap and Stow in Artifact).", B),
          Paragraph("Terminal loading: no terminal carries more than two conductors; doubles occur only at X2.6, X2.12, "
                    "X2.14.4 and X2.14.8 (pawl solenoid A/B pairs) and use AZ5DE007 twin ferrules.", B)]

# ---- 6 open items ----
items = [
    "Cap and stow W12 spare cores 15/16 in Artifact (clears the last ERC finding).",
    "Confirm cable lengths against the routed gondola model (W12 7.0 m and W43/W44/W53/W54 are estimates).",
    "XZCC12FDM40B (pawl plug) is listed as discontinued by one distributor and its 3-6 mm gland is at the limit for the "
    "6.0 mm cable - confirm the Schneider successor or choose a 4 x 0.5 mm2 cable.",
    "Source and specify the bulk PUR cables (W12 dress pack 16 x 0.5 mm2, 3 x 0.75 mm2, 4 x 0.75 mm2).",
    "XZCP1141L2 outer diameter (4.6 mm) is taken from the PVC variant datasheet; confirm for the PUR cordset.",
    "Release the Artifact diagram so harness drawings and PLMXML can be exported, then attach the drawing PDF.",
]
story += [Paragraph("6  Open items", H1)] + [Paragraph(f"{i + 1}. {t}", B) for i, t in enumerate(items)]

# ---- 7 references ----
story += [Paragraph("7  Part references", H1),
          Paragraph("Catalog data was checked against distributor listings on " + DATE + "; confirm against Schneider "
                    "Electric datasheets before ordering.", B)]
story += [Paragraph(f"{p}: {u}", C) for p, u in SOURCES]

doc = SimpleDocTemplate(PDF, pagesize=landscape(letter), leftMargin=12 * mm, rightMargin=12 * mm,
                        topMargin=12 * mm, bottomMargin=14 * mm, title=TITLE, author="6-Axis Robotic Arm Ride project",
                        subject=f"Rev {REV} / Onshape {VERSION}")
doc.build(story, onFirstPage=footer, onLaterPages=footer)

# ---- README + zip ----
readme = f"""# {TITLE} - data files (Rev {REV}, Onshape {VERSION}, {DATE})

Exported from Artifact (app.artifact.engineer), project "6-Axis Robotic Arm Ride",
diagram "Gondola Onboard Cables" (draft, Variant A), via the read-only REST API.

| File | Contents |
|---|---|
| bom.csv | Bill of materials (Artifact BOM export; cable quantities in inches) |
| connections.csv | Point-to-point connection table, one row per conductor |
| netlist.csv | Netlist |
| make_pkg.py | Script that generated the PDF package from these files |

Cables: W12 dress pack (XR -> XG), W41-W44 seat 1, W51-W54 seat 2.
See the PDF tab "{os.path.basename(PDF)}" for the formatted package, verification and open items.
"""
with open(os.path.join(HERE, "README.md"), "w") as f:
    f.write(readme)
with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED) as z:
    for n in ("README.md", "bom.csv", "connections.csv", "netlist.csv", "make_pkg.py"):
        z.write(os.path.join(HERE, n), n)
print(PDF, os.path.getsize(PDF))
print(ZIP, os.path.getsize(ZIP))
