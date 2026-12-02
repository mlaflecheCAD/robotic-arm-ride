"""Static g-force chart of the ride cycle (both dummies) -> '6-Axis Robotic Arm Ride dummy g-forces.png'."""
import os as _os, sys as _sys
ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))  # repo root
_sys.path[:0] = [_os.path.join(ROOT, d) for d in ("lib", "features", "assemblies")]
import json, numpy as np, matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
R = f"{ROOT}/movie/"; J = json.load(open(R + "traj.json")); t = np.array(J["t"])
fig, ax = plt.subplots(4, 1, figsize=(12, 9.5), sharex=True)
for s, ls in (("1", "-"), ("2", "--")):
    S = J["seats"][s]
    for a, k, c in zip(ax, ["Gz", "Gx", "Gy"], ["#e0a800", "#2a8fd6", "#3aa655"]): a.plot(t, S[k], ls, color=c, label=f"dummy {s}")
    ax[3].plot(t, S["g"], ls, color="#c0392b", label=f"dummy {s}")
for a, lab in zip(ax, ["Gz vertical (g)\neyeballs down +", "Gx fore-aft (g)\neyeballs in +", "Gy lateral (g)\nright +", "|g| resultant"]):
    a.set_ylabel(lab); a.grid(alpha=.3); a.axhline(0, color="k", lw=.6)
    for te, nm in J["events"]: a.axvline(te, color="grey", lw=.5, alpha=.5)
for te, nm in J["events"]: ax[0].text(te + .25, 1.35, nm, fontsize=7, rotation=90, va="top")
ax[3].axhline(1.7, color="r", ls=":", lw=1); ax[3].text(0.5, 1.73, "nOp 1.7 g operating limit (spec)", fontsize=8, color="r")
ax[0].set_ylim(-1.4, 1.4); ax[3].set_ylim(0, 1.95); ax[3].set_xlabel("time (s)"); ax[0].legend(loc="lower left", fontsize=8)
fig.suptitle("6-Axis Robotic Arm Ride cycle - test dummy g-forces at the chest (from KUKA kinematics along the programmed path)\n"
             "peak resultant 1.07 g  |  inverted -1.0 g for 10.5 s  |  KR 600 R2830 F program, 46 s station-to-station")
fig.tight_layout(); fig.savefig(R + "6-Axis Robotic Arm Ride dummy g-forces.png", dpi=130)
