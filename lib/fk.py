"""KUKA KR 600 R2830 F forward kinematics in the ride frame (meters; pedestal top z = 1.2). Mate angle = KUKA angle - mastering.
Axes in the mastering pose (as built by kukaRobotLinks): J1 +Z @ (0,0,.55), J2 +Y @ (.5,0,1.045), J3 +Y @ (.5,0,2.345), J4 +X @ z 2.29,
J5 +Y @ (1.525,0,2.29), J6 +X; flange (1.815, 0, 2.29). SIGN[k] = direction of a positive mate angle about that axis (verified on the assembly)."""
import numpy as np
H = 1.2
AX = [((0, 0, 0.55), (0, 0, 1)), ((0.5, 0, 1.045), (0, 1, 0)), ((0.5, 0, 2.345), (0, 1, 0)), ((0.75, 0, 2.29), (1, 0, 0)), ((1.525, 0, 2.29), (0, 1, 0)), ((1.70, 0, 2.29), (1, 0, 0))]
MASTER = [0, -90, 90, 0, 0, 0]
SIGN = [-1, -1, -1, -1, -1, 1]   # verified 2026-10-08: positive mate = this x right-hand rotation about AX
# KUKA convention used here: An positive = right-hand rotation about the drawn axis -> KUKA = MASTER + SIGN * mate
def rot(axis, ang):
    a = np.asarray(axis, float); a /= np.linalg.norm(a); c, s = np.cos(ang), np.sin(ang)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + s * K + (1 - c) * K @ K
def fk(mate_deg, sign=None):
    """Returns (flange origin, flange axis (out of robot), gondola up) in the ride frame."""
    sign = sign or SIGN
    R, t = np.eye(3), np.zeros(3)
    for k in range(6):
        p = np.array(AX[k][0], float) + [0, 0, H]
        Rk = rot(AX[k][1], np.radians(sign[k] * mate_deg[k]))
        # T_total = T_total * (translate(p) R translate(-p)) with everything in the base frame of the mastering pose
        R, t = R @ Rk, R @ (p - Rk @ p) + t
    f = R @ np.array([1.815, 0, 2.29 + H]) + t
    return f, R @ np.array([1, 0, 0]), R @ np.array([0, 0, 1])
def mate_from_kuka(a): return [SIGN[k] * (a[k] - MASTER[k]) for k in range(6)]
def fk_kuka(a): return fk(mate_from_kuka(a))
KUKA_LIM = [(-185, 185), (-130, 20), (-100, 144), (-350, 350), (-120, 120), (-350, 350)]
def mate_limits():
    out = []
    for k, (lo, hi) in enumerate(KUKA_LIM):
        a, b = SIGN[k] * (lo - MASTER[k]), SIGN[k] * (hi - MASTER[k]); out.append((min(a, b), max(a, b)))
    return out
