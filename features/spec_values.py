RIDE = {
 "app": "RIDE", "mount": "PEDESTAL", "axes": 6, "useRecommended": True,
 "riders": "TWO", "restraint": "OTS", "inversions": True, "gPeak": 2.0, "gPeakDur": 1.0,
 "gSustained": 1.5, "gLift": 1.0, "liftHold": 2.0, "gLateral": 1.0, "jointSpeed": 60, "rideDuration": 120,
 "riderMass": 136.078, "eeMass": 200, "eeCgZ": "0.6 m", "eeCgX": "0 m",
 "toolAccel": 0.5, "payloadMass": 10, "payCgZ": "0.1 m", "payCgX": "0 m",
 "reach": "2.83 m", "j2Height": "2.05 m", "trackLength": "8 m",
 "dynFactor": 1.2, "sfTorque": 1.33, "studyMode": False,
 "promptSummary": "Spec-in feature for a robotic-arm amusement ride (6-axis KUKA robotic arm ride): use-case questions drive payload, reach, joint torques, speeds, ranges and ASTM F2291 checks; publishes spec_* variables.",
 "promptV1": "Build 4 FS features (spec, 6-axis arm, ride seat EE, mount joint); F1 asks application, riders, restraint, g-loads, joint speed, duration, payload, reach, axes, mounting; summary table with pass/fail; gates block generation.",
}
PALLET = dict(RIDE, app="PALLETIZING", mount="TRACK")
