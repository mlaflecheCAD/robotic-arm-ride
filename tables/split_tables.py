"""Move every defineTable out of the geometry Feature Studios into light table studios (table.fs + a few std modules)
so the Part Studios no longer pay for geometry.fs when a custom table refreshes. Re-runnable: sources without tables are left alone."""
import re, sys
HDR = '''FeatureScript 3083;
import(path : "onshape/std/table.fs", version : "3083.0");
import(path : "onshape/std/context.fs", version : "3083.0");
import(path : "onshape/std/containers.fs", version : "3083.0");
import(path : "onshape/std/math.fs", version : "3083.0");
import(path : "onshape/std/string.fs", version : "3083.0");

/* %s - custom tables only (split from "%s" so the table does not import geometry.fs).
 * Reads the variables the features publish; add it in the Part Studio from Custom tables. */
'''
def cut(src):
    out, tabs = src, []
    while True:
        i = out.find('annotation { "Table Type Name"')
        if i < 0: break
        j = out.index('\n    });\n', i) + len('\n    });\n')
        tabs.append(out[i:j]); out = out[:i] + out[j:]
    return out, tabs
def func(src, name):
    m = re.search(r'\n(/\*\*[^\n]*\*/\n)?function ' + name + r'\(.*?\n\}\n', src, re.S)
    return m.group(0) if m else None
JOBS = [  # (feature source file, table studio file, studio label, helper functions to copy, remove helper from source?)
    ("fs/arm_ride.fs", "tables/arm_ride_tables.fs", "6-Axis Robotic Arm Ride Features Tables", ["rcReportTable"], True),
    ("fs2/10_kuka.fs", "tables/fabricated_tables.fs", "6-Axis Robotic Arm Ride Purchased & Fabricated Tables", ["krF"], False),
    ("fs2/20_gondola.fs", "tables/fabricated_tables.fs", None, [], False),
    ("fs2/30_pedestal.fs", "tables/fabricated_tables.fs", None, [], False),
    ("fs2/60_fence.fs", "tables/fence_tables.fs", "RC-500 Safety Fence Tables", ["fnF"], False),
    ("fs2/70_seat_station.fs", "tables/seat_tables.fs", "RC-330 Seat Station Tables", ["ssF"], False)]
outs = {}
for src_path, tab_path, label, helpers, drop in JOBS:
    src = open(src_path).read()
    rest, tabs = cut(src)
    if tab_path not in outs:
        outs[tab_path] = HDR % (label, src_path)
    for h in helpers:
        f = func(src, h)
        if f is None: sys.exit(f"helper {h} not found in {src_path}")
        outs[tab_path] += f
        if drop: rest = rest.replace(f, "\n")
    outs[tab_path] += "\n" + "\n".join(tabs)
    open(src_path, "w").write(rest)
    print(src_path, len(tabs), "tables moved")
for p, t in outs.items():
    open(p, "w").write(t); print(p, len(t))
