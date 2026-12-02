"""
6-Axis Robotic Arm Ride control system - single source of truth (modeled on an earlier project model.py).
Four enclosures built by the Electrical Panel library: CAB (main ride control cabinet A20), CON (operator
console box A30), ES1 / ES2 (platform E-stop stations A41 / A42); field devices A10 (KUKA KR C5),
B1 (exit gate interlock), XR (robot base junction box - gondola restraint sensors and lock valves via the
robot dress pack), SITE (supply). Everything downstream (CSVs, routing wire data, schematic package PDF) is
generated from here. Signals are traced: module pin -> cabinet wire -> terminal n / nF -> cable core ->
remote terminal nF / n -> remote wire -> device pin.
"""
import csv, os, json
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")

# ---------------------------------------------------------------------------------------------------------
# Device library additions (dimensions mm W along rail, H, D; heat W; top / bottom pins). Library keys that
# already exist in ElectricalPanel.fs are reused: CB_1P, SAFETY_RLY, TB_2_5, TB_PE, ESTOP, PB_NO, PB_NC, LIGHT_24V.
# ---------------------------------------------------------------------------------------------------------
LIB = {
    "DISC_3P_63A":   dict(desc="Rotary disconnect 3P 63 A, door-interlocked, lockable", w=90, h=100, d=90, heat=4.0, mount="DIN",
                          top=["L1", "L2", "L3"], bottom=["T1", "T2", "T3"]),
    "CB_3P_32A":     dict(desc="Circuit breaker 3P 32 A, curve C, 10 kA", w=54, h=85, d=75, heat=6.0, mount="DIN",
                          top=["1", "3", "5"], bottom=["2", "4", "6"]),
    "CB_3P_10A":     dict(desc="Circuit breaker 3P 10 A, curve C", w=54, h=85, d=75, heat=3.0, mount="DIN",
                          top=["1", "3", "5"], bottom=["2", "4", "6"]),
    "CONT_40A_24VDC":dict(desc="Safety contactor 40 A AC-3, 24 VDC coil, mirror NC aux", w=55, h=110, d=115, heat=5.0, mount="DIN",
                          top=["A1", "1L1", "3L2", "5L3", "13", "21"], bottom=["A2", "2T1", "4T2", "6T3", "14", "22"]),
    "PSU_24V_20A":   dict(desc="Power supply 3x480 VAC / 24 VDC 20 A, DC OK relay", w=85, h=125, d=125, heat=45.0, mount="DIN",
                          top=["L1", "L2", "L3", "PE"], bottom=["V+1", "V+2", "V+3", "0V1", "0V2", "0V3", "13", "14"]),
    "FCPU":          dict(desc="Safety PLC F-CPU, PROFINET IO controller, PROFIsafe, SIL 3 / PL e", w=110, h=147, d=129, heat=10.0, mount="DIN",
                          top=["L+", "M", "PE"], bottom=[]),
    "FDI_16":        dict(desc="F-DI 16 x 24 VDC, 4 test pulse sources, PL e", w=35, h=147, d=129, heat=3.5, mount="DIN",
                          top=["L+", "M", "VS1", "VS2", "DI0", "DI1", "DI2", "DI3", "DI4", "DI5", "DI6", "DI7"],
                          bottom=["VS3", "VS4", "DI8", "DI9", "DI10", "DI11", "DI12", "DI13", "DI14", "DI15"]),
    "FDQ_8":         dict(desc="F-DQ 8 x 24 VDC 2 A, PM switching, PL e", w=35, h=147, d=129, heat=4.0, mount="DIN",
                          top=["L+", "M", "DQ0", "DQ1", "DQ2", "DQ3"], bottom=["DQ4", "DQ5", "DQ6", "DQ7", "M1", "M2"]),
    "DIDQ_16":       dict(desc="DI 8 / DQ 8 x 24 VDC standard I/O", w=35, h=147, d=129, heat=3.0, mount="DIN",
                          top=["L+", "M", "DI0", "DI1", "DI2", "DI3", "DI4", "DI5", "DI6", "DI7"],
                          bottom=["DQ0", "DQ1", "DQ2", "DQ3", "DQ4", "DQ5", "DQ6", "DQ7"]),
    "ETH_SWITCH_8":  dict(desc="PROFINET managed switch 8 x RJ45, 24 VDC", w=60, h=125, d=105, heat=6.0, mount="DIN",
                          top=["L+", "M", "PE"], bottom=[]),
    "TB_10":         dict(desc="Feed-through terminal 10 mm2 (per position)", w=10.2, h=60, d=50, heat=0.1, mount="DIN", top=[], bottom=[]),
    "KEY_2POS":      dict(desc="Key selector 22 mm, 2 position maintained, 1NO+1NC", w=30, h=30, d=55, heat=0.0, mount="DOOR",
                          top=["13", "21"], bottom=["14", "22"]),
}
EXISTING = {
    "CB_1P": ["1", "2"], "SAFETY_RLY": ["A1", "S11", "S12", "S21", "S22", "13", "23", "A2", "S33", "S34", "14", "24"],
    "ESTOP": ["11", "21", "12", "22"], "PB_NO": ["13", "14"], "PB_NC": ["11", "12"], "LIGHT_24V": ["X1", "X2"],
}
FIELD_PINS = {   # field devices built by the Ride Control Field feature (pins as mate connectors + elecPin)
    "A10": ["L1", "L2", "L3", "PE", "X11.1", "X11.2", "X11.3", "X11.4"],
    "B1": ["11", "12", "21", "22", "13", "14", "A1", "A2"],
    "SITE": ["L1", "L2", "L3", "PE"],
}

