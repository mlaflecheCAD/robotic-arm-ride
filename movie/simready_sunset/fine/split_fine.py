"""Fine-tessellation visuals for the sunset movie (same RC-SIM bodies, finer facets than the Publisher export).
Reads rcsim_fine.gltf (Onshape glTF of RC-SIM Rigid Bodies, angle 4 deg / chord 0.8 mm) -> link_<n>.npz with connected components labeled."""
import json, base64, numpy as np, sys
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
g = json.load(open("rcsim_fine.gltf")); buf = base64.b64decode(g["buffers"][0]["uri"].split(",", 1)[1])
def acc(i):
    a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]; o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]; n = {"SCALAR": 1, "VEC3": 3}[a["type"]]
    x = np.frombuffer(buf, dt, a["count"] * n, o); return x.reshape(-1, n) if n > 1 else x
NAMES = ["BASE", "L1", "L2", "L3", "L4", "L5", "L6"]
for k, n in enumerate(g["nodes"]):
    p = g["meshes"][n["mesh"]]["primitives"][0]
    V = acc(p["attributes"]["POSITION"]).astype(np.float64); N = acc(p["attributes"]["NORMAL"]).astype(np.float32); F = acc(p["indices"]).astype(np.int64).reshape(-1, 3)
    _, w = np.unique(np.round(V, 5), axis=0, return_inverse=True); w = w.ravel()     # weld seams for connectivity only
    e = np.concatenate([w[F[:, [0, 1]]], w[F[:, [1, 2]]]]); m = w.max() + 1
    nc, lab = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(m, m)), directed=False)
    comp = lab[w]                                   # per vertex
    np.savez(f"link_{NAMES[k]}.npz", V=V.astype(np.float32), N=N, F=F.astype(np.int32), comp=comp.astype(np.int32))
    print(NAMES[k], "verts", len(V), "tris", len(F), "components", nc, flush=True)
