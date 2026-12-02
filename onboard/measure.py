from oh import *
S = """function(context is Context, queries is map){
  var out = [];
  for (var b in evaluateQuery(context, qBodyType(qEverything(EntityType.BODY), BodyType.SOLID)))
  {
    var bb = evBox3d(context, {"topology": b, "tight": false});
    out = append(out, [getProperty(context, {"entity": b, "propertyType": PropertyType.NAME}),
        bb.minCorner[0]/meter, bb.minCorner[1]/meter, bb.minCorner[2]/meter, bb.maxCorner[0]/meter, bb.maxCorner[1]/meter, bb.maxCorner[2]/meter]);
  }
  return out;
}"""
import json
res = {}
for k, eid in [("kuka", "38180a2a9e5facb899a116fb"), ("gondola", "d2d27423110b288a95d8be42"), ("seat", "d40fb1e26bf56e48139a5622"), ("pedestal", "cb9421b9b04f621bc00e9d9b")]:
    j = fs_eval(eid, S)
    res[k] = unpack(j.get("result"))
    print(k, len(res[k] or []), j.get("notices", [])[:1] if not res[k] else "")
json.dump(res, open("measure.json", "w"), indent=0)