def pins_of(t, qty=0):
    if t in ("TB_2_5", "TB_PE", "TB_10"):
        return [str(i) for i in range(1, qty + 1)] + [f"{i}F" for i in range(1, qty + 1)]
    if t in LIB: return LIB[t]["top"] + LIB[t]["bottom"]
    return EXISTING[t]

# ---------------------------------------------------------------------------------------------------------
# Enclosures and devices: (ref, type, location, qty, description). Location 1..9 = DIN row, D = door.
# ---------------------------------------------------------------------------------------------------------
ENCL = {
    "CAB": dict(tag="A20", name="Ride control cabinet", minSize="FLOOR_2000x1200", devices=[
        ("Q1", "DISC_3P_63A", "1", "", "Main disconnect 480 VAC 3-ph 63 A"),
        ("F1", "CB_3P_32A", "1", "", "KR C5 robot controller feed 32 A"),
        ("KM1", "CONT_40A_24VDC", "1", "", "Safety contactor 1 - KR C5 mains (STOP 0)"),
        ("KM2", "CONT_40A_24VDC", "1", "", "Safety contactor 2 - KR C5 mains (STOP 0)"),
        ("F2", "CB_3P_10A", "1", "", "G1 power supply primary 10 A"),
        ("G1", "PSU_24V_20A", "2", "", "24 VDC power supply 20 A"),
        ("F10", "CB_1P", "2", "", "24 VDC safety PLC and I/O 6 A"),
        ("F11", "CB_1P", "2", "", "24 VDC field safety devices 4 A"),
        ("F12", "CB_1P", "2", "", "24 VDC console, HMI, lights 4 A"),
        ("F13", "CB_1P", "2", "", "24 VDC switch, restraint valves 4 A"),
        ("K10", "SAFETY_RLY", "2", "", "Robot external E-stop output relay (to KR C5 X11)"),
        ("X10", "ETH_SWITCH_8", "2", "", "PROFINET managed switch"),
        ("K1", "FCPU", "3", "", "Safety PLC F-CPU"),
        ("K2", "FDI_16", "3", "", "F-DI 1: E-stops, gate, EDM"),
        ("K3", "FDI_16", "3", "", "F-DI 2: restraints, two-hand dispatch, ride stop, mode"),
        ("K4", "FDQ_8", "3", "", "F-DQ: KM1 / KM2, restraint locks, K10"),
        ("K5", "DIDQ_16", "3", "", "Standard I/O: lights, key, reset"),
        ("X1", "TB_10", "4", "4", "Robot controller power terminals 10 mm2"),
        ("X3", "TB_2_5", "4", "8", "24 VDC distribution terminals"),
        ("X4", "TB_2_5", "5", "64", "Safety field I/O terminals"),
        ("X5", "TB_2_5", "4", "16", "Console standard I/O terminals"),
        ("PE", "TB_PE", "4", "8", "Protective earth terminals"),
        ("H10", "LIGHT_24V", "D", "", "Control power on (white)"),
        ("H11", "LIGHT_24V", "D", "", "Ride fault (red)"),
        ("S20", "PB_NO", "D", "", "Safety reset (blue)"),
    ]),
    "CON": dict(tag="A30", name="Operator console box", minSize="S24x20", devices=[
        ("X31", "TB_2_5", "1", "24", "Console terminals"),
        ("PE31", "TB_PE", "1", "2", "Console earth"),
        ("S0", "ESTOP", "D", "", "Console E-stop"),
        ("S1", "PB_NO", "D", "", "DISPATCH left (green, two-hand)"),
        ("S2", "PB_NO", "D", "", "DISPATCH right (green, two-hand)"),
        ("S3", "PB_NC", "D", "", "RIDE STOP (yellow, STOP 1)"),
        ("S4", "KEY_2POS", "D", "", "Restraint lock / unlock key"),
        ("S5", "KEY_2POS", "D", "", "Mode AUTO / MAINT key"),
        ("S6", "PB_NO", "D", "", "Fault reset (blue)"),
        ("H31", "LIGHT_24V", "D", "", "Ready to dispatch (green)"),
        ("H32", "LIGHT_24V", "D", "", "Ride fault (red)"),
        ("H33", "LIGHT_24V", "D", "", "Restraints locked (white)"),
    ]),
    "ES1": dict(tag="A41", name="Platform E-stop station 1", minSize="S16x12", devices=[
        ("X41", "TB_2_5", "1", "4", "E-stop station 1 terminals"), ("S11", "ESTOP", "D", "", "Platform E-stop 1")]),
    "ES2": dict(tag="A42", name="Platform E-stop station 2", minSize="S16x12", devices=[
        ("X42", "TB_2_5", "1", "4", "E-stop station 2 terminals"), ("S12", "ESTOP", "D", "", "Platform E-stop 2")]),
}
FIELD = [("A10", "KUKA KR C5 robot controller (X1 power, X11 external E-stop)"),
         ("B1", "Fence gate 1 (north, exit) interlock RC-533, guard locking, 2 NC + lock monitor"),
         ("B2", "Fence gate 2 (south, entrance) interlock RC-533, guard locking, 2 NC + lock monitor"),
         ("XR", "Robot base junction box: seat sensors, lock 1 valves, lock 2 pawl solenoids to the dress pack"),
         ("SITE", "Site supply 480 VAC 3-ph 60 Hz, by others"),
         # ---- on the gondola (reached through the KUKA dress pack; not in the floor trench) ----
         ("XG", "Gondola junction box IP67 on the backbone, M12 / DIN-plug distribution to both seat stations"),
         ("B11", "Seat 1 restraint closed, M18 safety inductive, 2 x OSSD (senses lock 1 lever)"),
         ("B12", "Seat 1 lock 2 pawls engaged, M18 safety inductive, 2 x OSSD"),
         ("Y11", "Seat 1 lock 1 valve coil, NC poppet, energize to unlock"),
         ("Y12", "Seat 1 lock 2 pawl release solenoids A + B, energize to release"),
         ("B21", "Seat 2 restraint closed, M18 safety inductive, 2 x OSSD (senses lock 1 lever)"),
         ("B22", "Seat 2 lock 2 pawls engaged, M18 safety inductive, 2 x OSSD"),
         ("Y21", "Seat 2 lock 1 valve coil, NC poppet, energize to unlock"),
         ("Y22", "Seat 2 lock 2 pawl release solenoids A + B, energize to release")]
