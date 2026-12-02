#!/bin/bash
# Pull frames from the Isaac box, composite the HUD, encode the MP4.
set -e
cd "$(dirname "$0")"
mkdir -p frames
rsync -a robotic_arm_ride-isaac2:robotic_arm_ride/movie/frames/ frames/
../.venv/bin/python hud.py frames frames_hud
ffmpeg -y -loglevel error -framerate 30 -i frames_hud/h_%05d.jpg -c:v libx264 -preset slow -crf 18 -pix_fmt yuv420p -movflags +faststart "Robotic Arm Ride ride cycle (Isaac Sim).mp4"
ls -la "Robotic Arm Ride ride cycle (Isaac Sim).mp4"
