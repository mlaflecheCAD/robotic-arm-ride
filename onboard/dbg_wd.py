from oh import *
import csv, json, sys
rows = list(csv.reader(open(sys.argv[1] if len(sys.argv) > 1 else "artifact_bridge.csv")))
def cell(x):
    try: return str(float(x)) if x.strip() else '""'
    except: return json.dumps(x)
arr = "[" + ",".join("[" + ",".join(cell(c) for c in r) + "]" for r in rows) + "]"
d = ids()
ns = "d3599036701247d65f0106997::vc3ac3d436ce90657d2519d7c::e3493d7f9f7db22bc9937d346::md7eb3f332f4c2830b76ffbaf"
s = f'''function(context is Context, queries is map) {{
  var defn = {{ "version" : 220, "fromToData" : {{ "csvData" : {arr} }} as TableData, "mc" : true, "global" : true,
     "units" : {ns}::WireUnits.millimeter, "precision" : 5 * millimeter, "factor" : 3, "measureType" : {ns}::MeasureType.Connector,
     "splice" : "SP", "quality" : {ns}::Tessellation.Q1, "workspaceUnits" : 1 * millimeter }};
  {ns}::wireData(context, makeId("dbg"), defn);
  return [getFeatureError(context, makeId("dbg")), getFeatureWarning(context, makeId("dbg")), getFeatureInfo(context, makeId("dbg"))];
}}'''
j = post(f"/partstudios/d/{DID}/w/{W()}/e/{d['ps']}/featurescript", json={"script": s, "queries": {}}).json()
print(json.dumps(unpack(j.get("result")))[:1500]); print([n.get("message") for n in j.get("notices", [])][:10]); print(j.get("console","")[-1500:])