XR_PINS = [str(i) for i in range(1, 17)]
ONBOARD = {"XG", "B11", "B12", "Y11", "Y12", "B21", "B22", "Y21", "Y22"}
DEV = {}
for k, e in ENCL.items():
    for d in e["devices"]: DEV[d[0]] = (k,) + d
for r, desc in FIELD: DEV[r] = ("FIELD", r, "FIELD", "F", "", desc)
FIELD_PINS["XR"] = XR_PINS
FIELD_PINS["B2"] = list(FIELD_PINS["B1"])
FIELD_PINS["XG"] = list(XR_PINS)
for r in ("B11", "B12", "B21", "B22"): FIELD_PINS[r] = ["1", "2", "3", "4"]          # M12 A: 1 +24 V, 2 OSSD2, 3 0 V, 4 OSSD1
for r in ("Y11", "Y21"): FIELD_PINS[r] = ["1", "2", "PE"]
for r in ("Y12", "Y22"): FIELD_PINS[r] = ["A+", "A-", "B+", "B-"]

# wire styles (NFPA 79): color, stripe, AWG
STY = {"P480": ("Black", "", 10), "P480S": ("Black", "", 14), "PE": ("Green", "Yellow", 10), "PES": ("Green", "Yellow", 14),
       "DC+": ("Blue", "", 18), "DC0": ("White", "Blue", 18), "SAF": ("Orange", "", 18), "PWR24": ("Blue", "", 16), "PWR0": ("White", "Blue", 16)}

W = {k: [] for k in ENCL}       # panel wires per enclosure: (wire, fromRef, fromPin, toRef, toPin, style, signal)
CORES = []                       # field cable cores: (cable, core, fromRef, fromPin, toRef, toPin, style, signal)
CABLES = {}                      # cable -> dict(type, from, to, note, cores=[])
TERM = {}                        # strip -> {n: (signal, inside endpoint, outside endpoint)}
NEXT = {}
_wn = {}

def wid(prefix):
    _wn[prefix] = _wn.get(prefix, 0) + 1
    return f"{prefix}{_wn[prefix]:02d}"

def wire(enc, prefix, fr, fp, tr, tp, sty, sig):
    i = wid(prefix); W[enc].append((i, fr, fp, tr, tp, sty, sig)); return i

def cable(cid, ctype, frm, to, note):
    CABLES[cid] = dict(type=ctype, frm=frm, to=to, note=note, cores=[])

def term(strip):
    NEXT[strip] = NEXT.get(strip, 0) + 1
    return NEXT[strip]

def core(cid, fr, fp, tr, tp, sty, sig):
    n = len(CABLES[cid]["cores"]) + 1
    CABLES[cid]["cores"].append((n, fr, fp, tr, tp, sig))
    CORES.append((cid, n, fr, fp, tr, tp, sty, sig))
    return n

def field_signal(prefix, src, strip, cid, dst, sty, sig, rstrip=None, rprefix=None):
    """src (ref, pin) in CAB -> CAB strip n/nF -> cable cid -> [remote strip nF/n -> remote wire] -> dst (ref, pin)."""
    n = term(strip)
    wa = wire("CAB", prefix, src[0], src[1], strip, str(n), sty, sig) if src else None
    if rstrip:
        enc = DEV[rstrip][0]; m = term(rstrip)
        c = core(cid, strip, f"{n}F", rstrip, f"{m}F", sty, sig)
        wb = wire(enc, rprefix, rstrip, str(m), dst[0], dst[1], sty, sig) if dst else None
        TERM.setdefault(rstrip, {})[m] = (sig, f"{dst[0]}:{dst[1]}" if dst else "", f"{cid}/{c} to {strip}:{n}F")
        far = f"{rstrip}:{m}F"
    else:
        c = core(cid, strip, f"{n}F", dst[0], dst[1], sty, sig)
        far = f"{dst[0]}:{dst[1]}"
    TERM.setdefault(strip, {})[n] = (sig, f"{src[0]}:{src[1]}" if src else "", f"{cid}/{c} to {far}")
    return n

