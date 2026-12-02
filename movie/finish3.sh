#!/bin/bash
# 2026-10-19: re-composite the HUD overlays (new name) onto the EXISTING Isaac frames and re-encode.
# No Isaac re-render: frames/main_*.jpg (noon) and frames/{golden,vertical,pov,slowmo}/ are the raw RTX renders.
set -e
cd "$(dirname "$0")"
mkdir -p out3
PY=../.venv/bin/python
rm -rf frames_hud; $PY hud.py frames frames_hud &
for s in golden vertical pov slowmo; do (rm -rf frames/${s}_hud; $PY hud2.py $s) & done
wait
enc() { ffmpeg -y -loglevel error -framerate 30 -i $1/h_%05d.jpg -c:v libx264 -preset slow -crf $3 -pix_fmt yuv420p -movflags +faststart "out3/$2"; }
enc frames_hud "6-Axis Robotic Arm Ride cycle - noon (Isaac Sim).mp4" 18 &
enc frames/golden_hud "6-Axis Robotic Arm Ride cycle - golden hour (Isaac Sim).mp4" 19 &
enc frames/vertical_hud "6-Axis Robotic Arm Ride cycle - vertical 9x16 (Isaac Sim).mp4" 19 &
enc frames/pov_hud "6-Axis Robotic Arm Ride rider POV (Isaac Sim).mp4" 19 &
enc frames/slowmo_hud "6-Axis Robotic Arm Ride inversion 4x slow motion (Isaac Sim).mp4" 19 &
wait
ls -la out3
