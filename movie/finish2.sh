#!/bin/bash
# Pull the golden-hour sets, composite HUDs, encode the 4 MP4s.
set -e
cd "$(dirname "$0")"
mkdir -p out
for s in golden vertical pov slowmo; do
  mkdir -p frames/$s; rsync -a robotic_arm_ride-isaac2:robotic_arm_ride/movie/frames/$s/ frames/$s/
done
for s in golden vertical pov slowmo; do rm -rf frames/${s}_hud; ../.venv/bin/python hud2.py $s; done
enc() { ffmpeg -y -loglevel error -framerate 30 -i frames/$1_hud/h_%05d.jpg -c:v libx264 -preset slow -crf 19 -pix_fmt yuv420p -movflags +faststart "out/$2"; }
enc golden "Robotic Arm Ride ride cycle - golden hour (Isaac Sim).mp4"
enc vertical "Robotic Arm Ride ride cycle - vertical 9x16 (Isaac Sim).mp4"
enc pov "Robotic Arm Ride rider POV (Isaac Sim).mp4"
enc slowmo "Robotic Arm Ride inversion 4x slow motion (Isaac Sim).mp4"
cp "Robotic Arm Ride ride cycle (Isaac Sim).mp4" "out/Robotic Arm Ride ride cycle - noon (Isaac Sim).mp4"
cp "Robotic Arm Ride dummy g-forces.png" out/
ls -la out