# ------------------------------- 480 VAC power (sheet 2) ------------------------------------------------
cable("W01", "4/C 8 AWG TC-ER", "SITE", "CAB Q1", "Incoming 480 VAC 3-ph 60 Hz, by others; feeder OCPD 50 A max")
for i, (s, p) in enumerate((("L1", "L1"), ("L2", "L2"), ("L3", "L3"))):
    core("W01", "SITE", s, "Q1", p, "P480", f"Incoming {s}")
core("W01", "SITE", "PE", "PE", "1", "PE", "Incoming PE")
for a, b in (("T1", "1"), ("T2", "3"), ("T3", "5")):
    wire("CAB", "1", "Q1", a, "F1", b, "P480", f"480 VAC {a} to F1")
for a, b in (("T1", "1"), ("T2", "3"), ("T3", "5")):
    wire("CAB", "1", "Q1", a, "F2", b, "P480S", f"480 VAC {a} to F2")
for a, b in (("2", "1L1"), ("4", "3L2"), ("6", "5L3")):
    wire("CAB", "1", "F1", a, "KM1", b, "P480", "KR C5 feed via KM1")
for a, b in (("2T1", "1L1"), ("4T2", "3L2"), ("6T3", "5L3")):
    wire("CAB", "1", "KM1", a, "KM2", b, "P480", "KM1 to KM2 (series, redundant)")
cable("W02", "4/C 10 AWG TC-ER (KUKA mains cable)", "CAB X1", "A10 X1", "KR C5 mains 480 VAC, 32 A; disconnected by KM1 + KM2 (STOP 0)")
for i, (a, ph) in enumerate((("2T1", "L1"), ("4T2", "L2"), ("6T3", "L3"))):
    field_signal("1", ("KM2", a), "X1", "W02", ("A10", ph), "P480", f"KR C5 mains {ph}")
field_signal("1", ("PE", "2"), "X1", "W02", ("A10", "PE"), "PE", "KR C5 PE")
for a, b in (("2", "L1"), ("4", "L2"), ("6", "L3")):
    wire("CAB", "1", "F2", a, "G1", b, "P480S", f"G1 primary {b}")
wire("CAB", "PE", "G1", "PE", "PE", "3", "PES", "G1 PE")
wire("CAB", "PE", "X10", "PE", "PE", "4", "PES", "Switch PE")
wire("CAB", "PE", "K1", "PE", "PE", "5", "PES", "F-CPU PE")

# ------------------------------- 24 VDC distribution (sheet 3) ------------------------------------------
wire("CAB", "2", "G1", "V+1", "F10", "1", "PWR24", "+24 VDC to F10")
wire("CAB", "2", "G1", "V+2", "F11", "1", "PWR24", "+24 VDC to F11")
wire("CAB", "2", "G1", "V+3", "F12", "1", "PWR24", "+24 VDC to F12")
wire("CAB", "2", "F12", "1", "F13", "1", "PWR24", "+24 VDC to F13")
wire("CAB", "2", "G1", "0V1", "X3", "5", "PWR0", "0 VDC bus")
wire("CAB", "2", "X3", "5", "X3", "6", "PWR0", "0 VDC bridge")
wire("CAB", "2", "X3", "6", "X3", "7", "PWR0", "0 VDC bridge")
wire("CAB", "2", "X3", "7", "X3", "8", "PWR0", "0 VDC bridge")
wire("CAB", "2", "F10", "2", "K1", "L+", "DC+", "+24 V F-CPU")
wire("CAB", "2", "K1", "L+", "K2", "L+", "DC+", "+24 V F-DI 1")
wire("CAB", "2", "K2", "L+", "K3", "L+", "DC+", "+24 V F-DI 2")
wire("CAB", "2", "K3", "L+", "K4", "L+", "DC+", "+24 V F-DQ")
wire("CAB", "2", "K4", "L+", "K5", "L+", "DC+", "+24 V standard I/O")
wire("CAB", "2", "X3", "5", "K1", "M", "DC0", "0 V F-CPU")
wire("CAB", "2", "K1", "M", "K2", "M", "DC0", "0 V F-DI 1")
wire("CAB", "2", "K2", "M", "K3", "M", "DC0", "0 V F-DI 2")
wire("CAB", "2", "K3", "M", "K4", "M", "DC0", "0 V F-DQ")
wire("CAB", "2", "K4", "M", "K5", "M", "DC0", "0 V standard I/O")
wire("CAB", "2", "K4", "M", "K4", "M1", "DC0", "0 V F-DQ group 1")
wire("CAB", "2", "K4", "M1", "K4", "M2", "DC0", "0 V F-DQ group 2")
wire("CAB", "2", "F11", "2", "X3", "1", "DC+", "+24 V field safety bus")
wire("CAB", "2", "F12", "2", "X3", "2", "DC+", "+24 V console bus")
wire("CAB", "2", "F13", "2", "X3", "3", "DC+", "+24 V switch / valves bus")
wire("CAB", "2", "X3", "3", "X10", "L+", "DC+", "+24 V switch")
wire("CAB", "2", "X3", "6", "X10", "M", "DC0", "0 V switch")
wire("CAB", "2", "X3", "1", "K10", "A1", "DC+", "+24 V K10 supply")
wire("CAB", "2", "X3", "7", "K10", "A2", "DC0", "0 V K10")
wire("CAB", "2", "X3", "2", "H10", "X1", "DC+", "Control power on light")
wire("CAB", "2", "H10", "X2", "H11", "X2", "DC0", "0 V door lights")
wire("CAB", "2", "X3", "8", "H10", "X2", "DC0", "0 V door lights")
wire("CAB", "2", "X3", "2", "S20", "13", "DC+", "+24 V reset PB")
wire("CAB", "2", "G1", "13", "X3", "4", "DC+", "DC OK contact common")

# ------------------------------- Safety inputs K2 (sheet 5) ---------------------------------------------
cable("W05", "1 x 25/C 18 AWG TC-ER, overall shield", "CAB X4/X5", "CON X31", "Operator console: E-stop, two-hand, ride stop, keys, reset, lights, 24 V")
cable("W06", "4/C 18 AWG TC-ER", "CAB X4", "ES1 X41", "Platform E-stop station 1, dual channel")
cable("W07", "4/C 18 AWG TC-ER", "CAB X4", "ES2 X42", "Platform E-stop station 2, dual channel")
cable("W08", "8/C 18 AWG TC-ER", "CAB X4", "B1", "Fence gate 1 interlock: 2 NC, lock monitor, lock solenoid")
cable("W13", "8/C 18 AWG TC-ER", "CAB X4", "B2", "Fence gate 2 interlock: 2 NC, lock monitor, lock solenoid")
cable("W09", "16/C 18 AWG TC-ER", "CAB X4", "XR", "Robot base JB: seats 1-2 restraint-closed + pawl sensors (OSSD), lock 1 valves, lock 2 pawl solenoids, 24 V")
cable("W03", "4/C 18 AWG TC-ER", "CAB X4", "A10 X11", "KR C5 external E-stop, dual channel (K10 contacts) - hardwired backup to PROFIsafe")
cable("W10", "PROFINET Cat 6A, PUR, green", "CAB X10", "A10 X66", "PROFINET / PROFIsafe to KR C5")
cable("W11", "PROFINET Cat 6A, PUR, green", "CAB X10", "CON A31", "PROFINET to HMI")

def dual(prefix, mod, va, vb, da, db, cid, rstrip, dev, a_pins, b_pins, sig, rprefix):
    """Dual-channel NC contact: VSa -> dev a_pins[0], a_pins[1] -> DIa; same for channel B."""
    field_signal(prefix, (mod, va), "X4", cid, (dev, a_pins[0]), "SAF", f"{sig} ch A out", rstrip, rprefix)
    field_signal(prefix, (mod, da), "X4", cid, (dev, a_pins[1]), "SAF", f"{sig} ch A return", rstrip, rprefix)
    field_signal(prefix, (mod, vb), "X4", cid, (dev, b_pins[0]), "SAF", f"{sig} ch B out", rstrip, rprefix)
    field_signal(prefix, (mod, db), "X4", cid, (dev, b_pins[1]), "SAF", f"{sig} ch B return", rstrip, rprefix)

dual("3", "K2", "VS1", "VS2", "DI0", "DI1", "W05", "X31", "S0", ("11", "12"), ("21", "22"), "Console E-stop S0", "6")
dual("3", "K2", "VS1", "VS2", "DI2", "DI3", "W06", "X41", "S11", ("11", "12"), ("21", "22"), "Platform E-stop S11", "7")
dual("3", "K2", "VS1", "VS2", "DI4", "DI5", "W07", "X42", "S12", ("11", "12"), ("21", "22"), "Platform E-stop S12", "7")
dual("3", "K2", "VS1", "VS2", "DI6", "DI7", "W08", None, "B1", ("11", "12"), ("21", "22"), "Gate interlock B1", None)
field_signal("3", ("K2", "VS3"), "X4", "W08", ("B1", "13"), "SAF", "Gate lock monitor out")
field_signal("3", ("K2", "DI8"), "X4", "W08", ("B1", "14"), "SAF", "Gate lock monitor return")
field_signal("3", ("K4", "DQ5"), "X4", "W08", ("B1", "A1"), "SAF", "Gate lock solenoid +")
field_signal("3", ("X3", "7"), "X4", "W08", ("B1", "A2"), "DC0", "Gate lock solenoid 0 V")
dual("3", "K2", "VS1", "VS2", "DI12", "DI13", "W13", None, "B2", ("11", "12"), ("21", "22"), "Gate interlock B2", None)
field_signal("3", ("K2", "VS3"), "X4", "W13", ("B2", "13"), "SAF", "Gate 2 lock monitor out")
field_signal("3", ("K2", "DI14"), "X4", "W13", ("B2", "14"), "SAF", "Gate 2 lock monitor return")
field_signal("3", ("K4", "DQ5"), "X4", "W13", ("B2", "A1"), "SAF", "Gate 2 lock solenoid + (parallel with gate 1, released together at safe standstill)")
field_signal("3", ("X3", "7"), "X4", "W13", ("B2", "A2"), "DC0", "Gate 2 lock solenoid 0 V")
# EDM: KM1 / KM2 mirror NC contacts in series to DI9 / DI10
wire("CAB", "3", "K2", "VS3", "KM1", "21", "SAF", "EDM KM1 out")
wire("CAB", "3", "KM1", "22", "K2", "DI9", "SAF", "EDM KM1 return")
wire("CAB", "3", "K2", "VS4", "KM2", "21", "SAF", "EDM KM2 out")
wire("CAB", "3", "KM2", "22", "K2", "DI10", "SAF", "EDM KM2 return")
wire("CAB", "3", "K10", "23", "K10", "S33", "SAF", "K10 feedback loop")
wire("CAB", "3", "K10", "24", "K2", "DI11", "SAF", "K10 status")
wire("CAB", "3", "S20", "14", "K5", "DI1", "DC+", "Safety reset (cabinet door)")

# ------------------------------- Safety inputs K3 (sheet 6) ---------------------------------------------
# seat sensors are OSSD safety sensors (self-testing): supply from the field safety bus, OSSD1 / OSSD2 into F-DI
XRMAP = {}
for seat in (1, 2):
    b = 6 * (seat - 1)
    XRMAP[seat] = dict(c1=b + 1, c2=b + 2, p1=b + 3, p2=b + 4, valve=b + 5, pawls=b + 6)
    field_signal("4", ("K3", f"DI{2 * (seat - 1)}"), "X4", "W09", ("XR", str(b + 1)), "SAF", f"B{seat}1 restraint closed OSSD1 (seat {seat})")
    field_signal("4", ("K3", f"DI{2 * (seat - 1) + 1}"), "X4", "W09", ("XR", str(b + 2)), "SAF", f"B{seat}1 restraint closed OSSD2 (seat {seat})")
    field_signal("4", ("K3", f"DI{8 + 2 * (seat - 1)}"), "X4", "W09", ("XR", str(b + 3)), "SAF", f"B{seat}2 lock 2 pawls engaged OSSD1 (seat {seat})")
    field_signal("4", ("K3", f"DI{9 + 2 * (seat - 1)}"), "X4", "W09", ("XR", str(b + 4)), "SAF", f"B{seat}2 lock 2 pawls engaged OSSD2 (seat {seat})")
field_signal("4", ("K3", "VS3"), "X4", "W05", ("S1", "13"), "SAF", "Two-hand left out", "X31", "6")
field_signal("4", ("K3", "DI4"), "X4", "W05", ("S1", "14"), "SAF", "Two-hand left (DISPATCH S1)", "X31", "6")
field_signal("4", ("K3", "VS4"), "X4", "W05", ("S2", "13"), "SAF", "Two-hand right out", "X31", "6")
field_signal("4", ("K3", "DI5"), "X4", "W05", ("S2", "14"), "SAF", "Two-hand right (DISPATCH S2)", "X31", "6")
field_signal("4", ("K3", "VS3"), "X4", "W05", ("S3", "11"), "SAF", "Ride stop out", "X31", "6")
field_signal("4", ("K3", "DI6"), "X4", "W05", ("S3", "12"), "SAF", "Ride stop S3 (NC, STOP 1)", "X31", "6")
field_signal("4", ("K3", "VS4"), "X4", "W05", ("S5", "13"), "SAF", "Mode key out", "X31", "6")
field_signal("4", ("K3", "DI7"), "X4", "W05", ("S5", "14"), "SAF", "Mode key S5 MAINT", "X31", "6")

# ------------------------------- Safety outputs K4 (sheet 7) --------------------------------------------
wire("CAB", "4", "K4", "DQ0", "KM1", "A1", "SAF", "KM1 coil (F-DQ0)")
wire("CAB", "4", "KM1", "A2", "K4", "M1", "DC0", "KM1 coil 0 V")
wire("CAB", "4", "K4", "DQ1", "KM2", "A1", "SAF", "KM2 coil (F-DQ1)")
wire("CAB", "4", "KM2", "A2", "K4", "M2", "DC0", "KM2 coil 0 V")
# lock 1 valves and lock 2 pawl solenoids on separate F-DQ channels (diverse locks, separate release paths)
field_signal("4", ("K4", "DQ2"), "X4", "W09", ("XR", "5"), "SAF", "Y11 lock 1 valve seat 1 (energize to unlock)")
field_signal("4", ("K4", "DQ6"), "X4", "W09", ("XR", "6"), "SAF", "Y12 lock 2 pawl solenoids seat 1 (energize to release)")
field_signal("4", ("K4", "DQ3"), "X4", "W09", ("XR", "11"), "SAF", "Y21 lock 1 valve seat 2 (energize to unlock)")
field_signal("4", ("K4", "DQ7"), "X4", "W09", ("XR", "12"), "SAF", "Y22 lock 2 pawl solenoids seat 2 (energize to release)")
field_signal("4", ("X3", "1"), "X4", "W09", ("XR", "13"), "DC+", "Seat sensors +24 V (field safety bus)")
field_signal("4", ("X3", "7"), "X4", "W09", ("XR", "14"), "DC0", "Seat sensors / coils 0 V")
# ---- on the gondola: robot dress pack XR -> XG, then one cable per device (M12 for sensors, DIN plug / 4-core for coils) ----
cable("W12", "Dress pack 16 x 0.5 mm2 PUR, torsion rated (KUKA A1-A6 energy supply)", "XR", "XG", "XR at the robot base to XG on the gondola backbone, through A1-A6")
for i in range(1, 15):
    core("W12", "XR", str(i), "XG", str(i), "SAF" if i < 13 else ("DC+" if i == 13 else "DC0"), f"Dress pack core {i}")
for seat in (1, 2):
    m = XRMAP[seat]
    for dev, a, b, what in ((f"B{seat}1", m["c1"], m["c2"], "restraint closed"), (f"B{seat}2", m["p1"], m["p2"], "pawls engaged")):
        cid = f"W{seat + 3}{1 if dev.endswith('1') else 2}"
        cable(cid, "M12 A 4-pin PUR 0.34 mm2, drag-chain rated", "XG", dev, f"Seat {seat} {what} sensor {dev}")
        core(cid, "XG", "13", dev, "1", "DC+", f"{dev} +24 V")
        core(cid, "XG", str(b), dev, "2", "SAF", f"{dev} OSSD2")
        core(cid, "XG", "14", dev, "3", "DC0", f"{dev} 0 V")
        core(cid, "XG", str(a), dev, "4", "SAF", f"{dev} OSSD1")
    cid = f"W{seat + 3}3"
    cable(cid, "3 x 0.75 mm2 PUR with EN 175301-803 A plug", "XG", f"Y{seat}1", f"Seat {seat} lock 1 valve coil")
    core(cid, "XG", str(m["valve"]), f"Y{seat}1", "1", "SAF", f"Y{seat}1 +")
    core(cid, "XG", "14", f"Y{seat}1", "2", "DC0", f"Y{seat}1 0 V")
    cid = f"W{seat + 3}4"
    cable(cid, "4 x 0.75 mm2 PUR", "XG", f"Y{seat}2", f"Seat {seat} lock 2 pawl solenoids A + B (parallel)")
    core(cid, "XG", str(m["pawls"]), f"Y{seat}2", "A+", "SAF", f"Y{seat}2 pawl A +")
    core(cid, "XG", "14", f"Y{seat}2", "A-", "DC0", f"Y{seat}2 pawl A 0 V")
    core(cid, "XG", str(m["pawls"]), f"Y{seat}2", "B+", "SAF", f"Y{seat}2 pawl B +")
    core(cid, "XG", "14", f"Y{seat}2", "B-", "DC0", f"Y{seat}2 pawl B 0 V")
for cid in ("W12", "W41", "W42", "W43", "W44", "W51", "W52", "W53", "W54"):
    CABLES[cid]["onboard"] = True
wire("CAB", "4", "K4", "DQ4", "K10", "S11", "SAF", "K10 drive ch A (F-DQ4)")
wire("CAB", "4", "K4", "DQ4", "K10", "S21", "SAF", "K10 drive ch B (F-DQ4)")
wire("CAB", "4", "K10", "S12", "K10", "S22", "SAF", "K10 input bridge")
wire("CAB", "4", "K10", "S34", "X3", "1", "SAF", "K10 auto start")
field_signal("4", ("K10", "13"), "X4", "W03", ("A10", "X11.1"), "SAF", "KR C5 external E-stop ch A")
field_signal("4", ("K10", "14"), "X4", "W03", ("A10", "X11.2"), "SAF", "KR C5 external E-stop ch A return")
field_signal("4", ("X3", "4"), "X4", "W03", ("A10", "X11.3"), "SAF", "KR C5 external E-stop ch B")
field_signal("4", ("G1", "14"), "X4", "W03", ("A10", "X11.4"), "SAF", "KR C5 external E-stop ch B return (via DC OK)")

# ------------------------------- Standard I/O K5 (sheet 8) ----------------------------------------------
field_signal("5", ("X3", "2"), "X5", "W05", ("S4", "13"), "DC+", "+24 V console operators", "X31", "6")
field_signal("5", ("K5", "DI0"), "X5", "W05", ("S4", "14"), "DC+", "Restraint unlock key S4", "X31", "6")
field_signal("5", ("K5", "DI2"), "X5", "W05", ("S6", "14"), "DC+", "Fault reset S6", "X31", "6")
field_signal("5", ("K5", "DQ0"), "X5", "W05", ("H31", "X1"), "DC+", "Ready to dispatch H31", "X31", "6")
field_signal("5", ("K5", "DQ1"), "X5", "W05", ("H32", "X1"), "DC+", "Ride fault H32", "X31", "6")
field_signal("5", ("K5", "DQ2"), "X5", "W05", ("H33", "X1"), "DC+", "Restraints locked H33", "X31", "6")
field_signal("5", ("X3", "8"), "X5", "W05", ("H31", "X2"), "DC0", "0 V console lights", "X31", "6")
wire("CAB", "5", "K5", "DQ1", "H11", "X1", "DC+", "Ride fault light (cabinet door)")
wire("CON", "6", "S4", "13", "S6", "13", "DC+", "+24 V jumper S4 to S6")
wire("CON", "6", "H31", "X2", "H32", "X2", "DC0", "0 V jumper H31 to H32")
wire("CON", "6", "H32", "X2", "H33", "X2", "DC0", "0 V jumper H32 to H33")
wire("CON", "6", "X31", str(NEXT["X31"]), "PE31", "1", "PES", "spare core to PE (shield drain)")
# station enclosures earth
for enc, strip in (("ES1", "X41"), ("ES2", "X42")):
    pass

# terminal counts must fit the strips declared above
for e in ENCL.values():
    for d in e["devices"]:
        if d[1] in ("TB_2_5", "TB_10") and NEXT.get(d[0], 0) > int(d[3]):
            raise SystemExit(f"terminal strip {d[0]} needs {NEXT[d[0]]} positions, has {d[3]}")

# ---------------------------------------------------------------------------------------------------------
def validate():
    errs, seen = [], set()
    for enc, ws in W.items():
        for i, fr, fp, tr, tp, sty, sig in ws:
            if i in seen: errs.append(f"duplicate wire {i}")
            seen.add(i)
            for r, p in ((fr, fp), (tr, tp)):
                if r not in DEV: errs.append(f"{i}: unknown ref {r}"); continue
                if DEV[r][0] != enc: errs.append(f"{i}: {r} is not in {enc}")
                t, qty = DEV[r][2], int(DEV[r][4] or 0)
                if p not in pins_of(t, qty): errs.append(f"{i}: {r} has no pin {p}")
    for cid, n, fr, fp, tr, tp, sty, sig in CORES:
        for r, p in ((fr, fp), (tr, tp)):
            t = DEV[r][2]
            ok = p in FIELD_PINS[r] if t == "FIELD" else p in pins_of(t, int(DEV[r][4] or 0))
            if not ok: errs.append(f"{cid}/{n}: {r} has no pin {p}")
    return errs

def write_csvs():
    os.makedirs(OUT, exist_ok=True)
    for enc, e in ENCL.items():
        with open(f"{OUT}/RC_{enc}_devices.csv", "w", newline="") as f:
            c = csv.writer(f, lineterminator="\n"); c.writerow(["Ref", "Type", "Location", "Qty", "Description"])
            for d in e["devices"]: c.writerow(d)
        with open(f"{OUT}/RC_{enc}_from_to.csv", "w", newline="") as f:
            c = csv.writer(f, lineterminator="\n"); c.writerow(["Wire", "From Ref", "From Pin", "To Ref", "To Pin", "Color", "Gauge", "Stripe", "Signal"])
            for i, fr, fp, tr, tp, sty, sig in W[enc]:
                col, st, g = STY[sty]; c.writerow([i, fr, fp, tr, tp, col, g, st, sig])
        with open(f"{OUT}/RC_{enc}_cables.csv", "w", newline="") as f:
            c = csv.writer(f, lineterminator="\n"); c.writerow(["Cable", "Panel end", "Field end", "Type", "Note"])
            for cid, cb in CABLES.items():
                ends = {DEV[x[1]][0] for x in cb["cores"]} | {DEV[x[3]][0] for x in cb["cores"]}
                if enc in ends:
                    mine = [x for x in cb["cores"] if DEV[x[1]][0] == enc or DEV[x[3]][0] == enc]
                    pe = ", ".join(f"{x[1]}:{x[2]}" if DEV[x[1]][0] == enc else f"{x[3]}:{x[4]}" for x in mine[:6])
                    c.writerow([cid, pe, cb["to"] if enc == "CAB" else cb["frm"], cb["type"], cb["note"]])
    # public wire routing wire data: every panel wire + every cable core (CSV-safe pins: 11F -> 11_F)
    safe = lambda p: p[:-1] + "_F" if p.endswith("F") and p[:-1].isdigit() else p
    with open(f"{OUT}/RC_wire_data.csv", "w", newline="") as f:
        c = csv.writer(f, lineterminator="\n")
        c.writerow(["Wire ID", "From Ref", "From Pin", "To Ref", "To Pin", "Diameter", "Area", "Gauge", "Insulation", "Bend Radius", "Color"])
        AREA = {8: 8.37, 10: 5.26, 14: 2.08, 16: 1.31, 18: 0.82}
        for enc, ws in W.items():
            for i, fr, fp, tr, tp, sty, sig in ws:
                col, st, g = STY[sty]; c.writerow([f"{enc}-{i}", fr, safe(fp), tr, safe(tp), "", AREA[g], g, 0.8, 8, col])
        for cid, n, fr, fp, tr, tp, sty, sig in CORES:
            if CABLES[cid].get("onboard"): continue
            col, st, g = STY[sty]; g = 8 if cid == "W01" else (10 if cid == "W02" else 18)
            c.writerow([f"{cid}-{n}", fr, safe(fp), tr, safe(tp), "", AREA[g], g, 0.8, 8, col])
    json.dump(dict(LIB=LIB), open(f"{OUT}/lib_additions.json", "w"), indent=1)

if __name__ == "__main__":
    e = validate()
    print("errors:", e or "none")
    print({k: len(v) for k, v in W.items()}, "cores:", len(CORES), "cables:", len(CABLES))
    print("terminals:", NEXT)
    write_csvs()
